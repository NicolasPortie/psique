# WhatsApp, Bridge e Chatbot Administrativo

## Objetivo

Este documento define a modelagem e as regras do WhatsApp e do chatbot administrativo.

O chatbot nao realiza atendimento psicologico.

## Papel do Chatbot

Pode fazer:

- agendar consulta;
- remarcar consulta;
- cancelar consulta;
- confirmar presenca;
- consultar horarios;
- enviar lembretes;
- responder duvidas administrativas;
- encaminhar para humano.

Nao pode fazer:

- terapia;
- diagnostico;
- interpretacao de sintomas;
- orientacao psicologica;
- gerar laudo ou relatorio;
- coletar relato intimo sem necessidade;
- conduzir crise clinica sem humano.

## Fluxo

```txt
Paciente no WhatsApp
  -> Bridge WhatsApp
  -> API da Psique
  -> Identificacao da ContaPsicologo
  -> Motor administrativo do bot
  -> Regras de agenda/consulta
  -> Bridge WhatsApp
  -> Paciente
```

## IntegracoesWhatsApp

O transporte implementado usa Evolution API v2, com instância e chave exclusivas
por conta. Veja a [decisão de entrega](../adr/0005-entrega-whatsapp-e-concorrencia.md)
e o [procedimento de conexão](../05-operacao/WHATSAPP_EVOLUTION.md).

Campos principais:

```txt
Id
ContaPsicologoId
Nome
Provedor
Instancia
UrlBaseBridge
TokenCriptografado
NumeroWhatsApp
Status
Ativo
CriadoEm
AtualizadoEm
```

Regras:

- token criptografado;
- pertence a uma conta;
- webhook deve identificar a conta pela integracao/token;
- nao expor token pela API.

## ConversasWhatsApp

Campos principais:

```txt
Id
ContaPsicologoId
IntegracaoWhatsAppId
PacienteId
Telefone
NomeContato
Status
UltimaMensagemEm
AtendimentoHumanoNecessario
MotivoAtendimentoHumano
CriadoEm
AtualizadoEm
```

Regras:

- pode existir sem paciente vinculado;
- se detectar mensagem sensivel, marcar atendimento humano;
- listagens nao devem expor conteudo clinico.

Passagem para a equipe (`Status = AtendimentoHumano`, `AtendimentoHumanoNecessario = true`):

- o paciente pede uma pessoa ("atendente", "falar com a equipe", "recepcao" e termos parecidos);
- o assistente nao entende duas mensagens seguidas;
- o pedido depende do cadastro e o paciente nao foi identificado pelo telefone;
- a agenda ainda nao foi configurada;
- a mensagem tem conteudo sensivel (resposta inclui CVV 188 e SAMU 192).

Em todos os casos o assistente responde ao paciente avisando a transicao, encerra as sessoes do bot,
avisa quem tem a permissao Conversas e registra auditoria. Enquanto a conversa esta com a equipe, o
assistente fica em silencio. A equipe pode devolver a conversa ao assistente
(`POST /whatsapp/conversas/{id}/devolver-ao-assistente`), o que limpa a marca e o motivo.

## MensagensWhatsApp

Campos principais:

```txt
Id
ContaPsicologoId
ConversaWhatsAppId
MensagemExternaId
LembreteId
EnvioIniciadoEm
Direcao
TipoMensagem
Conteudo
Status
EnviadaEm
RecebidaEm
LidaEm
ErroEnvio
CriadoEm
```

Regras:

- conteudo criptografado;
- evitar armazenar relato clinico desnecessario;
- usar `MensagemExternaId` para idempotencia;
- considerar mascaramento/resumo/descarte para conteudo sensivel.
- Mensagem Pendente não comprova envio: o lembrete vinculado permanece Agendado
  até o provedor aceitar a mensagem e devolver seu identificador.
- Enviada significa aceite do provedor; Entregue e Lida dependem de confirmação.
- Tentativas iniciadas sem confirmação exigem conferência antes de um novo envio;
  não são repetidas automaticamente, inclusive após reinício da API.
- Confirmações anteriores ao retorno do envio são preservadas e correlacionadas;
  eventos fora de ordem não fazem uma mensagem lida voltar a entregue.

## EventosBridgeWhatsApp

Campos principais:

```txt
Id
ContaPsicologoId
IntegracaoWhatsAppId
EventoExternoId
TipoEvento
PayloadHash
PayloadJson
Processado
ProcessadoEm
ErroProcessamento
CriadoEm
```

Regras:

- payload criptografado ou minimizado;
- processamento idempotente;
- falhas rastreadas;
- eventos pertencem a conta.

## SessoesBot

Campos principais:

```txt
Id
ContaPsicologoId
ConversaWhatsAppId
PacienteId
IntencaoAtual
EtapaAtual
DadosTemporariosJson
Status
ExpiraEm
CriadoEm
AtualizadoEm
```

Regras:

- guardar apenas dados administrativos temporarios;
- expirar sessoes antigas;
- nao armazenar dados clinicos detalhados.

## Recepção administrativa segura

Esta seção descreve o comportamento implementado. Não é homologação com telefone
real nem parecer ético; o transporte e a IA externa dependem de configuração do operador.

### Quem vê o quê

| Destino da conversa | Onde aparece | Conteúdo |
| --- | --- | --- |
| `Recepcao` | Fila administrativa em `/conversas` (permissão Conversas) | Solicitações estruturadas, identificador do contato, estado e responsável. Nunca o texto livre original. |
| `Psicologo` | Caixa reservada em `/conversas/reservadas` (somente `AcessoClinico`) | Mensagens livres decifradas sob demanda, com auditoria. |

- Todo texto livre do paciente é guardado cifrado e fica reservado ao psicólogo, mesmo se
  parecer administrativo. A classificação nunca libera um relato para a recepção, e não há
  lista de palavras como fronteira de acesso.
- A recepção só recebe DTOs/projeções administrativas produzidas pelo back-end; o conteúdo
  original não é enviado ao navegador administrativo, prévia nem cache.
- Trocar o destino não reclassifica o histórico nem libera relatos anteriores. Relato recebido
  depois de a recepção assumir cria nova pendência reservada (`PendenciaReservadaEm`),
  independente do destino administrativo, e permanece visível ao psicólogo até ser concluída
  (`POST /{id}/reservada/concluir`, com o carimbo lido para recusar confirmação ultrapassada).
- Encaminhar, devolver, finalizar e bloquear só são aceitos se não houver responsável ou se o ator
  for o responsável; outro responsável elegível recebe 409. A regra é do back-end.

### Identidade

O telefone localiza candidatos dentro da conta, mas não autentica. O vínculo com paciente é feito
somente pelo psicólogo (`POST /{id}/vincular-paciente`), com método e referência da evidência
(cifrados), e expira por inatividade. Telefone compartilhado ou ambíguo não escolhe o primeiro contato.

### Fluxo e confirmação

O motor aceita eventos normalizados da etapa (opções numéricas, `CONFIRMAR`, `VOLTAR`, `MENU`) e a
gramática administrativa delimitada. Cancelar e remarcar exigem a consulta exata e uma revisão
explícita; texto livre na revisão invalida a confirmação e vai para a caixa reservada; só a palavra
exata confirma a ação vigente. Repetir a confirmação não duplica a ação.
Mensagem feita só de saudação ("Oi, boa tarde!", "Olá, tudo bem?", "menu.") abre o menu e não cria
pendência reservada; o vocabulário é fechado e qualquer palavra fora dele (inclusive "tarde" sozinho,
que é resposta de período) segue a regra de texto livre.

### Configuração do assistente

`GET/PUT /api/v1/whatsapp/assistente` e `POST /api/v1/whatsapp/assistente/restaurar-padroes`
(restaurar não apaga conversas nem pendências). Preferências por conta: autoatendimento, recepção
ou equipe, tipos e modalidades, horário e orientação, texto complementar e interpretação por IA com
limite diário (1 a 10000). As regras de agenda continuam em `ConfiguracaoAtendimento`.

### IA opcional

Desligada por padrão e habilitada por conta. Exige, no servidor, `Assistente:Ia:Chave` e
`Assistente:Ia:Modelo` (variáveis `Assistente__Ia__Chave` e `Assistente__Ia__Modelo`); sem elas a
interface informa "IA indisponível" e o assistente segue pelo fluxo local. Adaptador HTTP OpenAI
Responses com JSON Schema, sem ferramentas livres. O modelo só devolve uma intenção estruturada e
o back-end decide a ação. Recebe apenas a mensagem atual e o contexto administrativo mínimo da
etapa, sem prontuário nem histórico. Há orçamento diário de chamadas por conta.

Limites: a requisição usa `store:false`, o que **não** equivale a retenção zero no provedor;
consulte os termos do provedor. A chave nunca é exibida nem enviada ao navegador. Nenhuma chamada
real ao provedor foi homologada nesta entrega; os testes usam respostas controladas.
