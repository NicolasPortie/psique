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
    public async Task<Shared.Paginacao.ResultadoPaginado<ConversaWhatsAppListaResponse>> ListarReservadasAsync(Guid usuarioId, Guid contaId, int pagina, int tamanhoPagina, CancellationToken ct)
    {
        await AutorizarAsync(usuarioId, contaId, ct, somentePsicologo: true);
        (pagina, tamanhoPagina) = Shared.Paginacao.ParametrosPaginacao.Normalizar(pagina, tamanhoPagina);
        var consulta = dbContext.ConversasWhatsApp.AsNoTracking()
            .Include(c => c.Paciente).ThenInclude(p => p!.Contatos)
            .Where(c => c.ContaPsicologoId == contaId && (c.PendenciaReservadaEm != null || dbContext.MensagensWhatsApp.Any(m => m.ContaPsicologoId == contaId && m.ConversaWhatsAppId == c.Id && m.Visibilidade == VisibilidadeMensagem.OriginalReservado)));
        var total = await consulta.CountAsync(ct);
        var itens = await consulta.OrderByDescending(c => c.PendenciaReservadaEm != null)
            .ThenByDescending(c => c.PendenciaReservadaEm ?? c.UltimaMensagemEm ?? c.CriadoEm).ThenBy(c => c.Id)
            .Skip((pagina - 1) * tamanhoPagina).Take(tamanhoPagina).ToArrayAsync(ct);
        // Nenhuma prévia ou original é carregado pela listagem, inclusive na caixa reservada.
        return new(itens.Select(c => MapearLista(c) with { PendenciaReservadaEm = c.PendenciaReservadaEm }).ToArray(), total, pagina, tamanhoPagina);
    }

    public async Task<ConversaWhatsAppDetalheResponse> ConcluirReservadaAsync(Guid usuarioId, Guid contaId, Guid id, ConcluirPendenciaReservadaRequest request, string? ip, string? userAgent, CancellationToken ct)
    {
        await AutorizarAsync(usuarioId, contaId, ct, somentePsicologo: true);
        await using var trava = await TravaOperacao.AdquirirAsync(dbContext, $"conversa-whatsapp:{id:N}", ct);
        var conversa = await dbContext.ConversasWhatsApp.SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId && c.Id == id, ct)
            ?? throw new RegraNegocioException("Conversa não encontrada.", StatusCodes.Status404NotFound);
        await dbContext.Entry(conversa).ReloadAsync(ct);
        if (request.PendenciaReservadaEm is null || conversa.PendenciaReservadaEm != request.PendenciaReservadaEm)
            throw new RegraNegocioException("A pendência mudou. Abra novamente as mensagens reservadas antes de concluir.", StatusCodes.Status409Conflict);
        conversa.PendenciaReservadaEm = null;
        auditoria.Registrar(contaId, usuarioId, "PendenciaReservadaConcluida", nameof(ConversaWhatsApp), id,
            "Revisão da pendência reservada concluída.", ip: ip, userAgent: userAgent);
        await dbContext.SaveChangesAsync(ct);
        return await ObterReservadaAsync(usuarioId, contaId, id, ip, userAgent, ct);
    }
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
            PendenciaReservadaEm = conversa.PendenciaReservadaEm,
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
        ValidarResponsavel(conversa, usuarioId);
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

    private static void ValidarResponsavel(ConversaWhatsApp conversa, Guid usuarioId)
    {
        if (conversa.ResponsavelUsuarioId is { } responsavel && responsavel != usuarioId)
            throw new RegraNegocioException("Outra pessoa já assumiu esta solicitação.", StatusCodes.Status409Conflict);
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
