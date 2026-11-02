using Psique.Api.Shared.Enums;
namespace Psique.Api.Models;

public class SolicitacaoAtendimento : EntidadeDaConta
{
    public Guid Id { get; set; }
    public Guid ConversaWhatsAppId { get; set; }
    public DestinoAtendimento Destino { get; set; }
    public EstadoSolicitacaoAtendimento Estado { get; set; }
    public Guid? ResponsavelUsuarioId { get; set; }
    public bool DestinoIndisponivel { get; set; }
    public DateTimeOffset CriadoEm { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? AssumidoEm { get; set; }
    public DateTimeOffset? ConcluidoEm { get; set; }
    public ConversaWhatsApp ConversaWhatsApp { get; set; } = null!;
}
