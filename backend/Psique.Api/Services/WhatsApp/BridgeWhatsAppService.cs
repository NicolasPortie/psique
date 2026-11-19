using System.Text.Json;
using System.Text.RegularExpressions;
using Psique.Api.Data;
using Psique.Api.DTOs.WhatsApp;
using Psique.Api.Models;
using Psique.Api.Services.Notificacoes;
using Psique.Api.Services.Seguranca;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Excecoes;
using Psique.Api.Shared.Texto;
using Microsoft.EntityFrameworkCore;

namespace Psique.Api.Services.WhatsApp;

public sealed partial class BridgeWhatsAppService(
    AppDbContext dbContext,
    IProtecaoDadosService protecao,
    IAuditoriaService auditoria,
    INotificacoesService notificacoes,
    Services.Consultas.ConsultasService? consultas = null,
    IInterpretacaoAssistente? interpretacao = null) : IBridgeWhatsAppService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public async Task<ReceberEventoBridgeResponse> ReceberEventoAsync(
        string tokenBridge,
        ReceberEventoBridgeRequest request,
        string? ip,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notificacoes);
        if (string.IsNullOrWhiteSpace(tokenBridge))
            throw new RegraNegocioException("Token do Bridge ausente.", StatusCodes.Status401Unauthorized);

        var tokenHash = protecao.HashToken(tokenBridge.Trim());
        var integracao = await dbContext.IntegracoesWhatsApp
            .Include(item => item.ContaPsicologo)
            .SingleOrDefaultAsync(item => item.TokenHash == tokenHash && item.Ativo, cancellationToken)
            ?? throw new RegraNegocioException("Integração Bridge não autorizada.", StatusCodes.Status401Unauthorized);

        if (integracao.Status is StatusIntegracao.Inativa)
            throw new RegraNegocioException("Integração Bridge inativa.", StatusCodes.Status403Forbidden);
        if (integracao.ContaPsicologo.Status != StatusContaPsicologo.Ativa)
            throw new RegraNegocioException("A conta não está ativa para receber mensagens.", StatusCodes.Status403Forbidden);

        var telefone = NormalizarTelefone(request.Telefone);
        await using var travaConfirmacao = !string.IsNullOrWhiteSpace(request.MensagemExternaId)
            ? await Shared.Concorrencia.TravaOperacao.AdquirirAsync(dbContext,
                $"confirmacao-whatsapp:{integracao.ContaPsicologoId:N}:{request.MensagemExternaId}", cancellationToken) : null;
        var payloadMinimo = new
        {
            request.TipoEvento,
            Telefone = telefone,
            request.NomeContato,
            request.MensagemExternaId,
            PossuiConteudo = !string.IsNullOrWhiteSpace(request.Conteudo)
        };
        var payloadJson = protecao.Proteger(JsonSerializer.Serialize(payloadMinimo, JsonOptions));
        var payloadHash = protecao.HashDeterministico($"{integracao.Id}:{request.EventoExternoId}:{request.TipoEvento}:{telefone}:{request.MensagemExternaId}");

        if (!string.IsNullOrWhiteSpace(request.EventoExternoId))
        {
            var duplicadoEvento = await dbContext.EventosBridgeWhatsApp.AsNoTracking().AnyAsync(
                item => item.ContaPsicologoId == integracao.ContaPsicologoId &&
                        item.IntegracaoWhatsAppId == integracao.Id &&
                        item.EventoExternoId == request.EventoExternoId,
                cancellationToken);
            if (duplicadoEvento)
            {
                return new ReceberEventoBridgeResponse(Guid.Empty, true, true, null, "Evento já processado (idempotência).");
            }
        }

        var evento = new EventoBridgeWhatsApp
        {
            Id = Guid.NewGuid(),
            ContaPsicologoId = integracao.ContaPsicologoId,
            IntegracaoWhatsAppId = integracao.Id,
            EventoExternoId = string.IsNullOrWhiteSpace(request.EventoExternoId) ? null : request.EventoExternoId.Trim(),
            TipoEvento = request.TipoEvento.Trim(),
            MensagemExternaId = request.MensagemExternaId,
            StatusMensagem = request.TipoEvento.Trim().ToLowerInvariant() switch
            {
                "mensagem.entregue" or "message.delivered" => StatusMensagemWhatsApp.Entregue,
                "mensagem.lida" or "message.read" => StatusMensagemWhatsApp.Lida,
                "mensagem.falhou" or "message.failed" => StatusMensagemWhatsApp.Falhou,
                _ => null
            },
            PayloadHash = payloadHash,
            PayloadJson = payloadJson,
            Processado = false,
            CriadoEm = DateTimeOffset.UtcNow
        };
        dbContext.EventosBridgeWhatsApp.Add(evento);

        try
        {
            var tipo = request.TipoEvento.Trim().ToLowerInvariant();
            Guid? conversaId = null;

            if (tipo is "mensagem.recebida" or "message.received" or "mensagem_recebida")
            {
                conversaId = await ProcessarMensagemRecebidaAsync(integracao, telefone, request, cancellationToken);
            }
            else if (tipo is "mensagem.entregue" or "message.delivered")
            {
                await AtualizarStatusMensagemAsync(integracao.ContaPsicologoId, request.MensagemExternaId, StatusMensagemWhatsApp.Entregue, cancellationToken);
            }
            else if (tipo is "mensagem.lida" or "message.read")
            {
                await AtualizarStatusMensagemAsync(integracao.ContaPsicologoId, request.MensagemExternaId, StatusMensagemWhatsApp.Lida, cancellationToken);
            }
            else if (tipo is "mensagem.falhou" or "message.failed")
            {
                await AtualizarStatusMensagemAsync(integracao.ContaPsicologoId, request.MensagemExternaId, StatusMensagemWhatsApp.Falhou, cancellationToken);
            }

            evento.Processado = true;
            evento.ProcessadoEm = DateTimeOffset.UtcNow;
            // A chegada de uma mensagem/ACK não confirma a conexão atual da Evolution.
            // O contrato genérico legado conserva seu comportamento de sinal de atividade.
            if (!EvolutionApiClient.Compativel(integracao))
            {
                integracao.Status = StatusIntegracao.Ativa;
                integracao.UltimoErro = null;
            }
            integracao.AtualizadoEm = DateTimeOffset.UtcNow;

            auditoria.Registrar(
                integracao.ContaPsicologoId,
                null,
                "EventoBridgeProcessado",
                nameof(EventoBridgeWhatsApp),
                evento.Id,
                "Evento do Bridge processado.",
                null,
                new { evento.TipoEvento, conversaId },
                ip,
                userAgent);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new ReceberEventoBridgeResponse(evento.Id, true, false, conversaId, "Evento processado.");
        }
        catch (Exception ex) when (ex is not RegraNegocioException)
        {
            evento.Processado = false;
            evento.ErroProcessamento = "Falha ao processar evento do Bridge.";
            integracao.Status = StatusIntegracao.Erro;
            integracao.UltimoErro = evento.ErroProcessamento;
            await dbContext.SaveChangesAsync(cancellationToken);
            throw new RegraNegocioException("Falha ao processar evento do Bridge.", StatusCodes.Status500InternalServerError);
        }
    }

    private async Task<Guid> ProcessarMensagemRecebidaAsync(
        IntegracaoWhatsApp integracao,
        string telefone,
        ReceberEventoBridgeRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.MensagemExternaId))
        {
            var mensagemExistente = await dbContext.MensagensWhatsApp.AsNoTracking().AnyAsync(
                item => item.ContaPsicologoId == integracao.ContaPsicologoId &&
                        item.MensagemExternaId == request.MensagemExternaId,
                cancellationToken);
            if (mensagemExistente)
                return Guid.Empty;
        }

        var telefoneHash = Data.Cifra.CifraDeColuna.HashTelefone(telefone);
        await using var travaContato = await Shared.Concorrencia.TravaOperacao.AdquirirAsync(dbContext, $"entrada-whatsapp:{integracao.Id:N}:{telefoneHash}", cancellationToken);
        var conversa = await dbContext.ConversasWhatsApp.Include(c => c.Paciente).ThenInclude(p => p!.Contatos)
            .FirstOrDefaultAsync(
                item => item.ContaPsicologoId == integracao.ContaPsicologoId &&
                        item.IntegracaoWhatsAppId == integracao.Id &&
                        item.TelefoneHash == telefoneHash &&
                        item.Status != StatusConversaWhatsApp.Finalizada &&
                        item.Status != StatusConversaWhatsApp.Bloqueada,
                cancellationToken);

        if (conversa is null)
        {

            conversa = new ConversaWhatsApp
            {
                Id = Guid.NewGuid(),
                ContaPsicologoId = integracao.ContaPsicologoId,
                IntegracaoWhatsAppId = integracao.Id,

                Telefone = telefone,
                NomeContato = string.IsNullOrWhiteSpace(request.NomeContato) ? null : request.NomeContato.Trim(),
                Status = StatusConversaWhatsApp.Aberta,
                CriadoEm = DateTimeOffset.UtcNow
            };
            dbContext.ConversasWhatsApp.Add(conversa);
        }

        await using var travaConversa = await Shared.Concorrencia.TravaOperacao.AdquirirAsync(dbContext, $"conversa-whatsapp:{conversa.Id:N}", cancellationToken);
        if (dbContext.Entry(conversa).State != EntityState.Added) await dbContext.Entry(conversa).ReloadAsync(cancellationToken);
        if (!Enum.IsDefined(request.TipoMensagem) || request.Conteudo?.Length > 4000 || request.MimeTipoAnexo?.Length > 150 || request.NomeArquivoAnexo?.Length > 255 || request.TamanhoAnexo < 0)
            throw new RegraNegocioException("Confira os metadados da mensagem.");
        var conteudoBruto = request.TipoMensagem == TipoMensagemWhatsApp.Texto ? request.Conteudo : JsonSerializer.Serialize(new { request.NomeArquivoAnexo, request.MimeTipoAnexo, request.TamanhoAnexo, Legenda = request.Conteudo, ConteudoNaoLido = true });
        var mensagem = new MensagemWhatsApp
        {
            Id = Guid.NewGuid(),
            ContaPsicologoId = integracao.ContaPsicologoId,
            ConversaWhatsAppId = conversa.Id,
            MensagemExternaId = string.IsNullOrWhiteSpace(request.MensagemExternaId) ? null : request.MensagemExternaId.Trim(),
            Direcao = DirecaoMensagem.Entrada,
            TipoMensagem = request.TipoMensagem,
            Conteudo = string.IsNullOrWhiteSpace(conteudoBruto) ? null : protecao.Proteger(conteudoBruto),
            Status = StatusMensagemWhatsApp.Recebida,
            RecebidaEm = DateTimeOffset.UtcNow,
            CriadoEm = DateTimeOffset.UtcNow
        };
        dbContext.MensagensWhatsApp.Add(mensagem);

        conversa.UltimaMensagemEm = DateTimeOffset.UtcNow;
        conversa.AtualizadoEm = DateTimeOffset.UtcNow;

        IdentidadeConversaWhatsApp.RegistrarAtividade(conversa);
        if (conversa.ResponsavelUsuarioId is not null)
            await EncaminhamentoWhatsApp.RegistrarPendenciaReservadaAsync(dbContext, conversa, cancellationToken);
        if (request.TipoMensagem != TipoMensagemWhatsApp.Texto && conversa.ResponsavelUsuarioId is null)
        {
            await EncaminhamentoWhatsApp.RegistrarAsync(dbContext, conversa, DestinoAtendimento.Psicologo, cancellationToken);
            RegistrarRespostaBot(integracao.ContaPsicologoId, conversa, "O recebimento do anexo foi registrado em acesso reservado ao psicólogo. Seu conteúdo não foi lido nem transcrito pelo assistente. A resposta humana não é imediata. Use MENU para assuntos de agenda.");
        }
        else if (conversa.ResponsavelUsuarioId is null)
            await ExecutarAcaoBotAsync(integracao, conversa, conteudoBruto, "", cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return conversa.Id;
    }

    private async Task AtualizarStatusMensagemAsync(
        Guid contaId,
        string? mensagemExternaId,
        StatusMensagemWhatsApp status,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mensagemExternaId))
            return;

        var mensagem = await dbContext.MensagensWhatsApp.FirstOrDefaultAsync(
            item => item.ContaPsicologoId == contaId && item.MensagemExternaId == mensagemExternaId,
            cancellationToken);
        if (mensagem is null)
            return;

        // Webhooks podem chegar fora de ordem. Uma confirmação antiga não regride leitura/entrega.
        if (mensagem.Status == StatusMensagemWhatsApp.Lida ||
            (mensagem.Status == StatusMensagemWhatsApp.Entregue && status != StatusMensagemWhatsApp.Lida)) return;
        mensagem.Status = status;
        if (status == StatusMensagemWhatsApp.Entregue || status == StatusMensagemWhatsApp.Enviada)
            mensagem.EnviadaEm ??= DateTimeOffset.UtcNow;
        if (status == StatusMensagemWhatsApp.Lida)
            mensagem.LidaEm = DateTimeOffset.UtcNow;
        if (status == StatusMensagemWhatsApp.Falhou)
            mensagem.ErroEnvio = "Falha reportada pelo Bridge.";
    }

    private static string NormalizarTelefone(string telefone)
    {
        var digitos = DigitosRegex().Replace(telefone ?? string.Empty, string.Empty);
        if (digitos.Length < 8)
            throw new RegraNegocioException("Telefone do evento Bridge inválido.");
        return digitos;
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex DigitosRegex();
}
