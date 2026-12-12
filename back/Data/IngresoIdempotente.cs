public sealed class IngresoIdempotente
{
    public int UsuarioId { get; set; }
    public string ClaveHash { get; set; } = "";
    public string SolicitudHash { get; set; } = "";
    public string RespuestaJson { get; set; } = "";
}
