using Microsoft.EntityFrameworkCore;
using Psique.Api.DTOs.WhatsApp;
using Psique.Api.Models;
using Psique.Api.Services.Seguranca;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Excecoes;
using Psique.Api.Shared.Concorrencia;

namespace Psique.Api.Services.WhatsApp;

public sealed partial class ConversasWhatsAppService
{
    private async Task<Usuario> AutorizarAsync(Guid usuarioId, Guid contaId, CancellationToken ct, bool somentePsicologo = false)
    {
        var usuario = await autorizacao.ObterUsuarioAtivoAsync(usuarioId, contaId, ct);
        if (somentePsicologo ? usuario.Perfil != PerfilUsuario.Psicologo : !PermissoesEfetivas.PodeConversar(usuario))
            throw new RegraNegocioException("Você não tem permissão para acessar esta conversa.", StatusCodes.Status403Forbidden);
        return usuario;
    }

    private async Task AutorizarDestinoAsync(Guid usuarioId, Guid contaId, ConversaWhatsApp conversa, CancellationToken ct)
    {
        var usuario = await AutorizarAsync(usuarioId, contaId, ct);
        if (usuario.Perfil == PerfilUsuario.Psicologo) return;
        var configuracao = await dbContext.ConfiguracoesAssistente.AsNoTracking().SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId, ct);
        if (conversa.Destino != DestinoAtendimento.Recepcao || configuracao?.RecepcaoHumanaAtiva != true ||
            !ConfiguracaoAssistenteService.Ids(configuracao.EquipeRecepcaoIds).Contains(usuarioId))
            throw new RegraNegocioException("Esta solicitação é reservada ao psicólogo.", StatusCodes.Status403Forbidden);
    }

    public async Task<ConversaWhatsAppDetalheResponse> ObterReservadaAsync(Guid usuarioId, Guid contaId, Guid id, string? ip, string? userAgent, CancellationToken ct)
    {
        await AutorizarAsync(usuarioId, contaId, ct, somentePsicologo: true);
        var conversa = await CarregarDetalheAsync(contaId, id, ct);
        auditoria.Registrar(contaId, usuarioId, "LeituraMensagensReservadas", nameof(ConversaWhatsApp), id,
            "Leitura de mensagens reservadas.", ip: ip, userAgent: userAgent);
        await dbContext.SaveChangesAsync(ct);
        return MapearDetalhe(conversa) with
        {
            NomeContato = conversa.NomeContato,
            MotivoAtendimentoHumano = conversa.MotivoAtendimentoHumano,
            Mensagens = conversa.Mensagens.OrderBy(m => m.CriadoEm).Select(m => new MensagemWhatsAppResponse(
                m.Id, m.Direcao, m.TipoMensagem, m.Conteudo is null ? null : protecao.Desproteger(m.Conteudo),
                m.Status, m.EnviadaEm, m.RecebidaEm, null, m.CriadoEm, m.Visibilidade)).ToArray()
        };
    }

    public async Task<IReadOnlyCollection<SolicitacaoAtendimentoResponse>> ListarSolicitacoesAsync(Guid usuarioId, Guid contaId, DestinoAtendimento destino, CancellationToken ct)
    {
        var usuario = await AutorizarAsync(usuarioId, contaId, ct, destino == DestinoAtendimento.Psicologo);
        if (!Enum.IsDefined(destino)) throw new RegraNegocioException("Destino inválido.");
        // A permissão e a composição atual da equipe são reavaliadas em cada acesso.
        if (usuario.Perfil != PerfilUsuario.Psicologo)
        {
            var configuracao = await dbContext.ConfiguracoesAssistente.AsNoTracking().SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId, ct);
            if (configuracao?.RecepcaoHumanaAtiva != true || !ConfiguracaoAssistenteService.Ids(configuracao.EquipeRecepcaoIds).Contains(usuarioId))
                throw new RegraNegocioException("Você não integra a recepção habilitada.", StatusCodes.Status403Forbidden);
        }
        return await dbContext.SolicitacoesAtendimento.AsNoTracking().Where(s => s.ContaPsicologoId == contaId && s.Destino == destino && s.Estado != EstadoSolicitacaoAtendimento.Concluido)
            .OrderBy(s => s.CriadoEm).Select(s => new SolicitacaoAtendimentoResponse(s.Id, s.ConversaWhatsAppId, s.Destino, s.Estado, s.ResponsavelUsuarioId, s.DestinoIndisponivel, s.CriadoEm)).ToArrayAsync(ct);
    }

    public async Task<ConversaWhatsAppDetalheResponse> EncaminharAsync(Guid usuarioId, Guid contaId, Guid id, DestinoAtendimento destino, string? ip, string? userAgent, CancellationToken ct)
    {
        await AutorizarAsync(usuarioId, contaId, ct);
        if (!Enum.IsDefined(destino)) throw new RegraNegocioException("Destino inválido.");
        await using var trava = await TravaOperacao.AdquirirAsync(dbContext, $"conversa-whatsapp:{id:N}", ct);
        var conversa = await dbContext.ConversasWhatsApp.SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId && c.Id == id, ct)
            ?? throw new RegraNegocioException("Conversa não encontrada.", StatusCodes.Status404NotFound);
        await AutorizarDestinoAsync(usuarioId, contaId, conversa, ct);
        if (conversa.Status is StatusConversaWhatsApp.Bloqueada or StatusConversaWhatsApp.Finalizada)
            throw new RegraNegocioException("Esta conversa já foi encerrada.");
        await EncaminhamentoWhatsApp.RegistrarAsync(dbContext, conversa, destino, ct);
        auditoria.Registrar(contaId, usuarioId, "ConversaWhatsAppEncaminhada", nameof(ConversaWhatsApp), id,
            "Destino de atendimento alterado.", dadosDepois: new { conversa.Destino }, ip: ip, userAgent: userAgent);
        await dbContext.SaveChangesAsync(ct);
        return MapearDetalhe(await CarregarDetalheAsync(contaId, id, ct));
    }

    private async Task ConcluirPendenciasAsync(Guid contaId, ConversaWhatsApp conversa, CancellationToken ct)
    {
        var pendencias = await dbContext.SolicitacoesAtendimento.Where(s => s.ContaPsicologoId == contaId && s.ConversaWhatsAppId == conversa.Id && s.Estado != EstadoSolicitacaoAtendimento.Concluido).ToArrayAsync(ct);
        foreach (var pendencia in pendencias) { pendencia.Estado = EstadoSolicitacaoAtendimento.Concluido; pendencia.ConcluidoEm = DateTimeOffset.UtcNow; }
        conversa.ResponsavelUsuarioId = null;
    }

    private async Task AssumirPendenciasAsync(Guid contaId, ConversaWhatsApp conversa, Guid usuarioId, CancellationToken ct)
    {
        var pendencias = await dbContext.SolicitacoesAtendimento.Where(s => s.ContaPsicologoId == contaId && s.ConversaWhatsAppId == conversa.Id && s.Estado != EstadoSolicitacaoAtendimento.Concluido).ToArrayAsync(ct);
        foreach (var pendencia in pendencias)
        {
            pendencia.Estado = EstadoSolicitacaoAtendimento.Assumido;
            pendencia.ResponsavelUsuarioId = usuarioId;
            pendencia.AssumidoEm = DateTimeOffset.UtcNow;
        }
        var menus = await dbContext.MensagensWhatsApp.Where(m => m.ContaPsicologoId == contaId && m.ConversaWhatsAppId == conversa.Id && m.FinalidadeSaida == FinalidadeSaidaWhatsApp.Menu && m.EnvioIniciadoEm == null && m.Status == StatusMensagemWhatsApp.Pendente).ToArrayAsync(ct);
        foreach (var menu in menus) menu.EnvioBloqueado = true;
    }
}
