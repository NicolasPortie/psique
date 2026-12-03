using System.Net;
using Psique.Api.Middlewares;
using Microsoft.AspNetCore.Http;

namespace Psique.Api.Tests;

public sealed class SegurancaHttpTests
{
    [Theory]
    [InlineData("127.0.0.1", "127.0.0.1:5179", null, null, 200)]
    [InlineData("127.0.0.1", "127.0.0.1:5179", "http://127.0.0.1:5179", "same-origin", 200)]
    [InlineData("127.0.0.1", "outro.test:5179", null, null, 403)]
    [InlineData("127.0.0.1", "127.0.0.1:5179", "http://127.0.0.1:4200", "same-site", 403)]
    [InlineData("127.0.0.1", "127.0.0.1:5179", null, "cross-site", 403)]
    [InlineData("192.0.2.10", "127.0.0.1:5179", null, null, 403)]
    public async Task ModoLocal_AceitaApenasLoopbackHostEOrigemEsperados(
        string remoto, string host, string? origem, string? site, int status)
    {
        var contexto = new DefaultHttpContext();
        contexto.Connection.LocalPort = 5179;
        contexto.Connection.RemoteIpAddress = IPAddress.Parse(remoto);
        contexto.Request.Path = "/api/v1/autenticacao/login";
        contexto.Request.Host = new HostString(host);
        contexto.Request.Headers.Origin = origem;
        contexto.Request.Headers["Sec-Fetch-Site"] = site;
        contexto.Request.Headers["X-Forwarded-For"] = "127.0.0.1";
        await new SomenteLoopbackMiddleware(_ => Task.CompletedTask).InvokeAsync(contexto);
        Assert.Equal(status, contexto.Response.StatusCode);
    }

    [Fact]
    public async Task CabecalhosSeguranca_DeveImpedirCacheEmbutirEInterpretarComoOutroTipo()
    {
        var contexto = new DefaultHttpContext();
        var proximoFoiChamado = false;
        var middleware = new CabecalhosSegurancaMiddleware(_ =>
        {
            proximoFoiChamado = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(contexto);

        var cabecalhos = contexto.Response.Headers;
        Assert.True(proximoFoiChamado);
        Assert.Equal("nosniff", cabecalhos["X-Content-Type-Options"]);
        Assert.Equal("DENY", cabecalhos["X-Frame-Options"]);
        Assert.Equal("no-referrer", cabecalhos["Referrer-Policy"]);
        Assert.Equal("no-store", cabecalhos["Cache-Control"]);
        Assert.Contains("frame-ancestors 'none'", cabecalhos["Content-Security-Policy"].ToString());
    }
}
