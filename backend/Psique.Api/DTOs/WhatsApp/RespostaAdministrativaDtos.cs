using System.Text.Json.Serialization;
namespace Psique.Api.DTOs.WhatsApp;
public enum RespostaAdministrativa { SolicitacaoRecebida = 1, HorariosResposta, RetomarAgenda, ContatoPsicologo }
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ResponderAdministrativamenteRequest
{
    public RespostaAdministrativa Resposta { get; init; }
}
