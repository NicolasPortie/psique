# Análise de propósito e alinhamento da Psique

Data: 2 de novembro de 2026.

Análise solicitada pelo responsável pelo projeto. Este documento registra uma leitura do planejamento, do código e da apresentação existentes; as recomendações ainda não constituem decisões de produto aprovadas nem correções implementadas.

> Atualização de 19/11/2026: as recomendações de prioridade 1 e 2 sobre sigilo das mensagens, encaminhamento,
> confirmação do alvo da consulta e apresentação do assistente foram tratadas pela entrega de recepção
> administrativa segura (ver [chatbot](../03-modelagem/05-whatsapp-chatbot.md)). A validação com psicólogos
> reais, a revisão dos textos de urgência por profissional e a homologação com telefone real continuam pendentes.

## Conclusão

A Psique foi concebida para ajudar o psicólogo autônomo a organizar o consultório: agenda, pacientes, registros de atendimento e pagamentos, com separação de responsabilidades e proteção das informações.

A dor central proposta é o trabalho administrativo fragmentado que o próprio profissional precisa coordenar junto dos atendimentos. O assistente de WhatsApp é um recurso complementar para tarefas de agenda. O paciente se beneficia da organização e da comunicação, mas o usuário principal e contratante previsto é o psicólogo.

O núcleo implementado é coerente com esse propósito. A comunicação mistura visão comercial futura e demonstração de portfólio, e o WhatsApp contém lacunas que enfraquecem a promessa de sigilo e de continuidade humana. O produto faz sentido como hipótese de solução; sua utilidade e aceitação ainda precisam de validação com profissionais e pacientes.

## O que sustenta essa leitura

- `PLANEJAMENTO.md`, seções 1 a 3: foco no psicólogo autônomo, organização centralizada, uma conta por profissional, paciente como usuário secundário e chatbot complementar.
- `PLANEJAMENTO.md`, seções 5, 8 e 9: automação administrativa, limites clínicos, privacidade e contato humano.
- `../03-modelagem/05-whatsapp-chatbot.md`: ações administrativas e passagem para pessoas.
- `../../README.md`: implementação apresentada como projeto de portfólio, demonstração local com dados fictícios e dependências externas explícitas.
- `../04-ux/README.md`: jornada do dia, agendamento recorrente, conclusão de consultas, ficha, prontuário e financeiro.
- `../../frontend/src/app/core/marca.ts`: “Gestão de consultório para quem cuida de pessoas” e “O consultório em ordem. A escuta em primeiro lugar”.

O planejamento também tem uma ambiguidade: a seção 7 começa o fluxo geral pelo chatbot, embora a seção 2 o defina como complementar. Para quem procura uma história curta do produto, isso pode dar ao bot um protagonismo maior que o pretendido.

## Público e problema

O recorte atual é um psicólogo autônomo por conta, com possibilidade de apoio administrativo. Uma recepcionista é uma pessoa auxiliar dessa conta; sua existência não transforma o produto em gestão de clínica com vários profissionais.

| Situação que a proposta procura resolver | Resposta existente | Benefício esperado, ainda sem medição de campo |
| --- | --- | --- |
| Agenda, informações e controles em ferramentas separadas | Pacientes, consultas, sessões e pagamentos no mesmo sistema | Menos conferência e redigitação |
| Trocas repetidas para combinar e alterar horários | Disponibilidade, recorrência, regras e assistente administrativo | Menos trabalho de coordenação |
| Dificuldade para acompanhar o que aconteceu e o que falta resolver | Estados de consulta, painel do dia e histórico | Mais clareza sobre pendências |
| Controle de recebimentos separado dos atendimentos | Cobranças, pagamentos manuais, recibos e mensalidades | Acompanhamento financeiro ligado à rotina |
| Necessidade de delegar a agenda preservando o prontuário | Permissões administrativas e acesso clínico exclusivo | Delegação com limites de acesso |
| Registros clínicos dispersos | Prontuário, sessões e evoluções | Continuidade da documentação profissional |

Essa tabela reconstrói a hipótese do produto. A análise não encontrou nos documentos consultados entrevistas, observação de rotina, pilotos ou métricas que comprovem frequência, gravidade ou disposição a pagar. Não é possível afirmar que essa foi uma dor pessoal vivida pelo autor nem que clientes reais pediram a solução.

Para a apresentação pública, é honesto dizer “desenvolvi para organizar…” ou “parti do problema de…”. Afirmações como “reduziu faltas”, “economiza horas” ou “validado por psicólogos” exigem evidências adicionais.

## Bot e recepcionista

Os dois papéis são compatíveis:

- Psicólogo sem apoio: usa o gestor e, se desejar, automatiza tarefas administrativas; continua responsável pelas exceções.
- Psicólogo com recepcionista: a pessoa cuida das conversas, situações ambíguas e operação da agenda; o bot pode absorver tarefas repetidas.
- Paciente que prefere uma pessoa: deve conseguir solicitar contato humano sem concluir um roteiro automático.

O código já reconhece pedidos de pessoa e permite assumir e devolver conversas. Isso sustenta a ideia de apoio à recepção. Não sustenta prometer substituição integral de uma recepcionista ou disponibilidade humana permanente.

O motor inspecionado é baseado em regras, palavras e extração de datas. Não há evidência nesse fluxo de um modelo generativo interpretando livremente as conversas. Apresentá-lo como “IA que entende o paciente” exageraria a implementação e criaria uma expectativa clínica inadequada.

## Adequação à Psicologia

Como avaliação de produto, automatizar disponibilidade, lembrete e confirmação pode ser compatível com uma experiência respeitosa. Isso depende de transparência sobre a automação, escolha do canal, limites explícitos e acesso efetivo a pessoas. Não representa uma certificação de adequação ética ou regulatória da aplicação.

O [posicionamento do CFP sobre IA](https://site.cfp.org.br/cfp-divulga-posicionamento-sobre-inteligencia-artificial-no-contexto-da-pratica-psicologica/) preserva a centralidade humana no cuidado e alerta para confidencialidade e substituição de vínculos. O [alerta do CFP sobre chatbots](https://site.cfp.org.br/chatbot-apoio-psicologico-ou-cilada/) trata dos riscos de confundir conversa automatizada com cuidado psicológico. Essas orientações apoiam manter os limites já escritos no planejamento; não homologam este software ou seu provedor de WhatsApp.

Uma experiência humana aqui significa respeitar a pessoa, explicar o que vai acontecer, evitar exposição e cumprir o encaminhamento prometido. Não depende de o bot simular empatia ou parecer terapeuta.

“Paciente” é coerente com o glossário e com o produto atual. O psicólogo é o cliente da plataforma. Essa convenção local não deve ser apresentada como prova de que “cliente” seja um termo universalmente incorreto em Psicologia.

## Alinhamento da implementação

Há evidências concretas do núcleo de gestão:

- `ConsultasService.cs`: criação, recorrência, estados, remarcação e proteção transacional contra conflitos.
- `SessoesService.cs`: registro clínico ligado à consulta e geração de cobrança conforme configuração.
- `CobrancaAutomatica.cs` e `PagamentosService.cs`: cobranças e controle de recebimentos.
- `SessoesController.cs`: autorização `AcessoClinico`.
- `PermissoesEfetivas.cs`: separação de permissões administrativas.
- `BridgeWhatsAppService.cs` e `BridgeWhatsAppEncaminhamento.cs`: reconhecimento de pedidos humanos, avisos e estado de conversa.

A presença de muitos módulos não comprova desvio de propósito. Entretanto, a apresentação precisa organizar esses módulos em torno de uma rotina compreensível, e cada evolução deve demonstrar que remove uma dificuldade dessa rotina.

## Correções recomendadas

As evidências abaixo foram obtidas por inspeção do código. Não foram reproduzidas em uma conversa com telefone real nesta análise.

### Prioridade 1 — Sigilo também dentro do WhatsApp

**Evidência:** `BridgeWhatsAppService.cs:197` detecta conteúdo sensível, mas a mensagem original é persistida cifrada em `:214`. `ConversasWhatsAppService.cs:363` decifra o conteúdo no detalhe, e `:331` gera prévias de mensagens. `WhatsAppConversasController.cs` exige a permissão administrativa Conversas. `PermissoesEfetivas.cs:15` inclui Conversas no perfil Recepcionista.

**Consequência:** impedir acesso ao prontuário não impede uma pessoa da recepção de ler um relato íntimo enviado pelo paciente na conversa administrativa. Cifrar o banco não resolve essa exposição dentro da aplicação. Uma mensagem sensível pode aparecer no detalhe; prévias também podem revelar seu conteúdo quando ela for a mensagem mais recente.

**Recomendação:** definir um tratamento de mensagens potencialmente clínicas com acesso restrito ao psicólogo, conteúdo administrativo mínimo para a recepção e política específica de retenção. Encaminhar pedido administrativo para recepção e conteúdo possivelmente clínico para o profissional responsável. A proteção não pode depender apenas de uma lista de palavras.

### Prioridade 1 — Encaminhamento e avisos precisam corresponder ao que ocorreu

**Evidência:** `BridgeWhatsAppEncaminhamento.cs:30` promete que a equipe “vai falar com você”. No ramo sensível de `BridgeWhatsAppService.cs:224`, a resposta é enfileirada e são criadas notificações internas; não há confirmação de que alguém viu ou assumiu. `BridgeWhatsAppBotAcoes.cs:211` e `:244` retornam frases sobre ajuda da equipe quando o agendamento está desativado ou falta tipo de atendimento, sem executar o método de encaminhamento nesses ramos.

**Recomendação:** executar passagem real nas situações que a exigem, mostrar a pendência ao responsável e definir quem a acompanha. Informar horário/canal humano e ausência de garantia de resposta imediata. Distinguir mensagem registrada para envio, entrega e conversa efetivamente assumida.

### Prioridade 1 — Tratamento de conteúdo sensível e urgência

**Evidência:** `DetectorConteudoSensiveisService.cs` utiliza uma lista curta de expressões. “Diagnóstico” e “quero morrer” acionam a mesma resposta com CVV e SAMU. O ramo sensível roda mesmo se a conversa já estiver com uma pessoa; por isso novas mensagens sensíveis podem gerar novas respostas automáticas. Nesse ramo, também não é chamado o método que encerra as sessões do bot no encaminhamento comum.

**Consequência:** a salvaguarda não identifica toda demanda clínica, pode soar alarmista em um pedido administrativo sobre diagnóstico e pode interferir no atendimento já assumido.

**Recomendação:** revisar o fluxo com psicólogo, distinguir dúvida administrativa, demanda clínica e indicação explícita de urgência sem alegar triagem clínica automática; respeitar o atendimento já assumido e não prometer monitoramento contínuo. A ausência de palavra detectada nunca deve significar que a mensagem é segura.

Também revisar “em perigo agora, ligue 188 ou 192”: o [Ministério da Saúde](https://www.gov.br/saude/pt-br/assuntos/saude-de-a-a-z/s/suicidio-prevencao/suicidio-prevencao) diferencia apoio emocional pelo CVV 188 e serviços de urgência, como SAMU 192. A mensagem deve preservar essa distinção, com revisão profissional.

### Prioridade 1 — Confirmar o alvo antes de alterar uma consulta

**Evidência:** `BridgeWhatsAppBotAcoes.cs:349` escolhe para remarcação a consulta cuja data é mais próxima da informada. `:426` faz escolha semelhante para cancelamento e, se houver apenas uma consulta, a seleciona sem comparar a data pedida. Os fluxos modificam os registros sem uma etapa explícita de confirmação da escolha. A identificação inicial em `BridgeWhatsAppService.cs:304` usa o primeiro contato correspondente ao telefone.

**Consequência:** um erro de data pode alterar outra consulta. Telefones compartilhados por familiares ou responsáveis exigem cuidado adicional; a inspeção não demonstra exploração real, mas o uso do primeiro contato merece revisão de identidade.

**Recomendação:** exigir correspondência inequívoca, confirmar consulta e consequência e tratar telefones com mais de um paciente antes de divulgar ou alterar agendamentos. Pedidos ambíguos devem seguir para uma pessoa.

### Prioridade 2 — Conversa simples que funciona até o fim

**Evidência:** o bot exige comandos como “AGENDAR + data e hora”. Oferece “LISTA DE ESPERA” em `BridgeWhatsAppBotAcoes.cs:144` e `:238`, mas `DetectarIntencaoAdministrativa` não reconhece essa expressão. A inclusão está dentro do ramo de agendamento, em `:215`. Portanto, a resposta isolada oferecida ao paciente não chega diretamente à inclusão. O ramo também não consulta `PermiteListaEspera`.

**Recomendação:** reconhecer as opções realmente oferecidas, conferir as configurações e reduzir a dependência de formatos rígidos. Testar cumprimentos, respostas por número, datas incompletas, novo contato e preferência por pessoa. O agendamento atual escolhe o primeiro tipo de atendimento por nome; revisar se isso respeita modalidade e duração desejadas. As regras hoje são acrescentadas à resposta após a criação; o planejamento pede comunicação prévia.

### Prioridade 2 — Tornar o uso da automação uma escolha clara

**Evidência:** a mensagem de ajuda descreve capacidades, mas não se identifica explicitamente como atendimento automático. Há integração ativa/inativa e configuração de agendamento, porém a resposta de primeira interação pode ser mais clara sobre interlocutor e limites.

**Recomendação:** apresentação curta, identificação do consultório, tarefas disponíveis e caminho humano desde o início. Exemplo de direção editorial: “Este é o assistente automático do consultório. Posso ajudar com horários e confirmações. Para falar com uma pessoa, escreva ATENDENTE.” Ajustar o texto à operação real de cada consultório.

### Prioridade 2 — Corrigir a base da comunicação

O planejamento descreve um SaaS comercial futuro, enquanto o README descreve corretamente o estágio atual de portfólio. Explicitar em qualquer apresentação: público e propósito, recursos implementados, dependências externas, estágio de validação e itens futuros.

Reorganizar o fluxo geral do planejamento para também mostrar a operação pelo psicólogo/recepção, sem exigir entrada pelo bot. Esclarecer que o recurso de acesso do paciente e a cobrança da assinatura SaaS são futuros.

O nome atual é Psique, conforme `../adr/0004-renomear-para-psique.md` e `marca.ts`, mas o AGENTS.md fornecido ainda diz Vínculo. O material local não rastreado `../../video-divulgacao/roteiro.json` também usa Vínculo e diz que os lembretes “saem sozinhos” sem explicitar integração/configuração. Esses materiais merecem revisão antes de serem reutilizados. Nenhum conteúdo desse diretório foi alterado nesta análise.

## Validação necessária para sustentar a dor

Como próximo passo de descoberta, conversar com alguns psicólogos autônomos, incluindo quem trabalha sozinho e quem tem apoio administrativo. Pedir exemplos recentes e observar a rotina, em vez de perguntar apenas se usariam um aplicativo.

Perguntas úteis:

- Como aconteceu a última marcação ou remarcação? Quantas trocas exigiu?
- Onde o profissional registra agenda, sessões e recebimentos? O que precisa copiar ou conferir?
- Qual tarefa administrativa mais atrapalha a semana e com que frequência?
- O paciente prefere automação para quais tarefas? Quando quer uma pessoa?
- Quem acompanha as mensagens enquanto o psicólogo atende ou está fora do expediente?
- O que impediria a troca da ferramenta atual? Existe disposição para pagar?

Em seguida, observar tarefas com dados fictícios: organizar o dia, agendar, concluir consulta, registrar sessão, receber e tratar uma conversa fora do roteiro. Medir conclusão, erros, retrabalho e compreensão dos limites. Redução de faltas e ganho de tempo só devem ser anunciados depois de comparações reais adequadas.

## Base curta para futuras descrições

“A Psique é um projeto de gestão de consultório para psicólogos autônomos. Reúne agenda, pacientes, registros de sessões e controle de pagamentos para organizar o trabalho que acompanha os atendimentos. Permite apoio administrativo com acesso separado do prontuário e inclui um assistente de WhatsApp para tarefas de agenda, com encaminhamento para pessoas. O projeto tem demonstração local com dados fictícios; a integração de WhatsApp depende de configuração externa e ainda precisa de homologação com telefone real.”

Essa formulação descreve propósito e implementação. Não deve ser convertida em alegação de sigilo integral das conversas, eficácia clínica, validação de mercado ou disponibilidade permanente. A frase “O consultório em ordem. A escuta em primeiro lugar”, já existente na marca, resume bem a intenção e precisa orientar as correções.

## Escopo da verificação realizada

Leitura cruzada do planejamento, glossário, fases, regras de WhatsApp, segurança, mapa de UX, marca, README, relatórios operacionais, roteiro local e serviços/controllers relacionados a consultas, sessões, pagamentos, permissões e conversas.

Execução: `dotnet test backend/Psique.Api.Tests/Psique.Api.Tests.csproj --no-restore --filter FullyQualifiedName~WhatsAppBridgeServiceTests --nologo`.

Resultado: projetos da API e dos testes compilados; 22 testes aprovados, zero falhas e zero ignorados. Esses testes cobrem comportamentos existentes, mas não comprovam adequação ética, aceitação, redução de trabalho, correção das lacunas listadas ou entrega a telefone real.

Não foram alterados fluxos da aplicação nem executadas novas jornadas visuais, suíte completa ou integração externa. Esta entrega acrescenta somente este relatório; as correções propostas permanecem pendentes.
