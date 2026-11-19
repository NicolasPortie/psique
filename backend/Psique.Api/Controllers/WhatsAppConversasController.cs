using Psique.Api.Shared;
using Psique.Api.DTOs.WhatsApp;
using Psique.Api.Services.WhatsApp;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Paginacao;
using Psique.Api.Shared.Respostas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Psique.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/whatsapp/conversas")]
public sealed class WhatsAppConversasController(IConversasWhatsAppService conversasService) : ControllerAutenticadoBase
{
    [Authorize(Policy = Politicas.AcessoClinico)]
    [HttpGet("reservadas")]
    public async Task<IActionResult> ListarReservadas([FromQuery] int pagina = 1, [FromQuery] int tamanhoPagina = 20, CancellationToken ct = default) =>
        Ok(RespostaApi<ResultadoPaginado<ConversaWhatsAppListaResponse>>.ComSucesso(await conversasService.ListarReservadasAsync(ObterUsuarioId(), ObterContaPsicologoId(), pagina, tamanhoPagina, ct)));

    [Authorize(Policy = Politicas.AcessoClinico)]
    [HttpPost("{id:guid}/reservada/concluir")]
    public async Task<IActionResult> ConcluirReservada(Guid id, ConcluirPendenciaReservadaRequest request, CancellationToken ct) =>
        Ok(RespostaApi<ConversaWhatsAppDetalheResponse>.ComSucesso(await conversasService.ConcluirReservadaAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, request, Ip(), Ua(), ct)));

    [Authorize(Policy = Politicas.AcessoClinico)]
    [HttpGet("{id:guid}/reservada")]
    public async Task<IActionResult> ObterReservada(Guid id, CancellationToken ct) =>
        Ok(RespostaApi<ConversaWhatsAppDetalheResponse>.ComSucesso(await conversasService.ObterReservadaAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, Ip(), Ua(), ct)));

    [Authorize(Policy = Politicas.Conversas)]
    [HttpGet("solicitacoes")]
    public async Task<IActionResult> Solicitacoes([FromQuery] DestinoAtendimento destino, CancellationToken ct) =>
        Ok(RespostaApi<IReadOnlyCollection<SolicitacaoAtendimentoResponse>>.ComSucesso(await conversasService.ListarSolicitacoesAsync(ObterUsuarioId(), ObterContaPsicologoId(), destino, ct)));

    [Authorize(Policy = Politicas.Conversas)]
    [HttpPost("{id:guid}/encaminhar")]
    public async Task<IActionResult> Encaminhar(Guid id, EncaminharConversaRequest request, CancellationToken ct) =>
        Ok(RespostaApi<ConversaWhatsAppDetalheResponse>.ComSucesso(await conversasService.EncaminharAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, request.Destino, Ip(), Ua(), ct)));

    [Authorize(Policy = Politicas.Conversas)]
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] FiltroConversaWhatsAppRequest filtro, CancellationToken cancellationToken) =>
        Ok(RespostaApi<ResultadoPaginado<ConversaWhatsAppListaResponse>>.ComSucesso(
            await conversasService.ListarAsync(ObterUsuarioId(), ObterContaPsicologoId(), filtro, cancellationToken)));

    [Authorize(Policy = Politicas.Conversas)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Obter(Guid id, CancellationToken cancellationToken) =>
        Ok(RespostaApi<ConversaWhatsAppDetalheResponse>.ComSucesso(
            await conversasService.ObterAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, cancellationToken)));

    [Authorize(Policy = Politicas.AcessoClinico)]
    [HttpPost("{id:guid}/vincular-paciente")]
    public async Task<IActionResult> VincularPaciente(Guid id, VincularPacienteConversaRequest request, CancellationToken cancellationToken) =>
        Ok(RespostaApi<ConversaWhatsAppDetalheResponse>.ComSucesso(
            await conversasService.VincularPacienteAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, request, Ip(), Ua(), cancellationToken)));

    [Authorize(Policy = Politicas.Conversas)]
    [HttpPost("{id:guid}/assumir-humano")]
    public async Task<IActionResult> AssumirHumano(Guid id, AssumirAtendimentoHumanoRequest request, CancellationToken cancellationToken) =>
        Ok(RespostaApi<ConversaWhatsAppDetalheResponse>.ComSucesso(
            await conversasService.AssumirAtendimentoHumanoAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, request, Ip(), Ua(), cancellationToken)));

    [Authorize(Policy = Politicas.Conversas)]
    [HttpPost("{id:guid}/devolver-ao-assistente")]
    public async Task<IActionResult> DevolverAoAssistente(Guid id, CancellationToken cancellationToken) =>
        Ok(RespostaApi<ConversaWhatsAppDetalheResponse>.ComSucesso(
            await conversasService.DevolverAoAssistenteAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, Ip(), Ua(), cancellationToken)));

    [Authorize(Policy = Politicas.Conversas)]
    [HttpPost("{id:guid}/finalizar")]
    public async Task<IActionResult> Finalizar(Guid id, CancellationToken cancellationToken) =>
        Ok(RespostaApi<ConversaWhatsAppDetalheResponse>.ComSucesso(
            await conversasService.AlterarStatusAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, StatusConversaWhatsApp.Finalizada, Ip(), Ua(), cancellationToken)));

    [Authorize(Policy = Politicas.Conversas)]
    [HttpPost("{id:guid}/bloquear")]
    public async Task<IActionResult> Bloquear(Guid id, CancellationToken cancellationToken) =>
        Ok(RespostaApi<ConversaWhatsAppDetalheResponse>.ComSucesso(
            await conversasService.AlterarStatusAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, StatusConversaWhatsApp.Bloqueada, Ip(), Ua(), cancellationToken)));

    [Authorize(Policy = Politicas.AcessoClinico)]
    [HttpPost("{id:guid}/mensagens")]
    public async Task<IActionResult> EnviarMensagem(Guid id, EnviarMensagemConversaRequest request, CancellationToken cancellationToken) =>
        Ok(RespostaApi<MensagemWhatsAppResponse>.ComSucesso(
            await conversasService.EnviarMensagemAdministrativaAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, request, Ip(), Ua(), cancellationToken)));

    [Authorize(Policy = Politicas.Conversas)]
    [HttpPost("{id:guid}/resposta-administrativa")]
    public async Task<IActionResult> ResponderAdministrativamente(Guid id, ResponderAdministrativamenteRequest request, CancellationToken ct) =>
        Ok(RespostaApi<MensagemWhatsAppResponse>.ComSucesso(await conversasService.ResponderAdministrativamenteAsync(ObterUsuarioId(), ObterContaPsicologoId(), id, request, Ip(), Ua(), ct)));

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
    private string? Ua() => Request.Headers.UserAgent.ToString();
}
