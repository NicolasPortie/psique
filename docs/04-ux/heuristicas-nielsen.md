# Heurísticas de Nielsen na Psique

As dez heurísticas de usabilidade de Jakob Nielsen são o padrão de revisão de interface da Psique. Toda tela nova ou alterada é conferida contra esta lista antes de ser concluída, junto com a verificação visual de [`README.md`](README.md). A decisão está em [`docs/adr/0007-heuristicas-de-nielsen.md`](../adr/0007-heuristicas-de-nielsen.md).

O motivo é o primeiro princípio de [`PRODUCT.md`](../../PRODUCT.md): a ferramenta desaparece na rotina. O psicólogo e a recepção usam a Psique o dia inteiro, entre uma sessão e outra, muitas vezes com pressa. Cada coisa que precisam lembrar, decifrar ou desfazer à mão é **carga cognitiva** tirada do trabalho com o paciente. As heurísticas 4, 6 e 8 tratam disso diretamente; as outras reduzem a carga de forma indireta, evitando dúvida e retrabalho.

Cada item abaixo traz a regra no vocabulário da Psique, o que já a cumpre (para copiar, não reinventar) e o que conferir na revisão.

## 1. Visibilidade do estado do sistema

**Regra:** a pessoa sempre sabe o que está acontecendo, com retorno em tempo adequado, e nunca vê um estado que a API não confirmou.

**Já cumprem:**

- os quatro estados de toda tela de dados: esqueleto na forma do conteúdo, vazio com o próximo passo, erro com "Tentar novamente" e toast de sucesso;
- botão em carregamento com spinner, largura preservada e `aria-busy`;
- "Aguardando envio" nas conversas, sem alegar entrega; código de e-mail que só fica verde depois da resposta da API;
- local atual na navegação (fio de acento no trilho, pílula na barra inferior), selo de contagem no sino.

**Conferir:** toda ação que demora mostra carregamento; todo resultado aparece em toast ou na própria tela; nada é anunciado como feito antes da resposta do servidor.

## 2. Correspondência entre o sistema e o mundo real

**Regra:** a tela fala a língua do consultório, não a do banco de dados.

**Já cumprem:**

- termos de domínio em português do Brasil ("Sessões para fechar", "Faltou", "Marcar como realizada", "Emitir recibo", "Lista de espera");
- rótulos de estado vindos de `*.rotulos.ts`, nunca o valor do enum;
- agenda em Dia, Semana e Mês, como numa agenda de papel; horas e valores com numerais tabulares.

**Conferir:** nenhum identificador técnico, código de erro cru ou sigla interna chega à tela; mensagens da API são frases completas com acentuação correta.

## 3. Controle e liberdade do usuário

**Regra:** sempre há saída clara de onde se entrou por engano, sem perder o que foi preenchido.

**Já cumprem:**

- `Esc`, retorno de foco e botão de fechar em diálogos, gavetas e menus (Base UI);
- filtros, abas e visões na URL: voltar no navegador desfaz a troca;
- no cadastro, voltar preserva os campos; "Preencher depois" adia o perfil sem bloquear o uso;
- "Cancelar esta e as próximas" separado de cancelar uma só consulta.

**Conferir:** toda gaveta e todo diálogo fecham sem salvar; toda etapa permite voltar.

**Desfazer:** "Marcar como realizada" (no "Hoje" e na consulta) mostra um aviso com a ação "Desfazer" por 10 segundos. Quem desfaz é a API (`POST /consultas/{id}/desfazer-realizada`), por até 10 minutos, e só se a cobrança criada automaticamente ainda estiver pendente; ela é cancelada, nunca apagada, e cobrança manual não é tocada. Fora do prazo ou com a cobrança já movimentada, a API recusa com o motivo. A falta não tem "Desfazer": ela pede confirmação antes (prevenção, heurística 5).

**Lacuna conhecida:** arquivar paciente e receber pagamento ainda não têm "Desfazer". Seguir o mesmo desenho: ação inversa na API, prazo curto, aviso com o botão.

## 4. Consistência e padrões

**Regra:** a mesma coisa tem sempre o mesmo nome, a mesma forma e o mesmo lugar, e segue o que a pessoa já conhece de outros sistemas.

**Já cumprem:**

- primitivos de `frontend/src/app/components/ui/` e papéis de `tokens.css` em todas as telas;
- padrões de tela fixos: gaveta para registro pequeno, página com seções para formulário longo, confirmação para ação destrutiva;
- uma forma de estado significa uma coisa só, e cada destino da navegação tem um ícone próprio, que não se repete;
- uma única ação primária por visão, sempre no cabeçalho.

**Carga cognitiva:** consistência é o que permite usar a tela sem pensar nela. Uma variação nova obriga a reaprender.

**Conferir:** a tela usa um padrão existente antes de criar um novo; o rótulo de uma ação é igual em todas as telas onde ela aparece.

## 5. Prevenção de erros

**Regra:** melhor impedir o erro do que explicá-lo depois.

**Já cumprem:**

- `useConfirmarSaida` (`components/feedback/confirmar-saida.tsx`): sair de um formulário com alterações pergunta antes;
- confirmação de ação destrutiva que descreve a consequência, com o botão perigoso nomeando a ação ("Sair sem salvar", não "OK");
- validação com Zod antes do envio, horários livres em pílulas (não se escolhe horário ocupado), datas ocupadas de uma série ficam de fora;
- aviso de menor sem responsável na ficha; documento não finaliza sem nome e CRP.

**Conferir:** campos com formato fixo usam o `type`, a máscara e o `autocomplete` certos; escolhas limitadas são seleção, não texto livre; nenhuma ação irreversível fica a um clique sem confirmação.

## 6. Reconhecimento em vez de memorização

**Regra:** a informação necessária para decidir está na tela; a pessoa não precisa lembrar de uma tela para usar a outra.

**Já cumprem:**

- rótulo sempre visível nos campos (nunca só o placeholder), dica e erro ao lado do campo;
- estado como marca desenhada + texto, não só cor;
- "Hoje" reúne a próxima sessão, a agenda do dia e as sessões para fechar; a ficha do paciente resume próxima consulta, faltas e valor em aberto;
- busca global por paciente, áreas do menu e ações comuns; selo "Série · mais N consultas" na consulta;
- cancelamento de horário futuro avisa quem está na lista de espera e já leva data e hora.

**Carga cognitiva:** cada dado que a pessoa precisa guardar de cabeça entre duas telas é um ponto de erro. Traga o dado para onde a decisão acontece.

**Conferir:** nenhuma decisão depende de abrir outra tela para consultar algo; ícones sem texto têm `Dica` e nome acessível.

## 7. Flexibilidade e eficiência de uso

**Regra:** o caminho simples serve a quem chega; quem usa todo dia encontra atalhos sem que o iniciante tropece neles.

**Já cumprem:**

- Realizada/Faltou em um toque no "Hoje"; arrastar consulta na agenda para remarcar;
- "Repetir" na nova consulta, "Gerar mensalidades", "Declaração de comparecimento" em um clique;
- roteiros de registro de sessão que só preenchem campos vazios; filtros salvos na URL (dá para favoritar).

**Escolha consciente:** a busca global não tem atalho de teclado e a grade semanal não tem movimento (ver `DESIGN.md`). São decisões, não lacunas.

**Conferir:** tarefas repetidas várias vezes ao dia têm um caminho curto; o atalho nunca é o único caminho.

## 8. Estética e design minimalista

**Regra:** cada elemento na tela disputa atenção com o que importa; o que não ajuda a decidir sai.

**Já cumprem:**

- regra da voz única (acento em no máximo 10% da tela) e da hierarquia silenciosa (peso e espaço, sem caixa alta decorativa);
- sem ilustrações, métricas heroicas, grade de cartões iguais ou faixas coloridas (ver "Don'ts" em `DESIGN.md`);
- colunas secundárias somem por breakpoint; `Painel destaque` reservado a uma coisa por tela.

**Carga cognitiva:** menos elementos competindo é menos coisa para filtrar a cada olhada. Densidade com respiração: mostrar o necessário para decidir, agrupado em painéis, sem fragmentar em cartões.

**Conferir:** cada bloco responde a uma pergunta da rotina; textos de apoio têm uma frase; não há duas ações primárias nem dois destaques.

## 9. Ajudar a reconhecer, diagnosticar e recuperar-se de erros

**Regra:** a mensagem de erro diz o que aconteceu, em linguagem simples, e o que fazer agora.

**Já cumprem:**

- `EstadoErro` e `pagina-erro` com "Tentar novamente";
- erro do campo junto do campo, por `aria-describedby`; aviso em linha para erro que bloqueia, toast para o transitório;
- erros da API preservam o que foi preenchido; código de e-mail recusado esvazia as casas e devolve o foco;
- sem SMTP, o cadastro mostra o erro e fica na etapa de acesso, sem fingir envio.

**Conferir:** nenhuma mensagem é só "Erro" ou "Algo deu errado"; toda mensagem tem causa e próximo passo; o foco vai para o primeiro campo com erro.

## 10. Ajuda e documentação

**Regra:** a interface se explica sozinha; quando não dá, a ajuda está no ponto de uso, curta e voltada à tarefa.

**Já cumprem:**

- dica de campo (`Campo`) e `Dica` em controles só com ícone;
- estados vazios que explicam o próximo passo; "Primeiros passos" dispensável na conta nova;
- termos e privacidade acessíveis sem login.

**Limite:** nada de tours guiados, balões em sequência ou ilustrações explicativas, que quebram o tom calmo. A ajuda é texto curto no lugar onde a dúvida aparece.

**Conferir:** regras que não são óbvias (cobrança por mensalidade, consentimento LGPD, quem vê o quê) têm uma frase de apoio na própria tela.

## Como revisar

Para cada tela nova ou alterada, percorrer as dez heurísticas e registrar no ticket ou no PR qualquer item que não se aplique ou fique pendente, com o motivo. Uma violação encontrada é corrigida na mesma mudança quando é pequena; se não for, vira ticket em `docs/` (ver `docs/agents/issue-tracker.md`) e é informada como desvio restante.
