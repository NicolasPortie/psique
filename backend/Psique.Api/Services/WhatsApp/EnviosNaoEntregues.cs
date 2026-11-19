using Microsoft.EntityFrameworkCore;
using Psique.Api.Data;
using Psique.Api.Shared.Enums;

namespace Psique.Api.Services.WhatsApp;

/// <summary>
/// Respostas da conversa (assistente ou equipe) que tentaram sair e não chegaram ao paciente.
/// Lembretes ficam de fora: têm alerta próprio. Envio encerrado de propósito (conversa finalizada)
/// também, porque nunca chegou a ser tentado (<c>EnvioIniciadoEm</c> vazio).
/// </summary>
public static class EnviosNaoEntregues
{
    public static readonly TimeSpan Janela = TimeSpan.FromHours(24);

    public static Task<int> ContarAsync(AppDbContext db, Guid contaId, DateTimeOffset agora, CancellationToken ct)
    {
        var desde = agora - Janela;
        return db.MensagensWhatsApp.AsNoTracking().CountAsync(m =>
            m.ContaPsicologoId == contaId &&
            m.Direcao == DirecaoMensagem.Saida &&
            m.Status == StatusMensagemWhatsApp.Falhou &&
            m.LembreteId == null &&
            m.EnvioIniciadoEm != null &&
            m.CriadoEm >= desde, ct);
    }
}
