using Psique.Api.Shared;
using Psique.Api.Configuracoes;
using Psique.Api.DTOs.Autenticacao;
using Psique.Api.Services.Autenticacao;
using Psique.Api.Shared.Excecoes;
using Psique.Api.Shared.Respostas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Psique.Api.Controllers;

[ApiController]
[Route("api/v1/autenticacao")]
public sealed class AutenticacaoController(
    IAutenticacaoService autenticacaoService,
    IWebHostEnvironment ambiente,
    IConfiguration configuracao,
    IConfirmacaoEmailCadastroService confirmacaoEmail)
    : ControllerAutenticadoBase
{
    [HttpGet("implantacao")]
    public async Task<IActionResult> ObterImplantacao(CancellationToken cancellationToken) =>
        Ok(RespostaApi<ImplantacaoResponse>.ComSucesso(
            await autenticacaoService.ObterImplantacaoAsync(cancellationToken)));

    [EnableRateLimiting("sem-sessao")]
    [HttpPost("primeiro-acesso")]
    [ModoImplantacao(ImplantacaoConfiguracao.ModoLocal)]
    public async Task<IActionResult> ConfigurarPrimeiroAcesso(
        PrimeiroAcessoRequest request, CancellationToken cancellationToken)
    {
        var resultado = await autenticacaoService.ConfigurarPrimeiroAcessoAsync(request, cancellationToken);
        DefinirCookieRefreshToken(resultado.Autenticacao);
        return StatusCode(StatusCodes.Status201Created, RespostaApi<PrimeiroAcessoResponse>.ComSucesso(
            new PrimeiroAcessoResponse(resultado.Autenticacao.Resposta, resultado.CodigoRecuperacao)));
    }

    [EnableRateLimiting("sem-sessao")]
    [HttpPost("recuperacao-local")]
    [ModoImplantacao(ImplantacaoConfiguracao.ModoLocal)]
    public async Task<IActionResult> RecuperarAcessoLocal(
        RecuperarAcessoLocalRequest request, CancellationToken cancellationToken)
    {
        var codigo = await autenticacaoService.RecuperarAcessoLocalAsync(
            request, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        Response.Cookies.Delete(CookieRefreshToken, OpcoesCookieRefreshToken());
        return Ok(RespostaApi<RecuperarAcessoLocalResponse>.ComSucesso(new RecuperarAcessoLocalResponse(codigo)));
    }

    [EnableRateLimiting("sem-sessao")]
    [HttpPost("cadastro/codigo")]
    [ModoImplantacao(ImplantacaoConfiguracao.ModoHospedado)]
    public async Task<IActionResult> SolicitarCodigo([FromBody] SolicitarCodigoCadastroRequest request, CancellationToken cancellationToken)
    {
        var resposta = await confirmacaoEmail.SolicitarAsync(request, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        return Ok(RespostaApi<CodigoCadastroResponse>.ComSucesso(resposta));
    }

    [EnableRateLimiting("sem-sessao")]
    [HttpPost("cadastro/confirmar-email")]
    [ModoImplantacao(ImplantacaoConfiguracao.ModoHospedado)]
    public async Task<IActionResult> ConfirmarEmail([FromBody] ConfirmarEmailCadastroRequest request, CancellationToken cancellationToken)
    {
        var resposta = await confirmacaoEmail.ConfirmarAsync(request, cancellationToken);
        return Ok(RespostaApi<EmailCadastroConfirmadoResponse>.ComSucesso(resposta));
    }

    // O limite por IP vale só onde há tentativa de adivinhar ou inundar: cadastro, login e recuperação.
    // Renovar e encerrar sessão dependem de um cookie válido e rodam a cada carregamento de página; limitá-los
    // por IP puniria vários usuários atrás do mesmo endereço (um consultório, por exemplo).
    [EnableRateLimiting("sem-sessao")]
    [HttpPost("cadastro")]
    [ModoImplantacao(ImplantacaoConfiguracao.ModoHospedado)]
    [ProducesResponseType<RespostaApi<AutenticacaoResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CriarConta(
        [FromBody] CriarContaRequest request,
        CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var resposta = await autenticacaoService.CriarContaAsync(
            request,
            ip,
            cancellationToken);
        DefinirCookieRefreshToken(resposta);

        return StatusCode(
            StatusCodes.Status201Created,
            RespostaApi<AutenticacaoResponse>.ComSucesso(
                resposta.Resposta,
                "Conta criada com sucesso."));
    }

    [EnableRateLimiting("sem-sessao")]
    [HttpPost("login")]
    [ProducesResponseType<RespostaApi<AutenticacaoResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var resposta = await autenticacaoService.LoginAsync(
            request,
            ip,
            cancellationToken);
        DefinirCookieRefreshToken(resposta);

        return Ok(RespostaApi<AutenticacaoResponse>.ComSucesso(resposta.Resposta));
    }

    [EnableRateLimiting("sem-sessao")]
    [HttpPost("recuperacao-senha/solicitar")]
    [ModoImplantacao(ImplantacaoConfiguracao.ModoHospedado)]
    [ProducesResponseType<RespostaApi<object>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SolicitarRecuperacaoSenha(
        [FromBody] SolicitarRecuperacaoSenhaRequest request,
        CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        await autenticacaoService.SolicitarRecuperacaoSenhaAsync(
            request,
            ip,
            cancellationToken);

        return Ok(RespostaApi<object>.ComSucesso(
            new { },
            "Se o e-mail estiver cadastrado, as instruções serão enviadas."));
    }

    [EnableRateLimiting("sem-sessao")]
    [HttpPost("recuperacao-senha/redefinir")]
    [ModoImplantacao(ImplantacaoConfiguracao.ModoHospedado)]
    [ProducesResponseType<RespostaApi<object>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RedefinirSenha(
        [FromBody] RedefinirSenhaRequest request,
        CancellationToken cancellationToken)
    {
        await autenticacaoService.RedefinirSenhaAsync(request, cancellationToken);
        return Ok(RespostaApi<object>.ComSucesso(
            new { },
            "Senha redefinida com sucesso."));
    }

    [Authorize]
    [HttpPost("senha/alterar")]
    [ProducesResponseType<RespostaApi<AutenticacaoResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AlterarSenha(
        [FromBody] AlterarSenhaRequest request,
        CancellationToken cancellationToken)
    {
        var resposta = await autenticacaoService.AlterarSenhaAsync(
            ObterUsuarioId(),
            ObterContaPsicologoId(),
            request,
            cancellationToken);
        DefinirCookieRefreshToken(resposta);

        return Ok(RespostaApi<AutenticacaoResponse>.ComSucesso(
            resposta.Resposta,
            "Senha alterada. As outras sessões foram encerradas."));
    }

    [HttpPost("token/renovar")]
    [ProducesResponseType<RespostaApi<AutenticacaoResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RenovarToken(
        CancellationToken cancellationToken)
    {
        var refreshToken = ObterRefreshToken();
        var resposta = await autenticacaoService.RenovarTokenAsync(
            refreshToken,
            cancellationToken);
        DefinirCookieRefreshToken(resposta);

        return Ok(RespostaApi<AutenticacaoResponse>.ComSucesso(resposta.Resposta));
    }

    [HttpPost("sair")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Sair(
        CancellationToken cancellationToken)
    {
        if (Request.Cookies.TryGetValue(
                CookieRefreshToken,
                out var refreshToken) &&
            !string.IsNullOrWhiteSpace(refreshToken))
        {
            await autenticacaoService.EncerrarSessaoAsync(
                refreshToken,
                cancellationToken);
        }

        Response.Cookies.Delete(
            CookieRefreshToken,
            OpcoesCookieRefreshToken());
        return NoContent();
    }

    private const string CookieRefreshToken = "psique.refresh_token";

    private string ObterRefreshToken()
    {
        if (!Request.Cookies.TryGetValue(
                CookieRefreshToken,
                out var refreshToken) ||
            string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new RegraNegocioException(
                "Sessão inválida ou expirada.",
                StatusCodes.Status401Unauthorized);
        }

        return refreshToken;
    }

    private void DefinirCookieRefreshToken(ResultadoAutenticacao resultado)
    {
        var opcoes = OpcoesCookieRefreshToken();
        opcoes.Expires = resultado.RefreshTokenExpiraEm;
        Response.Cookies.Append(CookieRefreshToken, resultado.RefreshToken, opcoes);
    }

    private CookieOptions OpcoesCookieRefreshToken() => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps || !ImplantacaoConfiguracao.PermiteEstadoEmMemoria(configuracao, ambiente),
        SameSite = ImplantacaoConfiguracao.EhModoLocal(configuracao) ? SameSiteMode.Strict : SameSiteMode.Lax,
        Path = "/",
        IsEssential = true
    };
}
