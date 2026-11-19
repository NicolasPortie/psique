using Psique.Api.Models;
using Psique.Api.Services.Agenda;
using Psique.Api.Shared.Enums;
using Microsoft.EntityFrameworkCore;
namespace Psique.Api.Services.WhatsApp;
public sealed partial class BridgeWhatsAppService
{
    private async Task<List<DateTimeOffset>> CalcularHorariosLivresBotAsync(Guid contaId, ConfiguracaoAtendimento config, int limite, CancellationToken ct, int? duracaoTipo = null)
    {
        var duracao = duracaoTipo is > 0 ? duracaoTipo.Value : config.DuracaoPadraoMinutos > 0 ? config.DuracaoPadraoMinutos : 50;
        var agora = DateTimeOffset.UtcNow;
        var inicioJanela = agora.AddHours(config.AntecedenciaMinimaAgendamentoHoras ?? 0);
        var fimJanela = agora.AddDays(21);
        var fuso = FusoHorarioConta.Resolver(config.FusoHorario);

        var horarios = await dbContext.HorariosDisponiveis.AsNoTracking()
            .Where(x => x.ContaPsicologoId == contaId && x.Ativo).ToListAsync(ct);
        var consultas = await dbContext.Consultas.AsNoTracking()
            .Where(x => x.ContaPsicologoId == contaId &&
                        x.Status != StatusConsulta.Cancelada &&
                        x.Status != StatusConsulta.Remarcada &&
                        x.InicioEm < fimJanela && x.FimEm > inicioJanela).ToListAsync(ct);
        var bloqueios = await dbContext.BloqueiosAgenda.AsNoTracking()
            .Where(x => x.ContaPsicologoId == contaId && x.InicioEm < fimJanela && x.FimEm > inicioJanela).ToListAsync(ct);

        var livres = new List<DateTimeOffset>();
        for (var dia = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(inicioJanela, fuso).DateTime);
             dia <= DateOnly.FromDateTime(fimJanela.DateTime) && livres.Count < limite;
             dia = dia.AddDays(1))
        {
            var diaSemana = (DiaSemana)(int)dia.DayOfWeek;
            foreach (var h in horarios.Where(x => x.DiaSemana == diaSemana))
            {
                for (var minutos = h.HoraInicio.Hour * 60 + h.HoraInicio.Minute; minutos + duracao <= h.HoraFim.Hour * 60 + h.HoraFim.Minute; minutos += duracao)
                {
                    var local = dia.ToDateTime(new TimeOnly(minutos / 60, minutos % 60));
                    var slot = new DateTimeOffset(local, fuso.GetUtcOffset(local));
                    if (slot < inicioJanela) continue;
                    var fim = slot.AddMinutes(duracao);
                    if (consultas.Any(c => c.InicioEm < fim && c.FimEm > slot)) continue;
                    if (bloqueios.Any(b => b.InicioEm < fim && b.FimEm > slot)) continue;
                    if (livres.Contains(slot)) continue;
                    livres.Add(slot);
                    if (livres.Count >= limite) break;
                }
                if (livres.Count >= limite) break;
            }
        }
        livres.Sort();
        return livres;
    }

}
