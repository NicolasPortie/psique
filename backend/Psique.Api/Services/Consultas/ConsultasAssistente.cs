using Microsoft.EntityFrameworkCore;
using Psique.Api.DTOs.Consultas;
using Psique.Api.Models;
using Psique.Api.Services.WhatsApp;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Excecoes;
namespace Psique.Api.Services.Consultas;
public sealed partial class ConsultasService
{
    // Entrada interna, nunca exposta como autorização livre de sistema na API.
    internal async Task<ConsultaResponse> ExecutarPeloPacienteAsync(Guid contaId, Guid conversaId, string acao,
        Guid? consultaId, Guid tipoId, ModalidadeAtendimento modalidade, DateTimeOffset inicio, CancellationToken ct)
    {
        var conversa = await dbContext.ConversasWhatsApp.Include(c => c.Paciente).ThenInclude(p => p!.Contatos)
            .SingleAsync(c => c.Id == conversaId && c.ContaPsicologoId == contaId, ct);
        if (!IdentidadeConversaWhatsApp.Valida(conversa) || conversa.ResponsavelUsuarioId is not null)
            throw new RegraNegocioException("A identificação precisa ser conferida pelo psicólogo.");
        if (acao == "agendar")
        {
            var tipo = await dbContext.TiposAtendimento.SingleAsync(t => t.Id == tipoId && t.ContaPsicologoId == contaId && t.Ativo, ct);
            return await CriarCoreAsync(null, contaId, new() { PacienteId = conversa.PacienteId!.Value, TipoAtendimentoId = tipoId,
                Modalidade = modalidade, InicioEm = inicio, FimEm = inicio.AddMinutes(tipo.DuracaoMinutos) }, null, null, ct);
        }
        var alvo = await dbContext.Consultas.SingleOrDefaultAsync(c => c.Id == consultaId && c.ContaPsicologoId == contaId && c.PacienteId == conversa.PacienteId, ct)
            ?? throw new RegraNegocioException("Escolha novamente a consulta.");
        if (alvo.InicioEm <= DateTimeOffset.UtcNow || alvo.Status is not (StatusConsulta.Agendada or StatusConsulta.Confirmada or StatusConsulta.AguardandoConfirmacao))
            throw new RegraNegocioException("A consulta mudou. Escolha novamente.");
        if (acao == "presenca" && alvo.Status == StatusConsulta.AguardandoConfirmacao)
            throw new RegraNegocioException("Este pedido ainda depende de aprovação da equipe.");
        if (acao == "remarcar")
            return await RemarcarCoreAsync(null, contaId, alvo.Id, new() { NovoInicioEm = inicio,
                NovoFimEm = inicio.Add(alvo.FimEm - alvo.InicioEm) }, null, null, ct);
        return await AlterarStatusCoreAsync(null, contaId, alvo.Id, new() { Status = acao == "cancelar" ? StatusConsulta.Cancelada : StatusConsulta.Confirmada }, null, null, ct);
    }
}
