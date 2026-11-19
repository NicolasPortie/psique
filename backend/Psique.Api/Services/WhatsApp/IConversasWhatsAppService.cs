using Psique.Api.DTOs.WhatsApp;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Paginacao;

namespace Psique.Api.Services.WhatsApp;

public interface IConversasWhatsAppService
{
    Task<ResultadoPaginado<ConversaWhatsAppListaResponse>> ListarReservadasAsync(Guid usuarioId, Guid contaId, int pagina, int tamanhoPagina, CancellationToken ct);
    Task<ConversaWhatsAppDetalheResponse> ConcluirReservadaAsync(Guid usuarioId, Guid contaId, Guid id, ConcluirPendenciaReservadaRequest request, string? ip, string? userAgent, CancellationToken ct);
    Task<MensagemWhatsAppResponse> ResponderAdministrativamenteAsync(Guid usuarioId, Guid contaId, Guid id, ResponderAdministrativamenteRequest request, string? ip, string? userAgent, CancellationToken ct);
    Task<ConversaWhatsAppDetalheResponse> ObterReservadaAsync(Guid usuarioId, Guid contaId, Guid id, string? ip, string? userAgent, CancellationToken ct);
    Task<IReadOnlyCollection<SolicitacaoAtendimentoResponse>> ListarSolicitacoesAsync(Guid usuarioId, Guid contaId, DestinoAtendimento destino, CancellationToken ct);
    Task<ConversaWhatsAppDetalheResponse> EncaminharAsync(Guid usuarioId, Guid contaId, Guid id, DestinoAtendimento destino, string? ip, string? userAgent, CancellationToken ct);
    Task<ResultadoPaginado<ConversaWhatsAppListaResponse>> ListarAsync(
        Guid usuarioId,
        Guid contaId,
        FiltroConversaWhatsAppRequest filtro,
        CancellationToken cancellationToken);

    Task<ConversaWhatsAppDetalheResponse> ObterAsync(
        Guid usuarioId,
        Guid contaId,
        Guid id,
        CancellationToken cancellationToken);

    Task<ConversaWhatsAppDetalheResponse> VincularPacienteAsync(
        Guid usuarioId,
        Guid contaId,
        Guid id,
        VincularPacienteConversaRequest request,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken);

    Task<ConversaWhatsAppDetalheResponse> AssumirAtendimentoHumanoAsync(
        Guid usuarioId,
        Guid contaId,
        Guid id,
        AssumirAtendimentoHumanoRequest request,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken);

    Task<ConversaWhatsAppDetalheResponse> DevolverAoAssistenteAsync(
        Guid usuarioId,
        Guid contaId,
        Guid id,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken);

    Task<ConversaWhatsAppDetalheResponse> AlterarStatusAsync(
        Guid usuarioId,
        Guid contaId,
        Guid id,
        StatusConversaWhatsApp status,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken);

    Task<MensagemWhatsAppResponse> EnviarMensagemAdministrativaAsync(
        Guid usuarioId,
        Guid contaId,
        Guid conversaId,
        EnviarMensagemConversaRequest request,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken);
}
