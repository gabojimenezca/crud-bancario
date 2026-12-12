# API de inventario

Requiere el SDK .NET 10 y la base ChallengeInventario creada con el [script SQL](../bd/CrearBaseInventario.sql). El proyecto usa autenticación integrada de Windows para SQL Server Express. Ajusta ConnectionStrings__Inventario si usas otra instancia.

Los límites de validación se configuran en [dbo.Parametros](../bd/Parametros.md).

Desde esta carpeta, en PowerShell, genera una clave JWT local:

```powershell
$jwtBytes = New-Object byte[] 48
$jwtRandom = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $jwtRandom.GetBytes($jwtBytes) } finally { $jwtRandom.Dispose() }
dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($jwtBytes))
```

Crea un usuario local sin guardar su contraseña en el proyecto:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:UsuarioInicial__Nombre = Read-Host "Usuario"
$env:UsuarioInicial__Password = ([PSCredential]::new($env:UsuarioInicial__Nombre, (Read-Host "Contraseña" -AsSecureString))).GetNetworkCredential().Password
try { dotnet run -- --crear-usuario } finally { Remove-Item Env:UsuarioInicial__Password,Env:UsuarioInicial__Nombre }
```

Arranca la API y abre [Swagger](http://localhost:5080/swagger).

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --urls http://localhost:5080
```

Llama a `POST /api/auth/login` con `nombreUsuario` y `password`. Copia `accessToken` en **Authorize** de Swagger. Los endpoints de productos y proveedores requieren el JWT.

El cuerpo de POST y PUT de productos tiene esta forma. PUT reemplaza el conjunto de existencias del producto.

```json
{
  "nombre": "Monitor 50 pulgadas 4K",
  "descripcion": "Monitor de inventario",
  "existencias": [
    { "numeroLote": "LOTE-001", "precio": 250.00, "stock": 10 }
  ]
}
```

Puedes usar `proveedorId`, `numeroLote` o ambos por cada existencia. Crea proveedores mediante `POST /api/proveedores` y busca productos mediante `GET /api/productos?buscar=monitor&pagina=1&limite=25`. El origen de Angular configurado es `http://localhost:4200`.

Los logs de Serilog quedan en ../../logs/back respecto a esta carpeta. La ruta se configura en appsettings.json.

## Reintentos al ingresar productos

En una base existente ejecuta [CrearIngresosIdempotentes.sql](../bd/CrearIngresosIdempotentes.sql).
En Swagger, abre **Ingresar producto** y escribe una clave en Idempotency-Key. Si repites la misma clave y el mismo cuerpo con el mismo usuario, la API devuelve el mismo producto. Si cambias el cuerpo manteniendo la clave, responde 409. Angular conserva la clave al reintentar el mismo guardado.
