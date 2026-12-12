using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var provisionar = args.Contains("--crear-usuario");
var builder = WebApplication.CreateBuilder(args.Where(arg => arg != "--crear-usuario").ToArray());
builder.Host.UseSerilog((context, configuration) =>
{
    foreach (var destino in context.Configuration.GetSection("Serilog:WriteTo").GetChildren())
    {
        var ruta = destino["Args:path"];
        if (destino["Name"] == "File" && !string.IsNullOrWhiteSpace(ruta))
            destino["Args:path"] = Path.GetFullPath(ruta, context.HostingEnvironment.ContentRootPath);
    }

    configuration.ReadFrom.Configuration(context.Configuration);
});
var conexion = builder.Configuration.GetConnectionString("Inventario")
    ?? throw new InvalidOperationException("Configura ConnectionStrings:Inventario.");
builder.Services.AddDbContext<InventarioDb>(options => options.UseSqlServer(conexion));
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<ProductosService>();
builder.Services.AddScoped<IngresosService>();
builder.Services.AddScoped<ParametrosServicio>();
builder.Services.AddControllers(options => options.Filters.Add<ValidarParametrosFiltro>());
builder.Services.AddProblemDetails();
builder.Services.AddCors(options => options.AddPolicy("Angular", policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
        .AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<ResumenSwaggerFiltro>();
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
        }] = Array.Empty<string>()
    });
});

if (!provisionar)
{
    var clave = builder.Configuration["Jwt:Key"];
    if (string.IsNullOrWhiteSpace(clave) || Encoding.UTF8.GetByteCount(clave) < 32)
        throw new InvalidOperationException("Configura Jwt:Key con una clave aleatoria de al menos 32 bytes.");

    var jwt = new JwtSettings(builder.Configuration["Jwt:Issuer"]!, builder.Configuration["Jwt:Audience"]!,
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)));
    builder.Services.AddSingleton(jwt);
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = jwt.Issuer,
            ValidateAudience = true, ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true, IssuerSigningKey = jwt.Key,
            ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.Headers.WWWAuthenticate = "Bearer";
                await Results.Problem(statusCode: 401, title: "Inicia sesión o renueva tu sesión.")
                    .ExecuteAsync(context.HttpContext);
            }
        };
    });
    builder.Services.AddAuthorization();
}

var app = builder.Build();
if (provisionar)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<InventarioDb>();
    var nombre = builder.Configuration["UsuarioInicial:Nombre"]?.Trim();
    var password = builder.Configuration["UsuarioInicial:Password"];
    var parametros = await scope.ServiceProvider.GetRequiredService<ParametrosServicio>().Obtener();
    var errorUsuario = ParametrosServicio.ValidarUsuario(parametros, nombre, password);
    if (errorUsuario is not null)
        throw new InvalidOperationException(errorUsuario);
    if (await db.Usuarios.AnyAsync(u => u.NombreUsuario == nombre))
        throw new InvalidOperationException("El nombre de usuario ya existe.");
    var usuario = new Usuario { NombreUsuario = nombre! };
    usuario.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>()
        .HashPassword(usuario, password!);
    db.Usuarios.Add(usuario);
    await db.SaveChangesAsync();
    Console.WriteLine("Usuario creado.");
    return;
}

app.UseSerilogRequestLogging();
app.UseExceptionHandler(error => error.Run(context =>
    Results.Problem(statusCode: 500, title: "Ocurrió un error al procesar la solicitud.")
        .ExecuteAsync(context)));
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors("Angular");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
await app.RunAsync();

public sealed record JwtSettings(string Issuer, string Audience, SymmetricSecurityKey Key);
