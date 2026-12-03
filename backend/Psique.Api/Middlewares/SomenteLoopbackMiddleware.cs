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
        if (remoto is null || !IPAddress.IsLoopback(remoto))
        {
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        return proximo(contexto);
    }
}
