using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Psique.Api.Models;
using Psique.Api.Services.Agenda;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Texto;
using Psique.Api.Shared.Excecoes;
using Psique.Api.Shared.Concorrencia;
namespace Psique.Api.Services.WhatsApp;

public sealed partial class BridgeWhatsAppService
{
    private sealed class EstadoAdministrativo
    {
        public string Acao { get; set; } = "";
        public Guid TipoId { get; set; }
        public ModalidadeAtendimento Modalidade { get; set; }
        public Guid? ConsultaId { get; set; }
        public DateTimeOffset? ConsultaInicio { get; set; }
        public StatusConsulta? ConsultaStatus { get; set; }
        public DateTimeOffset? ConsultaFim { get; set; }
        public Guid? PacienteRevisadoId { get; set; }
        public Guid? PacienteEscolhidoId { get; set; }
        public DateOnly? Dia { get; set; }
        public List<Guid> Consultas { get; set; } = [];
        public List<string> TiposModalidades { get; set; } = [];
        public List<DateTimeOffset> Horarios { get; set; } = [];
        public DateTimeOffset Inicio { get; set; }
        public Guid? ConfirmacaoId { get; set; }
        public int Invalidas { get; set; }
    }

    private static readonly HashSet<string> AberturasSaudacao = ["oi", "oii", "oie", "ola", "opa", "menu", "voltar"];
    private static readonly HashSet<string> PalavrasSaudacao = ["oi", "oii", "oie", "ola", "opa", "menu", "voltar", "bom", "boa", "dia", "tarde", "noite", "tudo", "bem", "td", "blz", "beleza", "e", "ai", "como", "vai"];

    /// <summary>
    /// "Oi, boa tarde!", "Olá, tudo bem?" e "menu." abrem o menu. Só vale quando a mensagem inteira é saudação;
    /// "tarde" sozinho continua sendo resposta de período, e qualquer frase com conteúdo segue como mensagem livre.
    /// </summary>
    private static bool EhSaudacaoOuMenu(string texto)
    {
        var palavras = texto.Split(texto.Where(c => !char.IsLetter(c)).Distinct().ToArray(), StringSplitOptions.RemoveEmptyEntries);
        if (palavras.Length is 0 or > 6 || !palavras.All(PalavrasSaudacao.Contains)) return false;
        var juntas = string.Join(' ', palavras);
        return palavras.Any(AberturasSaudacao.Contains) || juntas.Contains("bom dia") || juntas.Contains("boa tarde") || juntas.Contains("boa noite");
    }

    private static string NormalizarOpcao(string? texto) => string.Join(' ', TextoNormalizado.ParaComparacao(texto ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    private static string? AcaoLocal(string t) => t switch
    {
        "agendar" or "quero agendar" => "agendar",
        "cancelar" or "quero cancelar" => "cancelar",
        "remarcar" or "quero remarcar" => "remarcar",
        "confirmar presenca" => "presenca", "horarios" => "horarios", "lista de espera" => "espera", _ => null
    };

    public async Task ExecutarAcaoBotAsync(IntegracaoWhatsApp integracao, ConversaWhatsApp conversa, string? conteudo, string intencao, CancellationToken ct)
    {
        if (conversa.ResponsavelUsuarioId is not null) return;
        var contaId = integracao.ContaPsicologoId;
        if (conversa.ContaPsicologoId != contaId) throw new RegraNegocioException("Conversa não pertence à integração.");
        var config = await dbContext.ConfiguracoesAssistente.AsNoTracking().SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId, ct) ?? new();
        var agenda = await dbContext.ConfiguracoesAtendimento.AsNoTracking().SingleOrDefaultAsync(c => c.ContaPsicologoId == contaId && c.Ativo, ct);
        var recepcao = (await EncaminhamentoWhatsApp.ElegiveisAsync(dbContext, contaId, DestinoAtendimento.Recepcao, ct)).Length > 0;
        var texto = NormalizarOpcao(conteudo);
        var sessao = await dbContext.SessoesBot.SingleOrDefaultAsync(s => s.ContaPsicologoId == contaId && s.ConversaWhatsAppId == conversa.Id && s.Status == StatusSessaoBot.Aberta, ct);
        if (sessao?.ExpiraEm <= DateTimeOffset.UtcNow) { sessao.Status = StatusSessaoBot.Finalizada; sessao = null; }
        var nova = sessao is null;
        if (sessao is null)
        {
            sessao = new() { Id = Guid.NewGuid(), ContaPsicologoId = contaId, ConversaWhatsAppId = conversa.Id, EtapaAtual = "destino" };
            dbContext.SessoesBot.Add(sessao);
        }
        var estado = sessao.DadosTemporariosJson is null ? new EstadoAdministrativo() : JsonSerializer.Deserialize<EstadoAdministrativo>(protecao.Desproteger(sessao.DadosTemporariosJson)) ?? new();
        sessao.ExpiraEm = DateTimeOffset.UtcNow.AddMinutes(30);
        sessao.AtualizadoEm = DateTimeOffset.UtcNow;
        var resposta = "";
        var recibo = false;
        var acao = AcaoLocal(texto);
        if (texto is "psicologo" or "falar com o psicologo" or "falar com a psicologa" || (sessao.EtapaAtual == "destino" && texto == "3"))
        { await Encaminhar(DestinoAtendimento.Psicologo); return; }
        if (texto is "recepcao" or "atendente" or "humano" or "atendimento humano" or "falar com uma pessoa" || (sessao.EtapaAtual == "destino" && texto == "2"))
        { await Encaminhar(DestinoAtendimento.Recepcao); return; }
        if (EhSaudacaoOuMenu(texto))
        { estado = new(); sessao.EtapaAtual = "destino"; resposta = Menu(); }
        else if (sessao.EtapaAtual == "destino" && texto == "1")
        { sessao.EtapaAtual = "acao"; resposta = Acoes(); }
        else
        {
            if (sessao.EtapaAtual == "acao") acao ??= texto switch { "1" => "agendar", "2" => "cancelar", "3" => "remarcar", "4" => "presenca", "5" => "horarios", "6" => "espera", _ => null };
            // Confirmação é uma decisão local explícita. Nunca delegar ao modelo nem aceitar "sim" fora desta etapa.
            if (sessao.EtapaAtual == "revisao")
            {
                if (texto == "confirmar" && estado.ConfirmacaoId is not null)
                {
                    await using var travaAgenda = await TravaOperacao.AdquirirAsync(dbContext, $"agenda:{contaId:N}", ct);
                    await using var transacao = dbContext.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory" ? null : await dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
                    var anteriores = dbContext.ChangeTracker.Entries().Select(e => (e.Entity, e.State, Valores: e.CurrentValues.Clone())).ToArray();
                    try
                    {
                        if (!IdentidadeConversaWhatsApp.Valida(conversa) || estado.PacienteRevisadoId != conversa.PacienteId) throw new RegraNegocioException("A identificação expirou. O psicólogo precisa conferi-la novamente.");
                        if (estado.ConsultaId is not null)
                        {
                            var atual = await dbContext.Consultas.AsNoTracking().SingleOrDefaultAsync(c => c.Id == estado.ConsultaId && c.ContaPsicologoId == contaId && c.PacienteId == conversa.PacienteId, ct);
                            if (atual is null || atual.InicioEm != estado.ConsultaInicio || atual.Status != estado.ConsultaStatus || atual.FimEm != estado.ConsultaFim || atual.TipoAtendimentoId != estado.TipoId || atual.Modalidade != estado.Modalidade)
                                throw new RegraNegocioException("A consulta mudou desde a revisão. Escolha novamente.");
                        }
                        if (agenda is null || !config.AutoatendimentoAtivo) throw new RegraNegocioException("O autoatendimento está indisponível.");
                        estado.ConfirmacaoId = null;
                        sessao.EtapaAtual = "acao";
                        if (estado.Acao == "espera")
                        {
                            if (!agenda.PermiteListaEspera) throw new RegraNegocioException("A lista de espera está desativada.");
                            if (!await dbContext.ListaEspera.AnyAsync(l => l.ContaPsicologoId == contaId && l.PacienteId == conversa.PacienteId && (l.Status == StatusListaEspera.Aguardando || l.Status == StatusListaEspera.Contatado), ct))
                                dbContext.ListaEspera.Add(new() { Id = Guid.NewGuid(), ContaPsicologoId = contaId, PacienteId = conversa.PacienteId!.Value, Origem = OrigemConsulta.Chatbot });
                            resposta = "Sua inclusão na lista de espera foi registrada. A equipe acompanha a lista; não há aviso automático de vaga garantido.";
                        }
                        else
                        {
                            if (consultas is null) throw new RegraNegocioException("O serviço de agenda está indisponível.");
                            if ((estado.Acao is "agendar" or "remarcar") && !agenda.PermiteAgendamentoWhatsApp) throw new RegraNegocioException("O agendamento por este canal está desativado.");
                            if (estado.Acao == "agendar" && !await OfertaValida(estado.TipoId, estado.Modalidade)) throw new RegraNegocioException("A oferta mudou. Escolha novamente o tipo e a modalidade.");
                            var resultado = await consultas.ExecutarPeloPacienteAsync(contaId, conversa.Id, estado.Acao, estado.ConsultaId, estado.TipoId, estado.Modalidade, estado.Inicio, ct);
                            resposta = estado.Acao switch
                            {
                                "cancelar" => "Cancelamento registrado.", "presenca" => "Presença confirmada.",
                                _ => resultado.Status == StatusConsulta.AguardandoConfirmacao ? "Pedido registrado, aguardando aprovação da equipe. A presença não aprova esse pedido." : "Horário registrado na agenda."
                            };
                        }
                        recibo = true;
                        estado = new();
                        SalvarEstado();
                        RegistrarRespostaBot(contaId, conversa, resposta, true);
                        await dbContext.SaveChangesAsync(ct);
                        if (transacao is not null) await transacao.CommitAsync(ct);
                        return;
                    }
                    catch (RegraNegocioException erro)
                    {
                        if (transacao is not null) await transacao.RollbackAsync(ct);
                        RestaurarRastreamento();
                        estado.ConfirmacaoId = null;
                        sessao.EtapaAtual = "acao";
                        resposta = erro.Message + " Nenhuma nova confirmação foi registrada. Use MENU ou peça PSICÓLOGO.";
                    }
                    catch
                    {
                        if (transacao is not null) await transacao.RollbackAsync(CancellationToken.None);
                        RestaurarRastreamento();
                        throw;
                    }
                    void RestaurarRastreamento()
                    {
                        foreach (var entrada in dbContext.ChangeTracker.Entries().ToArray())
                        {
                            var anterior = anteriores.FirstOrDefault(a => ReferenceEquals(a.Entity, entrada.Entity));
                            if (anterior.Entity is null) entrada.State = EntityState.Detached;
                            else { entrada.CurrentValues.SetValues(anterior.Valores); entrada.State = anterior.State; }
                        }
                    }
                }
                else if (texto.Length > 0 && !texto.All(char.IsAsciiDigit))
                {
                    estado.ConfirmacaoId = null;
                    sessao.EtapaAtual = "destino";
                    await Encaminhar(DestinoAtendimento.Psicologo);
                    return;
                }
                else resposta = "Para autorizar somente a ação revisada, responda CONFIRMAR. Para desistir, MENU.";
            }
            else
            {
                // A interpretação não recebe nomes, identificadores, consultas nem o histórico. Só propõe slots.
                if (acao is null && !EntradaLocalDaEtapa(texto, sessao.EtapaAtual) && config.IaInterpretacaoAtiva && interpretacao is not null)
                {
                    await EncaminhamentoWhatsApp.RegistrarPendenciaReservadaAsync(dbContext, conversa, ct);
                    var proposta = await interpretacao.InterpretarAsync(contaId, conteudo ?? "", sessao.EtapaAtual ?? "destino", config.LimiteRequisicoesIa, ct);
                    if (proposta is not null)
                    {
                        if (proposta.Intencao == "psicologo" || proposta.Intencao == "relato") { await Encaminhar(DestinoAtendimento.Psicologo); return; }
                        if (proposta.Intencao == "recepcao") { await Encaminhar(DestinoAtendimento.Recepcao); return; }
                        acao = AcaoLocal(proposta.Intencao);
                        if (sessao.EtapaAtual == "dia" && proposta.Dia is not null) texto = NormalizarOpcao(proposta.Dia + (proposta.Periodo is null ? "" : " " + proposta.Periodo));
                        if (sessao.EtapaAtual == "periodo" && proposta.Periodo is not null) texto = proposta.Periodo;
                        if (sessao.EtapaAtual is "consulta" or "tipo" or "horario" && proposta.Opcao is > 0) texto = proposta.Opcao.Value.ToString(CultureInfo.InvariantCulture);
                    }
                }
                if (acao is not null)
                {
                    estado = new() { Acao = acao, PacienteEscolhidoId = conversa.PacienteId };
                    if (!config.AutoatendimentoAtivo || agenda is null) { await Encaminhar(DestinoAtendimento.Recepcao); return; }
                    if (acao == "horarios") { resposta = await OferecerTipos(); }
                    else if (!IdentidadeConversaWhatsApp.Valida(conversa))
                    {
                        // Apenas localizar candidatos, sem usar nenhum deles como autorização.
                        var hash = Data.Cifra.CifraDeColuna.HashTelefone(conversa.Telefone);
                        var candidatos = await dbContext.ContatosPaciente.Where(c => c.ContaPsicologoId == contaId && c.ValorHash == hash && (c.TipoContato == TipoContato.Telefone || c.TipoContato == TipoContato.WhatsApp)).Select(c => c.PacienteId).Distinct().CountAsync(ct);
                        sessao.IntencaoAtual = candidatos switch { 0 => "ContatoNaoIdentificado", 1 => "IdentificacaoPendente", _ => "IdentificacaoAmbigua" };
                        await Encaminhar(DestinoAtendimento.Psicologo, "Para proteger seus dados, o psicólogo precisa conferir sua identificação antes de consultar ou alterar sua agenda."); return;
                    }
                    else if (acao == "espera")
                    {
                        if (!agenda.PermiteListaEspera) { resposta = "A lista de espera está desativada. Use MENU ou peça PSICÓLOGO."; sessao.EtapaAtual = "acao"; }
                        else Revisar("Entrar na lista de espera, sem garantia de vaga ou aviso automático.");
                    }
                    else if (acao == "agendar")
                    {
                        if (!agenda.PermiteAgendamentoWhatsApp) { await Encaminhar(DestinoAtendimento.Recepcao); return; }
                        resposta = await OferecerTipos();
                    }
                    else
                    {
                        var futuras = await dbContext.Consultas.AsNoTracking().Where(c => c.ContaPsicologoId == contaId && c.PacienteId == conversa.PacienteId && c.InicioEm > DateTimeOffset.UtcNow && (c.Status == StatusConsulta.Agendada || c.Status == StatusConsulta.Confirmada || c.Status == StatusConsulta.AguardandoConfirmacao)).OrderBy(c => c.InicioEm).Take(30).ToArrayAsync(ct);
                        estado.Consultas = futuras.Select(c => c.Id).ToList(); sessao.EtapaAtual = "consulta";
                        resposta = futuras.Length == 0 ? "Não há consultas futuras disponíveis para esta ação. Use MENU." : "Escolha a consulta exata:\n" + string.Join('\n', futuras.Select((c, i) => $"{i + 1}. {Local(c.InicioEm):dd/MM/yyyy HH:mm} — {c.Status}"));
                    }
                }
                else if (sessao.EtapaAtual == "tipo" && Numero(texto, estado.TiposModalidades.Count, out var indiceTipo))
                {
                    var partes = estado.TiposModalidades[indiceTipo].Split('|'); estado.TipoId = Guid.Parse(partes[0]); estado.Modalidade = Enum.Parse<ModalidadeAtendimento>(partes[1]);
                    sessao.EtapaAtual = "dia"; resposta = Variar(sessao.Id, "Qual dia? Responda HOJE, AMANHÃ ou dd/MM/aaaa.", "Qual dia você prefere? Pode responder HOJE, AMANHÃ ou dd/MM/aaaa.") + " Também aceito AMANHÃ À TARDE. MENU volta ao início.";
                }
                else if (sessao.EtapaAtual == "consulta" && Numero(texto, estado.Consultas.Count, out var indiceConsulta))
                {
                    if (!IdentidadeConversaWhatsApp.Valida(conversa)) { await Encaminhar(DestinoAtendimento.Psicologo); return; }
                    var alvo = await dbContext.Consultas.AsNoTracking().SingleOrDefaultAsync(c => c.Id == estado.Consultas[indiceConsulta] && c.ContaPsicologoId == contaId && c.PacienteId == conversa.PacienteId, ct);
                    if (alvo is null) resposta = "A consulta mudou. Use MENU para escolher novamente.";
                    else
                    {
                        estado.ConsultaId = alvo.Id; estado.ConsultaInicio = alvo.InicioEm; estado.ConsultaStatus = alvo.Status; estado.ConsultaFim = alvo.FimEm; estado.PacienteEscolhidoId = conversa.PacienteId; estado.TipoId = alvo.TipoAtendimentoId; estado.Modalidade = alvo.Modalidade;
                        if (agenda is null || (estado.Acao == "cancelar" && (agenda.ExigeJustificativaCancelamento || (alvo.InicioEm - DateTimeOffset.UtcNow).TotalHours < (agenda.AntecedenciaCancelamentoHoras ?? 0))) || (estado.Acao == "remarcar" && (!agenda.PermiteAgendamentoWhatsApp || (alvo.InicioEm - DateTimeOffset.UtcNow).TotalHours < (agenda.AntecedenciaRemarcacaoHoras ?? 0))))
                        { await Encaminhar(DestinoAtendimento.Psicologo, "Essa solicitação precisa ser avaliada pelo psicólogo conforme as regras do consultório."); return; }
                        if (estado.Acao == "presenca" && alvo.Status == StatusConsulta.AguardandoConfirmacao) resposta = "Este agendamento aguarda aprovação da equipe. Confirmar presença não aprova o pedido. Use MENU.";
                        else if (estado.Acao == "remarcar") { sessao.EtapaAtual = "dia"; resposta = "Qual o novo dia? HOJE, AMANHÃ ou dd/MM/aaaa."; }
                        else Revisar($"{(estado.Acao == "cancelar" ? "Cancelar consulta" : "Confirmar presença")} de {Local(alvo.InicioEm):dd/MM/yyyy HH:mm}.");
                    }
                }
                else if (sessao.EtapaAtual == "dia" && TentarDia(texto, agenda, out var dia, out var periodo))
                { estado.Dia = dia; sessao.EtapaAtual = "periodo"; resposta = periodo is null ? "Qual período? MANHÃ, TARDE ou NOITE." : await OferecerHorarios(periodo); }
                else if (sessao.EtapaAtual == "periodo" && texto is "manha" or "tarde" or "noite") resposta = await OferecerHorarios(texto);
                else if (sessao.EtapaAtual == "horario" && Numero(texto, estado.Horarios.Count, out var indiceHora))
                {
                    estado.Inicio = estado.Horarios[indiceHora];
                    if (estado.Acao == "horarios") { resposta = "Disponibilidade consultada. Para reservar, escolha AGENDAR e confirme a identificação."; sessao.EtapaAtual = "acao"; }
                    else Revisar($"{(estado.Acao == "remarcar" ? $"Remarcar consulta de {Local(estado.ConsultaInicio!.Value):dd/MM/yyyy HH:mm} para" : "Agendar para")} {Local(estado.Inicio):dd/MM/yyyy HH:mm}, modalidade {estado.Modalidade}.");
                }
                else if (sessao.EtapaAtual is "dia" or "periodo" && (EntradaLocalDaEtapa(texto, sessao.EtapaAtual) || texto.Length <= 10 && texto.All(c => char.IsAsciiDigit(c) || c == '/')))
                {
                    estado.Invalidas++;
                    if (estado.Invalidas >= 2) { await Encaminhar(DestinoAtendimento.Recepcao); return; }
                    resposta = "Não encontrei essa opção de data ou período. Use HOJE, AMANHÃ, dd/MM/aaaa ou MANHÃ, TARDE e NOITE na etapa indicada. MENU volta ao início.";
                }
                else if (texto.Length > 0 && !texto.All(char.IsAsciiDigit))
                { await Encaminhar(DestinoAtendimento.Psicologo); return; }
                else
                {
                    estado.Invalidas++;
                    if (estado.Invalidas >= 2) { await Encaminhar(DestinoAtendimento.Recepcao); return; }
                    resposta = "Essa opção não está disponível nesta etapa. Responda uma das opções oferecidas ou MENU.";
                }
            }
        }
        if (nova && !resposta.Contains("assistente virtual", StringComparison.Ordinal)) resposta = ConfiguracaoAssistenteService.ApresentacaoObrigatoria + "\n" + resposta;
        SalvarEstado();
        RegistrarRespostaBot(contaId, conversa, resposta, recibo);

        void SalvarEstado() => sessao.DadosTemporariosJson = protecao.Proteger(JsonSerializer.Serialize(estado));
        DateTimeOffset Local(DateTimeOffset data) => TimeZoneInfo.ConvertTime(data, FusoHorarioConta.Resolver(agenda?.FusoHorario));
        string Acoes() => "1. Agendar\n2. Cancelar\n3. Remarcar\n4. Confirmar presença\n5. Horários\n6. Lista de espera\nPSICÓLOGO a qualquer momento. MENU volta ao início.";
        string Menu() => ConfiguracaoAssistenteService.ApresentacaoObrigatoria + (config.ComplementoBoasVindas.Length == 0 ? "" : " " + config.ComplementoBoasVindas) + "\n1. Agenda\n" + (recepcao ? "2. Recepção humana\n" : "Recepção indisponível. Você pode pedir contato com o psicólogo.\n") + "3. Psicólogo (contato reservado e assíncrono)";
        void Revisar(string descricao)
        {
            estado.PacienteRevisadoId = estado.PacienteEscolhidoId;
            estado.ConfirmacaoId = Guid.NewGuid(); sessao.EtapaAtual = "revisao";
            resposta = descricao + (agenda is null ? "" : $" Regras: cancelamento com {agenda.AntecedenciaCancelamentoHoras ?? 0}h; remarcação com {agenda.AntecedenciaRemarcacaoHoras ?? 0}h de antecedência. Pagamentos e exceções dependem da equipe.") + " Responda CONFIRMAR para autorizar esta ação uma única vez ou MENU para desistir.";
        }
        async Task<bool> OfertaValida(Guid tipoId, ModalidadeAtendimento modalidade) =>
            await dbContext.TiposAtendimento.AnyAsync(t => t.Id == tipoId && t.ContaPsicologoId == contaId && t.Ativo, ct) &&
            (config.TiposAtendimentoIds.Length == 0 || ConfiguracaoAssistenteService.Ids(config.TiposAtendimentoIds).Contains(tipoId)) &&
            (config.Modalidades.Length == 0 || config.Modalidades.Split(',').Contains(modalidade.ToString()));
        async Task<string> OferecerTipos()
        {
            var ids = ConfiguracaoAssistenteService.Ids(config.TiposAtendimentoIds);
            var tipos = await dbContext.TiposAtendimento.AsNoTracking().Where(t => t.ContaPsicologoId == contaId && t.Ativo && (ids.Length == 0 || ids.Contains(t.Id))).OrderBy(t => t.Nome).ToArrayAsync(ct);
            var modalidades = config.Modalidades.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Enum.Parse<ModalidadeAtendimento>).ToArray();
            estado.TiposModalidades = tipos.SelectMany(t => (modalidades.Length == 0 ? new[] { t.ModalidadePadrao } : modalidades).Select(m => $"{t.Id}|{m}")).ToList();
            sessao.EtapaAtual = "tipo";
            return estado.TiposModalidades.Count == 0 ? "Não há oferta de atendimento configurada. Use PSICÓLOGO." : "Escolha tipo e modalidade:\n" + string.Join('\n', estado.TiposModalidades.Select((v, i) => { var p = v.Split('|'); var t = tipos.Single(t => t.Id == Guid.Parse(p[0])); return $"{i + 1}. {t.Nome} — {p[1]} ({t.DuracaoMinutos} min)"; }));
        }
        async Task<string> OferecerHorarios(string periodo)
        {
            if (agenda is null) return "Agenda indisponível. Use PSICÓLOGO.";
            var tipo = await dbContext.TiposAtendimento.AsNoTracking().SingleOrDefaultAsync(t => t.Id == estado.TipoId && t.ContaPsicologoId == contaId && t.Ativo, ct);
            if (tipo is null) return "A oferta mudou. Use MENU.";
            var livres = await CalcularHorariosLivresBotAsync(contaId, agenda, 1000, ct, tipo.DuracaoMinutos);
            estado.Horarios = livres.Where(h => DateOnly.FromDateTime(Local(h).DateTime) == estado.Dia && (periodo == "manha" ? Local(h).Hour is >= 6 and < 12 : periodo == "tarde" ? Local(h).Hour is >= 12 and < 18 : Local(h).Hour >= 18)).Take(12).ToList();
            sessao.EtapaAtual = "horario";
            return estado.Horarios.Count == 0 ? "Não há horários disponíveis nesse período. Use VOLTAR ou LISTA DE ESPERA." : "Escolha um horário disponível:\n" + string.Join('\n', estado.Horarios.Select((h, i) => $"{i + 1}. {Local(h):dd/MM/yyyy HH:mm}"));
        }
        async Task Encaminhar(DestinoAtendimento destino, string? motivo = null)
        {
            var destinoEfetivo = destino == DestinoAtendimento.Recepcao && !recepcao ? DestinoAtendimento.Psicologo : destino;
            if (motivo is null && await dbContext.SolicitacoesAtendimento.AnyAsync(s => s.ContaPsicologoId == contaId && s.ConversaWhatsAppId == conversa.Id && s.Destino == destinoEfetivo && s.Estado != EstadoSolicitacaoAtendimento.Concluido, ct))
            {
                if (destinoEfetivo == DestinoAtendimento.Psicologo)
                    await EncaminhamentoWhatsApp.RegistrarPendenciaReservadaAsync(dbContext, conversa, ct);
                estado.ConfirmacaoId = null; sessao.EtapaAtual = "destino"; SalvarEstado(); return;
            }
            // O texto e a saída livre do provedor nunca se tornam eventos administrativos.
            await EncaminhamentoWhatsApp.RegistrarAsync(dbContext, conversa, destino, ct);
            estado.ConfirmacaoId = null; sessao.EtapaAtual = "destino"; SalvarEstado();
            var aviso = motivo ?? (destino == DestinoAtendimento.Psicologo ? "Sua mensagem foi registrada em acesso reservado ao psicólogo. Não realizo atendimento psicológico nem acompanho este canal continuamente. Não há garantia de resposta imediata. Use MENU para continuar com a agenda." : conversa.Destino == DestinoAtendimento.Recepcao ? "Solicitação administrativa registrada para a recepção. A resposta depende da disponibilidade da equipe. Use MENU para continuar." : "A recepção está indisponível. Sua solicitação foi encaminhada ao psicólogo, sem garantia de resposta imediata.");
            RegistrarRespostaBot(contaId, conversa, (nova ? ConfiguracaoAssistenteService.ApresentacaoObrigatoria + "\n" : "") + aviso);
        }
    }

    private static string Variar(Guid id, string primeira, string segunda) => id.ToByteArray()[0] % 2 == 0 ? primeira : segunda;
    private static bool Numero(string texto, int limite, out int indice) { indice = -1; if (!int.TryParse(texto, out var numero) || numero < 1 || numero > limite) return false; indice = numero - 1; return true; }
    private static bool EntradaLocalDaEtapa(string texto, string? etapa) => texto.All(char.IsAsciiDigit) || (etapa is "dia" or "periodo" && (texto is "hoje" or "amanha" or "amanha a tarde" or "manha" or "tarde" or "noite" || DateOnly.TryParseExact(texto, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)));
    private static bool TentarDia(string texto, ConfiguracaoAtendimento? agenda, out DateOnly dia, out string? periodo)
    {
        periodo = texto == "amanha a tarde" ? "tarde" : null;
        var hoje = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, FusoHorarioConta.Resolver(agenda?.FusoHorario)).DateTime);
        dia = texto switch { "hoje" => hoje, "amanha" or "amanha a tarde" => hoje.AddDays(1), _ => default };
        if (dia == default && !DateOnly.TryParseExact(texto, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out dia)) return false;
        return dia >= hoje && dia <= hoje.AddDays(21);
    }
    private void RegistrarRespostaBot(Guid contaId, ConversaWhatsApp conversa, string resposta, bool recibo = false)
    {
        dbContext.MensagensWhatsApp.Add(new() { Id = Guid.NewGuid(), ContaPsicologoId = contaId, ConversaWhatsAppId = conversa.Id,
            Direcao = DirecaoMensagem.Saida, FinalidadeSaida = recibo ? FinalidadeSaidaWhatsApp.Recibo : FinalidadeSaidaWhatsApp.Menu,
            Visibilidade = VisibilidadeMensagem.EventoAdministrativo, Conteudo = protecao.Proteger(resposta), Status = StatusMensagemWhatsApp.Pendente });
        conversa.AtualizadoEm = DateTimeOffset.UtcNow;
    }
}
