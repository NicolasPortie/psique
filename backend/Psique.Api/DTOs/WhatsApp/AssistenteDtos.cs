using System.ComponentModel.DataAnnotations;
using Psique.Api.Shared.Enums;
namespace Psique.Api.DTOs.WhatsApp;

public sealed record SolicitacaoAtendimentoResponse(Guid Id, Guid ConversaWhatsAppId, DestinoAtendimento Destino,
    EstadoSolicitacaoAtendimento Estado, Guid? ResponsavelUsuarioId, bool DestinoIndisponivel, DateTimeOffset CriadoEm);
public sealed record EncaminharConversaRequest(DestinoAtendimento Destino);
public sealed class SalvarConfiguracaoAssistenteRequest
{
    public bool AutoatendimentoAtivo { get; init; } = true;
    public bool RecepcaoHumanaAtiva { get; init; }
    public Guid[] EquipeRecepcaoIds { get; init; } = [];
    [StringLength(500)] public string ComplementoBoasVindas { get; init; } = "";
    [StringLength(300)] public string HorariosRespostaHumana { get; init; } = "";
    public Guid[] TiposAtendimentoIds { get; init; } = [];
    public ModalidadeAtendimento[] Modalidades { get; init; } = [];
    public bool IaInterpretacaoAtiva { get; init; }
    [Range(1, 10000)] public int LimiteRequisicoesIa { get; init; } = 100;
}
public sealed record ConfiguracaoAssistenteResponse(bool AutoatendimentoAtivo, bool RecepcaoHumanaAtiva,
    IReadOnlyCollection<Guid> EquipeRecepcaoIds, string ComplementoBoasVindas, string HorariosRespostaHumana,
    IReadOnlyCollection<Guid> TiposAtendimentoIds, IReadOnlyCollection<ModalidadeAtendimento> Modalidades,
    bool IaInterpretacaoAtiva, bool IaDisponivel, int LimiteRequisicoesIa,
    string PreviaMensagemInicial, int VersaoFluxo = 2);
