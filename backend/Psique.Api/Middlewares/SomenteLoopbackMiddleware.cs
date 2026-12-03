using System.Net;

namespace Psique.Api.Middlewares;

/// <summary>
/// Modo Local: a API atende só o próprio computador. O Electron já a liga em 127.0.0.1; esta trava cobre
/// uma configuração errada de endereço, que exporia prontuários à rede sem TLS.
/// </summary>
public sealed class SomenteLoopbackMiddleware(RequestDelegate proximo)
{
    public Task InvokeAsync(HttpContext contexto)
    {
        var remoto = contexto.Connection.RemoteIpAddress;
        var host = $"127.0.0.1:{contexto.Connection.LocalPort}";
        var origem = contexto.Request.Headers.Origin;
        if (remoto is null || !IPAddress.IsLoopback(remoto) ||
            !string.Equals(contexto.Request.Host.Value, host, StringComparison.Ordinal) ||
            (origem.Count > 0 && (origem.Count != 1 || origem[0] != $"http://{host}")) ||
            (contexto.Request.Path.StartsWithSegments("/api") &&
                contexto.Request.Headers["Sec-Fetch-Site"] is { Count: > 0 } site &&
                site.ToString() is not ("same-origin" or "none")))
        {
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        return proximo(contexto);
    }
}
