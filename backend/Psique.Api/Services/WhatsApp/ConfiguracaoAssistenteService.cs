using Microsoft.EntityFrameworkCore;
using Psique.Api.Data;
using Psique.Api.DTOs.WhatsApp;
using Psique.Api.Models;
using Psique.Api.Services.Seguranca;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Excecoes;
using Psique.Api.Shared.Concorrencia;

namespace Psique.Api.Services.WhatsApp;

public sealed class ConfiguracaoAssistenteService(AppDbContext db, IAutorizacaoContaService autorizacao, IConfiguration servidor, IAuditoriaService auditoria)
{
    public const string ApresentacaoObrigatoria = "Olá! Sou o assistente virtual do consultório. Posso ajudar com assuntos administrativos. Mensagens livres são reservadas ao psicólogo. Este canal não é acompanhado continuamente. Em emergência, ligue SAMU 192. Para apoio emocional, CVV 188.";
    private bool IaDisponivel => !string.IsNullOrWhiteSpace(servidor["Assistente:Ia:Chave"]) && !string.IsNullOrWhiteSpace(servidor["Assistente:Ia:Modelo"]);
    public static Guid[] Ids(string texto) => texto.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToArray();

    private async Task Autorizar(Guid usuarioId, Guid contaId, CancellationToken ct)
    {
        var usuario = await autorizacao.ObterUsuarioAtivoAsync(usuarioId, contaId, ct);
        if (!PermissoesEfetivas.Tem(usuario, PermissaoAcesso.IntegracaoWhatsApp))
            throw new RegraNegocioException("Você não tem permissão para configurar o assistente.", StatusCodes.Status403Forbidden);
    }
    public async Task<ConfiguracaoAssistenteResponse> ObterAsync(Guid usuarioId, Guid contaId, CancellationToken ct)
    {
        await Autorizar(usuarioId, contaId, ct);
        var config = await db.ConfiguracoesAssistente.AsNoTracking().SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId, ct) ?? new();
        return Mapear(config);
    }
    public async Task<ConfiguracaoAssistenteResponse> SalvarAsync(Guid usuarioId, Guid contaId, SalvarConfiguracaoAssistenteRequest request, CancellationToken ct)
    {
        await Autorizar(usuarioId, contaId, ct);
        await using var trava = await TravaOperacao.AdquirirAsync(db, $"configuracao-assistente:{contaId:N}", ct);
        if (request.ComplementoBoasVindas is null || request.HorariosRespostaHumana is null || request.ComplementoBoasVindas.Length > 500 || request.HorariosRespostaHumana.Length > 300 || request.LimiteRequisicoesIa is < 1 or > 10000 || request.Modalidades is null || request.Modalidades.Any(m => !Enum.IsDefined(m)) || request.EquipeRecepcaoIds is null || request.TiposAtendimentoIds is null || request.EquipeRecepcaoIds.Length > 100 || request.TiposAtendimentoIds.Length > 100)
            throw new RegraNegocioException("Confira as preferências do assistente.");
        if (request.IaInterpretacaoAtiva && !IaDisponivel)
            throw new RegraNegocioException("A interpretação por IA não está configurada no servidor.");
        var equipe = await db.Usuarios.Include(u => u.PerfilAcesso).Where(u => u.ContaPsicologoId == contaId && u.Status == StatusUsuario.Ativo && request.EquipeRecepcaoIds.Contains(u.Id)).ToArrayAsync(ct);
        if (equipe.Length != request.EquipeRecepcaoIds.Distinct().Count() || equipe.Any(u => u.Perfil == PerfilUsuario.Psicologo || !PermissoesEfetivas.PodeConversar(u)) || (request.RecepcaoHumanaAtiva && equipe.Length == 0))
            throw new RegraNegocioException("Escolha pessoas ativas com permissão para conversas na equipe de recepção.");
        var tipos = request.TiposAtendimentoIds.Distinct().ToArray();
        if (await db.TiposAtendimento.CountAsync(t => t.ContaPsicologoId == contaId && tipos.Contains(t.Id) && t.Ativo, ct) != tipos.Length)
            throw new RegraNegocioException("Escolha tipos de atendimento ativos deste consultório.");
        var config = await db.ConfiguracoesAssistente.SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId, ct);
        if (config is null) { config = new() { Id = Guid.NewGuid(), ContaPsicologoId = contaId }; db.Add(config); }
        config.AutoatendimentoAtivo = request.AutoatendimentoAtivo;
        config.RecepcaoHumanaAtiva = request.RecepcaoHumanaAtiva;
        config.EquipeRecepcaoIds = string.Join(',', request.EquipeRecepcaoIds.Distinct());
        config.ComplementoBoasVindas = request.ComplementoBoasVindas.Trim();
        config.HorariosRespostaHumana = request.HorariosRespostaHumana.Trim();
        config.TiposAtendimentoIds = string.Join(',', tipos);
        config.Modalidades = string.Join(',', request.Modalidades.Distinct());
        config.IaInterpretacaoAtiva = request.IaInterpretacaoAtiva;
        config.LimiteRequisicoesIa = request.LimiteRequisicoesIa;
        config.AtualizadoEm = DateTimeOffset.UtcNow;
        auditoria.Registrar(contaId, usuarioId, "ConfiguracaoAssistenteAtualizada", nameof(ConfiguracaoAssistente), config.Id, "Preferências do assistente atualizadas.");
        await db.SaveChangesAsync(ct);
        await EncaminhamentoWhatsApp.ReavaliarEquipeAsync(db, contaId, ct);
        return Mapear(config);
    }
    private ConfiguracaoAssistenteResponse Mapear(ConfiguracaoAssistente c) => new(c.AutoatendimentoAtivo, c.RecepcaoHumanaAtiva, Ids(c.EquipeRecepcaoIds), c.ComplementoBoasVindas, c.HorariosRespostaHumana, Ids(c.TiposAtendimentoIds), c.Modalidades.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Enum.Parse<ModalidadeAtendimento>).ToArray(), c.IaInterpretacaoAtiva && IaDisponivel, IaDisponivel, c.LimiteRequisicoesIa, ApresentacaoObrigatoria + (c.ComplementoBoasVindas.Length == 0 ? "" : " " + c.ComplementoBoasVindas));
}
