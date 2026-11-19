using Microsoft.EntityFrameworkCore;
using Psique.Api.Data;
using Psique.Api.Models;
using Psique.Api.Services.Seguranca;
using Psique.Api.Shared.Enums;
namespace Psique.Api.Services.WhatsApp;

/// <summary>Compõe pendência e notificações na unidade de persistência do chamador, sem salvar separadamente.</summary>
public static class EncaminhamentoWhatsApp
{
    public static async Task RegistrarPendenciaReservadaAsync(AppDbContext db, ConversaWhatsApp conversa, CancellationToken ct)
    {
        var anterior = conversa.PendenciaReservadaEm;
        var agora = DateTimeOffset.UtcNow;
        conversa.PendenciaReservadaEm = anterior >= agora ? anterior.Value.AddTicks(1) : agora;
        // A notificação acompanha o mesmo SaveChanges da entrada; não altera destino ou responsável.
        foreach (var usuario in await ElegiveisAsync(db, conversa.ContaPsicologoId, DestinoAtendimento.Psicologo, ct))
            db.Notificacoes.Add(new() { Id = Guid.NewGuid(), ContaPsicologoId = conversa.ContaPsicologoId, UsuarioId = usuario.Id, Tipo = "whatsapp", Titulo = "Nova mensagem reservada", Mensagem = "Há uma mensagem pendente na caixa reservada." });
    }

    public static async Task RegistrarAsync(AppDbContext db, ConversaWhatsApp conversa, DestinoAtendimento destino, CancellationToken ct)
    {
        var equipe = await ElegiveisAsync(db, conversa.ContaPsicologoId, destino, ct);
        var indisponivel = equipe.Length == 0;
        if (indisponivel && destino == DestinoAtendimento.Recepcao)
        {
            destino = DestinoAtendimento.Psicologo;
            equipe = await ElegiveisAsync(db, conversa.ContaPsicologoId, destino, ct);
        }
        if (destino == DestinoAtendimento.Psicologo)
            await RegistrarPendenciaReservadaAsync(db, conversa, ct);
        var abertas = await db.SolicitacoesAtendimento.Where(s => s.ContaPsicologoId == conversa.ContaPsicologoId && s.ConversaWhatsAppId == conversa.Id && s.Estado != EstadoSolicitacaoAtendimento.Concluido).ToArrayAsync(ct);

        conversa.Destino = destino;
        conversa.ResponsavelUsuarioId = null;
        conversa.AtendimentoHumanoNecessario = true;
        conversa.Status = StatusConversaWhatsApp.AtendimentoHumano;
        conversa.MotivoAtendimentoHumano = null;
        var pendencia = abertas.SingleOrDefault();
        if (pendencia is null)
        {
            pendencia = new() { Id = Guid.NewGuid(), ContaPsicologoId = conversa.ContaPsicologoId, ConversaWhatsAppId = conversa.Id };
            db.SolicitacoesAtendimento.Add(pendencia);
        }
        pendencia.Destino = destino;
        pendencia.Estado = EstadoSolicitacaoAtendimento.Pendente;
        pendencia.DestinoIndisponivel = indisponivel;
        pendencia.ResponsavelUsuarioId = null;
        pendencia.AssumidoEm = null;
        foreach (var usuario in equipe)
            db.Notificacoes.Add(new() { Id = Guid.NewGuid(), ContaPsicologoId = conversa.ContaPsicologoId, UsuarioId = usuario.Id, Tipo = "whatsapp", Titulo = "Nova solicitação de contato", Mensagem = "Há uma solicitação pendente na sua fila de atendimento." });
    }
    public static async Task<Usuario[]> ElegiveisAsync(AppDbContext db, Guid contaId, DestinoAtendimento destino, CancellationToken ct)
    {
        var equipe = await db.Usuarios.AsNoTracking().Include(u => u.PerfilAcesso).Where(u => u.ContaPsicologoId == contaId && u.Status == StatusUsuario.Ativo).ToArrayAsync(ct);
        if (destino == DestinoAtendimento.Psicologo) return equipe.Where(u => u.Perfil == PerfilUsuario.Psicologo).ToArray();
        var config = await db.ConfiguracoesAssistente.AsNoTracking().SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId, ct);
        return config?.RecepcaoHumanaAtiva != true ? [] : equipe.Where(u => u.Perfil != PerfilUsuario.Psicologo && ConfiguracaoAssistenteService.Ids(config.EquipeRecepcaoIds).Contains(u.Id) && PermissoesEfetivas.PodeConversar(u)).ToArray();
    }
    public static async Task ReavaliarEquipeAsync(AppDbContext db, Guid contaId, CancellationToken ct)
    {
        var pendencias = await db.SolicitacoesAtendimento.Include(s => s.ConversaWhatsApp).Where(s => s.ContaPsicologoId == contaId && s.Estado != EstadoSolicitacaoAtendimento.Concluido).ToArrayAsync(ct);
        foreach (var pendencia in pendencias)
        {
            var equipe = await ElegiveisAsync(db, contaId, pendencia.Destino, ct);
            if (equipe.Length == 0 || (pendencia.ResponsavelUsuarioId is { } id && !equipe.Any(u => u.Id == id)))
                await RegistrarAsync(db, pendencia.ConversaWhatsApp, pendencia.Destino, ct);
        }
        await db.SaveChangesAsync(ct);
    }
}
