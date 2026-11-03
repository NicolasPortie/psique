using Microsoft.EntityFrameworkCore;
using Psique.Api.DTOs.WhatsApp;
using Psique.Api.Models;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Excecoes;
using Psique.Api.Shared.Concorrencia;
namespace Psique.Api.Services.WhatsApp;
public sealed partial class ConversasWhatsAppService
{
    public async Task<MensagemWhatsAppResponse> ResponderAdministrativamenteAsync(Guid usuarioId, Guid contaId, Guid id,
        ResponderAdministrativamenteRequest request, string? ip, string? userAgent, CancellationToken ct)
    {
        await AutorizarAsync(usuarioId, contaId, ct);
        if (!Enum.IsDefined(request.Resposta)) throw new RegraNegocioException("Escolha uma resposta administrativa disponível.");
        await using var trava = await TravaOperacao.AdquirirAsync(dbContext, $"conversa-whatsapp:{id:N}", ct);
        var conversa = await dbContext.ConversasWhatsApp.SingleOrDefaultAsync(c => c.Id == id && c.ContaPsicologoId == contaId, ct)
            ?? throw new RegraNegocioException("Conversa não encontrada.", 404);
        await AutorizarDestinoAsync(usuarioId, contaId, conversa, ct);
        if (conversa.Destino != DestinoAtendimento.Recepcao || conversa.Status != StatusConversaWhatsApp.AtendimentoHumano || conversa.ResponsavelUsuarioId != usuarioId)
            throw new RegraNegocioException("Assuma a solicitação da recepção antes de responder.", 409);
        var equipe = await EncaminhamentoWhatsApp.ElegiveisAsync(dbContext, contaId, DestinoAtendimento.Recepcao, ct);
        var usuario = await AutorizarAsync(usuarioId, contaId, ct);
        if (usuario.Perfil != PerfilUsuario.Psicologo && !equipe.Any(u => u.Id == usuarioId)) throw new RegraNegocioException("Você não integra a recepção habilitada.", 403);
        var config = await dbContext.ConfiguracoesAssistente.AsNoTracking().SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId, ct);
        var conteudo = request.Resposta switch
        {
            RespostaAdministrativa.SolicitacaoRecebida => "Sua solicitação administrativa foi recebida pela recepção. A resposta depende da disponibilidade da equipe.",
            RespostaAdministrativa.HorariosResposta => string.IsNullOrWhiteSpace(config?.HorariosRespostaHumana) ? "Não há horário de resposta humana informado. Este canal não é acompanhado continuamente e não há garantia de resposta imediata." : "Horários de resposta informados pelo consultório: " + config.HorariosRespostaHumana + ". Não há garantia de resposta imediata.",
            RespostaAdministrativa.RetomarAgenda => "O autoatendimento da agenda foi retomado. Responda MENU para ver as opções.",
            _ => "Sua solicitação de contato reservado foi encaminhada ao psicólogo. O contato é assíncrono, sem garantia de resposta imediata."
        };
        if (request.Resposta == RespostaAdministrativa.ContatoPsicologo) await EncaminhamentoWhatsApp.RegistrarAsync(dbContext, conversa, DestinoAtendimento.Psicologo, ct);
        if (request.Resposta == RespostaAdministrativa.RetomarAgenda)
        {
            await ConcluirPendenciasAsync(contaId, conversa, ct);
            conversa.Status = StatusConversaWhatsApp.Aberta; conversa.AtendimentoHumanoNecessario = false;
        }
        if (request.Resposta is RespostaAdministrativa.RetomarAgenda or RespostaAdministrativa.ContatoPsicologo)
        {
            foreach (var sessao in await dbContext.SessoesBot.Where(s => s.ContaPsicologoId == contaId && s.ConversaWhatsAppId == id && s.Status == StatusSessaoBot.Aberta).ToArrayAsync(ct)) sessao.Status = StatusSessaoBot.Finalizada;
        }
        var mensagem = new MensagemWhatsApp { Id = Guid.NewGuid(), ContaPsicologoId = contaId, ConversaWhatsAppId = id,
            Direcao = DirecaoMensagem.Saida, FinalidadeSaida = FinalidadeSaidaWhatsApp.Humana, Visibilidade = VisibilidadeMensagem.EventoAdministrativo,
            Conteudo = protecao.Proteger(conteudo), Status = StatusMensagemWhatsApp.Pendente };
        dbContext.MensagensWhatsApp.Add(mensagem); conversa.AtualizadoEm = DateTimeOffset.UtcNow; conversa.UltimaMensagemEm = DateTimeOffset.UtcNow;
        auditoria.Registrar(contaId, usuarioId, "RespostaAdministrativaCriada", nameof(MensagemWhatsApp), mensagem.Id, "Resposta do catálogo registrada para envio.", dadosDepois: new { request.Resposta }, ip: ip, userAgent: userAgent);
        await dbContext.SaveChangesAsync(ct);
        return new(mensagem.Id, mensagem.Direcao, mensagem.TipoMensagem, conteudo, mensagem.Status, null, null, null, mensagem.CriadoEm, mensagem.Visibilidade);
    }
}
