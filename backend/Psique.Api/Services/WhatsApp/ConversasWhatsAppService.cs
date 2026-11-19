using System.Text.RegularExpressions;
using Psique.Api.Data;
using Psique.Api.DTOs.WhatsApp;
using Psique.Api.Models;
using Psique.Api.Services.Seguranca;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Excecoes;
using Psique.Api.Shared.Paginacao;
using Microsoft.EntityFrameworkCore;

namespace Psique.Api.Services.WhatsApp;

public sealed partial class ConversasWhatsAppService(
    AppDbContext dbContext,
    IAutorizacaoContaService autorizacao,
    IAuditoriaService auditoria,
    IProtecaoDadosService protecao) : IConversasWhatsAppService
{
    public async Task<ResultadoPaginado<ConversaWhatsAppListaResponse>> ListarAsync(
        Guid usuarioId,
        Guid contaId,
        FiltroConversaWhatsAppRequest filtro,
        CancellationToken cancellationToken)
    {
        var usuario = await AutorizarAsync(usuarioId, contaId, cancellationToken);
        var (pagina, tamanhoPagina) = ParametrosPaginacao.Normalizar(filtro.Pagina, filtro.TamanhoPagina);

        var consulta = dbContext.ConversasWhatsApp.AsNoTracking()
            .Include(item => item.Paciente).ThenInclude(paciente => paciente!.Contatos)
            .Include(item => item.Mensagens)
            .Where(item => item.ContaPsicologoId == contaId);

        if (usuario.Perfil != PerfilUsuario.Psicologo)
        {
            var configuracao = await dbContext.ConfiguracoesAssistente.AsNoTracking().SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId, cancellationToken);
            var elegivel = configuracao?.RecepcaoHumanaAtiva == true && ConfiguracaoAssistenteService.Ids(configuracao.EquipeRecepcaoIds).Contains(usuarioId);
            consulta = consulta.Where(c => elegivel && c.Destino == DestinoAtendimento.Recepcao);
        }
        if (filtro.Status is not null)
            consulta = consulta.Where(item => item.Status == filtro.Status);
        if (filtro.AtendimentoHumanoNecessario is not null)
            consulta = consulta.Where(item => item.AtendimentoHumanoNecessario == filtro.AtendimentoHumanoNecessario);
        if (filtro.PacienteId is not null)
            consulta = consulta.Where(item => item.PacienteId == filtro.PacienteId);

        var total = await consulta.CountAsync(cancellationToken);

        var itens = await consulta
            .OrderByDescending(item => item.UltimaMensagemEm ?? item.CriadoEm)
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync(cancellationToken);

        return new ResultadoPaginado<ConversaWhatsAppListaResponse>(itens.Select(MapearLista).ToArray(), total, pagina, tamanhoPagina);
    }

    public async Task<ConversaWhatsAppDetalheResponse> ObterAsync(
        Guid usuarioId,
        Guid contaId,
        Guid id,
        CancellationToken cancellationToken)
    {
        await AutorizarAsync(usuarioId, contaId, cancellationToken);
        var conversa = await CarregarDetalheAsync(contaId, id, cancellationToken);
        await AutorizarDestinoAsync(usuarioId, contaId, conversa, cancellationToken);
        return MapearDetalhe(conversa);
    }

    public async Task<ConversaWhatsAppDetalheResponse> VincularPacienteAsync(
        Guid usuarioId,
        Guid contaId,
        Guid id,
        VincularPacienteConversaRequest request,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        await AutorizarAsync(usuarioId, contaId, cancellationToken, somentePsicologo: true);
        await using var trava = await Shared.Concorrencia.TravaOperacao.AdquirirAsync(dbContext, $"conversa-whatsapp:{id:N}", cancellationToken);
        var conversa = await dbContext.ConversasWhatsApp
            .Include(item => item.Paciente).ThenInclude(paciente => paciente!.Contatos)
            .SingleOrDefaultAsync(item => item.Id == id && item.ContaPsicologoId == contaId, cancellationToken)
            ?? throw new RegraNegocioException("Conversa não encontrada.", StatusCodes.Status404NotFound);
        await AutorizarDestinoAsync(usuarioId, contaId, conversa, cancellationToken);
        ValidarResponsavel(conversa, usuarioId);

        var paciente = await dbContext.Pacientes.Include(p => p.Contatos).SingleOrDefaultAsync(
            item => item.Id == request.PacienteId &&
                    item.ContaPsicologoId == contaId &&
                    item.Status == StatusPaciente.Ativo,
            cancellationToken) ?? throw new RegraNegocioException("Paciente ativo não encontrado.", StatusCodes.Status404NotFound);

        if (string.IsNullOrWhiteSpace(request.Metodo) || string.IsNullOrWhiteSpace(request.Evidencia) || request.Metodo.Length > 120 || request.Evidencia.Length > 1000)
            throw new RegraNegocioException("Informe o método e a evidência da validação de identidade.");
        conversa.IdentidadeValidadaEm = conversa.IdentidadeUltimaAtividadeEm = DateTimeOffset.UtcNow;
        conversa.IdentidadeValidadaPorUsuarioId = usuarioId;
        conversa.IdentidadeContatosPacienteHash = IdentidadeConversaWhatsApp.HashContatos(paciente);
        conversa.IdentidadeTelefoneHash = Data.Cifra.CifraDeColuna.HashTelefone(conversa.Telefone);
        conversa.MetodoValidacaoIdentidade = request.Metodo.Trim();
        conversa.EvidenciaValidacaoIdentidade = request.Evidencia.Trim();
        conversa.PacienteId = paciente.Id;
        conversa.AtualizadoEm = DateTimeOffset.UtcNow;
        auditoria.Registrar(
            contaId,
            usuarioId,
            "ConversaWhatsAppPacienteVinculado",
            nameof(ConversaWhatsApp),
            conversa.Id,
            "Paciente vinculado à conversa WhatsApp.",
            null,
            new { paciente.Id },
            ip,
            userAgent);
        await dbContext.SaveChangesAsync(cancellationToken);

        conversa.Paciente = paciente;
        var detalhe = await CarregarDetalheAsync(contaId, id, cancellationToken);
        return MapearDetalhe(detalhe);
    }

    public async Task<ConversaWhatsAppDetalheResponse> AssumirAtendimentoHumanoAsync(
        Guid usuarioId,
        Guid contaId,
        Guid id,
        AssumirAtendimentoHumanoRequest request,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        await AutorizarAsync(usuarioId, contaId, cancellationToken);
        await using var trava = await Shared.Concorrencia.TravaOperacao.AdquirirAsync(dbContext, $"conversa-whatsapp:{id:N}", cancellationToken);
        var conversa = await dbContext.ConversasWhatsApp
            .SingleOrDefaultAsync(item => item.Id == id && item.ContaPsicologoId == contaId, cancellationToken)
            ?? throw new RegraNegocioException("Conversa não encontrada.", StatusCodes.Status404NotFound);
        await AutorizarDestinoAsync(usuarioId, contaId, conversa, cancellationToken);
        ValidarResponsavel(conversa, usuarioId);

        if (conversa.Status is StatusConversaWhatsApp.Finalizada or StatusConversaWhatsApp.Bloqueada)
            throw new RegraNegocioException("Esta conversa já foi encerrada.");

        if (conversa.ResponsavelUsuarioId is { } responsavel && responsavel != usuarioId)
            throw new RegraNegocioException("Outra pessoa já assumiu esta solicitação.", StatusCodes.Status409Conflict);
        conversa.ResponsavelUsuarioId = usuarioId;
        await AssumirPendenciasAsync(contaId, conversa, usuarioId, cancellationToken);
        conversa.Status = StatusConversaWhatsApp.AtendimentoHumano;
        conversa.AtendimentoHumanoNecessario = true;
        conversa.MotivoAtendimentoHumano = string.IsNullOrWhiteSpace(request.Motivo)
            ? "A equipe do consultório assumiu a conversa."
            : request.Motivo.Trim();
        conversa.AtualizadoEm = DateTimeOffset.UtcNow;

        var sessoes = await dbContext.SessoesBot
            .Where(item => item.ContaPsicologoId == contaId &&
                           item.ConversaWhatsAppId == id &&
                           item.Status == StatusSessaoBot.Aberta)
            .ToListAsync(cancellationToken);
        foreach (var sessao in sessoes)
        {
            sessao.Status = StatusSessaoBot.AtendimentoHumano;
            sessao.AtualizadoEm = DateTimeOffset.UtcNow;
        }

        auditoria.Registrar(
            contaId,
            usuarioId,
            "ConversaWhatsAppAtendimentoHumano",
            nameof(ConversaWhatsApp),
            conversa.Id,
            "Conversa assumida pela equipe.",
            null,
            new { conversa.Status },
            ip,
            userAgent);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapearDetalhe(await CarregarDetalheAsync(contaId, id, cancellationToken));
    }

    /// <summary>Devolve a conversa ao assistente: ele volta a responder as próximas mensagens do paciente.</summary>
    public async Task<ConversaWhatsAppDetalheResponse> DevolverAoAssistenteAsync(
        Guid usuarioId,
        Guid contaId,
        Guid id,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        await AutorizarAsync(usuarioId, contaId, cancellationToken);
        await using var trava = await Shared.Concorrencia.TravaOperacao.AdquirirAsync(dbContext, $"conversa-whatsapp:{id:N}", cancellationToken);
        var conversa = await dbContext.ConversasWhatsApp
            .SingleOrDefaultAsync(item => item.Id == id && item.ContaPsicologoId == contaId, cancellationToken)
            ?? throw new RegraNegocioException("Conversa não encontrada.", StatusCodes.Status404NotFound);
        await AutorizarDestinoAsync(usuarioId, contaId, conversa, cancellationToken);
        ValidarResponsavel(conversa, usuarioId);

        if (conversa.Status != StatusConversaWhatsApp.AtendimentoHumano)
            throw new RegraNegocioException("Esta conversa não está com a equipe.");

        await ConcluirPendenciasAsync(contaId, conversa, cancellationToken);
        conversa.Status = StatusConversaWhatsApp.Aberta;
        conversa.AtendimentoHumanoNecessario = false;
        conversa.MotivoAtendimentoHumano = null;
        conversa.AtualizadoEm = DateTimeOffset.UtcNow;

        auditoria.Registrar(
            contaId,
            usuarioId,
            "ConversaWhatsAppDevolvidaAoAssistente",
            nameof(ConversaWhatsApp),
            conversa.Id,
            "Conversa devolvida ao assistente.",
            new { Status = StatusConversaWhatsApp.AtendimentoHumano },
            new { Status = StatusConversaWhatsApp.Aberta },
            ip,
            userAgent);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapearDetalhe(await CarregarDetalheAsync(contaId, id, cancellationToken));
    }

    public async Task<ConversaWhatsAppDetalheResponse> AlterarStatusAsync(
        Guid usuarioId,
        Guid contaId,
        Guid id,
        StatusConversaWhatsApp status,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        await AutorizarAsync(usuarioId, contaId, cancellationToken);
        if (status is not (StatusConversaWhatsApp.Finalizada or StatusConversaWhatsApp.Bloqueada or StatusConversaWhatsApp.Aberta))
            throw new RegraNegocioException("Transição de status da conversa inválida.");

        await using var trava = await Shared.Concorrencia.TravaOperacao.AdquirirAsync(dbContext, $"conversa-whatsapp:{id:N}", cancellationToken);
        var conversa = await dbContext.ConversasWhatsApp
            .SingleOrDefaultAsync(item => item.Id == id && item.ContaPsicologoId == contaId, cancellationToken)
            ?? throw new RegraNegocioException("Conversa não encontrada.", StatusCodes.Status404NotFound);
        await AutorizarDestinoAsync(usuarioId, contaId, conversa, cancellationToken);
        ValidarResponsavel(conversa, usuarioId);

        var anterior = conversa.Status;
        conversa.Status = status;
        conversa.AtualizadoEm = DateTimeOffset.UtcNow;
        if (status == StatusConversaWhatsApp.Aberta)
        {
            conversa.AtendimentoHumanoNecessario = false;
            conversa.MotivoAtendimentoHumano = null;
        }
        if (status is StatusConversaWhatsApp.Finalizada or StatusConversaWhatsApp.Bloqueada)
        {
            await ConcluirPendenciasAsync(contaId, conversa, cancellationToken);
            var sessoes = await dbContext.SessoesBot
                .Where(item => item.ContaPsicologoId == contaId &&
                               item.ConversaWhatsAppId == id &&
                               item.Status == StatusSessaoBot.Aberta)
                .ToListAsync(cancellationToken);
            foreach (var sessao in sessoes)
            {
                sessao.Status = StatusSessaoBot.Finalizada;
                sessao.AtualizadoEm = DateTimeOffset.UtcNow;
            }
        }

        auditoria.Registrar(
            contaId,
            usuarioId,
            "StatusConversaWhatsAppAlterado",
            nameof(ConversaWhatsApp),
            conversa.Id,
            "Situação da conversa alterada.",
            new { Status = anterior },
            new { Status = status },
            ip,
            userAgent);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapearDetalhe(await CarregarDetalheAsync(contaId, id, cancellationToken));
    }

    public async Task<MensagemWhatsAppResponse> EnviarMensagemAdministrativaAsync(
        Guid usuarioId,
        Guid contaId,
        Guid conversaId,
        EnviarMensagemConversaRequest request,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        await AutorizarAsync(usuarioId, contaId, cancellationToken, somentePsicologo: true);
        await using var trava = await Shared.Concorrencia.TravaOperacao.AdquirirAsync(dbContext, $"conversa-whatsapp:{conversaId:N}", cancellationToken);
        var conversa = await dbContext.ConversasWhatsApp
            .Include(item => item.IntegracaoWhatsApp)
            .SingleOrDefaultAsync(item => item.Id == conversaId && item.ContaPsicologoId == contaId, cancellationToken)
            ?? throw new RegraNegocioException("Conversa não encontrada.", StatusCodes.Status404NotFound);
        await AutorizarDestinoAsync(usuarioId, contaId, conversa, cancellationToken);
        ValidarResponsavel(conversa, usuarioId);

        if (conversa.Status is StatusConversaWhatsApp.Finalizada or StatusConversaWhatsApp.Bloqueada)
            throw new RegraNegocioException("Não é possível enviar mensagem em conversa encerrada.");

        if (conversa.ResponsavelUsuarioId is { } responsavel && responsavel != usuarioId)
            throw new RegraNegocioException("Outra pessoa já assumiu esta solicitação.", StatusCodes.Status409Conflict);
        if (request.Conteudo is null || request.Conteudo.Length > 4000)
            throw new RegraNegocioException("Informe uma mensagem com até 4.000 caracteres.");
        conversa.ResponsavelUsuarioId = usuarioId;
        await AssumirPendenciasAsync(contaId, conversa, usuarioId, cancellationToken);
        var conteudo = request.Conteudo.Trim();
        if (conteudo.Length == 0)
            throw new RegraNegocioException("Informe o conteúdo da mensagem administrativa.");

        var mensagem = new MensagemWhatsApp
        {
            Id = Guid.NewGuid(),
            ContaPsicologoId = contaId,
            ConversaWhatsAppId = conversa.Id,
            Direcao = DirecaoMensagem.Saida,
            TipoMensagem = TipoMensagemWhatsApp.Texto,
            Conteudo = protecao.Proteger(conteudo),
            FinalidadeSaida = FinalidadeSaidaWhatsApp.Humana,
            Status = StatusMensagemWhatsApp.Pendente,
            CriadoEm = DateTimeOffset.UtcNow
        };

        // Sem Bridge ativo/conectado: não finge envio.
        if (conversa.IntegracaoWhatsApp.Status != StatusIntegracao.Ativa || !conversa.IntegracaoWhatsApp.Ativo)
        {
            mensagem.Status = StatusMensagemWhatsApp.Pendente;
            mensagem.ErroEnvio = "Bridge indisponível ou inativo. Mensagem permanece na fila lógica administrativa.";
        }
        else
        {
            // Entrega real depende do Bridge externo. Mantém pendente até confirmação por evento.
            mensagem.Status = StatusMensagemWhatsApp.Pendente;
            mensagem.ErroEnvio = "Aguardando confirmação de entrega pelo Bridge.";
        }

        conversa.UltimaMensagemEm = DateTimeOffset.UtcNow;
        conversa.AtualizadoEm = DateTimeOffset.UtcNow;
        if (conversa.Status == StatusConversaWhatsApp.Aberta)
            conversa.Status = StatusConversaWhatsApp.AtendimentoHumano;

        dbContext.MensagensWhatsApp.Add(mensagem);
        auditoria.Registrar(
            contaId,
            usuarioId,
            "MensagemWhatsAppAdministrativaCriada",
            nameof(MensagemWhatsApp),
            mensagem.Id,
            "Mensagem administrativa registrada para envio via Bridge.",
            null,
            new { conversa.Id, mensagem.Status },
            ip,
            userAgent);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new MensagemWhatsAppResponse(
            mensagem.Id,
            mensagem.Direcao,
            mensagem.TipoMensagem,
            conteudo,
            mensagem.Status,
            mensagem.EnviadaEm,
            mensagem.RecebidaEm,
            mensagem.ErroEnvio,
            mensagem.CriadoEm);
    }

    private async Task<ConversaWhatsApp> CarregarDetalheAsync(Guid contaId, Guid id, CancellationToken cancellationToken)
    {
        return await dbContext.ConversasWhatsApp.AsNoTracking()
                   .Include(item => item.Paciente).ThenInclude(paciente => paciente!.Contatos)
                   .Include(item => item.Mensagens.OrderBy(m => m.CriadoEm))
                   .SingleOrDefaultAsync(item => item.Id == id && item.ContaPsicologoId == contaId, cancellationToken)
               ?? throw new RegraNegocioException("Conversa não encontrada.", StatusCodes.Status404NotFound);
    }

    private ConversaWhatsAppListaResponse MapearLista(ConversaWhatsApp item)
    {
        var ultima = item.Mensagens.Where(m => m.Visibilidade == VisibilidadeMensagem.EventoAdministrativo).OrderByDescending(m => m.CriadoEm).FirstOrDefault();
        string? previa = null;
        if (ultima?.Conteudo is not null)
        {
            try
            {
                var texto = protecao.Desproteger(ultima.Conteudo);
                previa = texto.Length <= 80 ? texto : texto[..80] + "…";
            }
            catch
            {
                previa = "[conteúdo protegido]";
            }
        }

        return new ConversaWhatsAppListaResponse(
            item.Id,
            item.IntegracaoWhatsAppId,
            IdentidadeConversaWhatsApp.Valida(item) && item.Paciente?.Status == StatusPaciente.Ativo ? item.PacienteId : null,
            IdentidadeConversaWhatsApp.Valida(item) && item.Paciente?.Status == StatusPaciente.Ativo ? item.Paciente?.NomeCompleto : null,
            MascararTelefone(item.Telefone),
            null,
            item.Status,
            item.UltimaMensagemEm,
            item.AtendimentoHumanoNecessario,
            null,
            previa,
            item.CriadoEm,
            item.Destino,
            item.ResponsavelUsuarioId,
            IdentidadeConversaWhatsApp.Valida(item),
            IdentidadeConversaWhatsApp.Valida(item) ? item.IdentidadeUltimaAtividadeEm?.AddMinutes(30) : null);
    }

    private ConversaWhatsAppDetalheResponse MapearDetalhe(ConversaWhatsApp item)
    {
        var mensagens = item.Mensagens.Where(m => m.Visibilidade == VisibilidadeMensagem.EventoAdministrativo)
            .OrderBy(m => m.CriadoEm)
            .Select(m =>
            {
                string? conteudo = null;
                if (!string.IsNullOrWhiteSpace(m.Conteudo))
                {
                    try { conteudo = protecao.Desproteger(m.Conteudo); }
                    catch { conteudo = "[conteúdo protegido]"; }
                }

                return new MensagemWhatsAppResponse(
                    m.Id,
                    m.Direcao,
                    m.TipoMensagem,
                    conteudo,
                    m.Status,
                    m.EnviadaEm,
                    m.RecebidaEm,
                    null,
                    m.CriadoEm,
                    m.Visibilidade);
            })
            .ToArray();

        return new ConversaWhatsAppDetalheResponse(
            item.Id,
            item.IntegracaoWhatsAppId,
            IdentidadeConversaWhatsApp.Valida(item) && item.Paciente?.Status == StatusPaciente.Ativo ? item.PacienteId : null,
            IdentidadeConversaWhatsApp.Valida(item) && item.Paciente?.Status == StatusPaciente.Ativo ? item.Paciente?.NomeCompleto : null,
            MascararTelefone(item.Telefone),
            null,
            item.Status,
            item.UltimaMensagemEm,
            item.AtendimentoHumanoNecessario,
            null,
            item.CriadoEm,
            mensagens,
            item.Destino,
            item.ResponsavelUsuarioId,
            IdentidadeConversaWhatsApp.Valida(item),
            IdentidadeConversaWhatsApp.Valida(item) ? item.IdentidadeUltimaAtividadeEm?.AddMinutes(30) : null);
    }

    private static string MascararTelefone(string telefone)
    {
        var digitos = DigitosRegex().Replace(telefone, string.Empty);
        if (digitos.Length <= 4) return "****";
        return new string('*', Math.Max(0, digitos.Length - 4)) + digitos[^4..];
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex DigitosRegex();
}
