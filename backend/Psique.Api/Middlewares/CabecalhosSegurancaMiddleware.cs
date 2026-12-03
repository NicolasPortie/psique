using Psique.Api.Configuracoes;

namespace Psique.Api.Middlewares;

/// <summary>
/// Cabeçalhos de defesa em profundidade para uma API que devolve dados de saúde:
/// nada de cache em navegadores ou intermediários e nenhuma página renderizável a partir da API.
/// Quando a API também serve a SPA (app desktop), as páginas recebem a mesma CSP do nginx do modo hospedado.
/// </summary>
public sealed class CabecalhosSegurancaMiddleware(RequestDelegate proximo, IConfiguration? configuracao = null)
{
    private const string CspSpa =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; " +
        "connect-src 'self'; frame-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'; object-src 'none'";

    public Task InvokeAsync(HttpContext contexto)
    {
        var cabecalhos = contexto.Response.Headers;
        cabecalhos["X-Content-Type-Options"] = "nosniff";
        cabecalhos["X-Frame-Options"] = "DENY";
        cabecalhos["Referrer-Policy"] = "no-referrer";

        var caminho = contexto.Request.Path;
        var serveSpa = configuracao is not null && ImplantacaoConfiguracao.EhModoLocal(configuracao)
            && !string.IsNullOrWhiteSpace(configuracao["Implantacao:PastaFrontend"]);
        if (!serveSpa || caminho.StartsWithSegments("/api"))
        {
            cabecalhos["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
            cabecalhos["Cache-Control"] = "no-store";
            cabecalhos["Pragma"] = "no-cache";
        }
        else
        {
            cabecalhos["Content-Security-Policy"] = CspSpa;
            cabecalhos["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
            // Arquivos com hash no nome nunca mudam; o index.html sempre é buscado de novo.
            cabecalhos["Cache-Control"] = caminho.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache";
        }

        return proximo(contexto);
    }
}
