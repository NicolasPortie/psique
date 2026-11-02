using Psique.Api.Data.Cifra;
namespace Psique.Api.Models;

public class ConfiguracaoAssistente : EntidadeDaConta
{
    public Guid Id { get; set; }
    public bool AutoatendimentoAtivo { get; set; } = true;
    public bool RecepcaoHumanaAtiva { get; set; }
    public string EquipeRecepcaoIds { get; set; } = "";
    [Cifrado] public string ComplementoBoasVindas { get; set; } = "";
    [Cifrado] public string HorariosRespostaHumana { get; set; } = "";
    public string TiposAtendimentoIds { get; set; } = "";
    public string Modalidades { get; set; } = "";
    public bool IaInterpretacaoAtiva { get; set; }
    public int LimiteRequisicoesIa { get; set; } = 100;
    public DateTimeOffset? AtualizadoEm { get; set; }
}
