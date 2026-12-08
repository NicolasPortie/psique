# 0007. Heurísticas de Nielsen como padrão de revisão de interface

- Estado: aceita
- Data: 3 de dezembro de 2026
- Complementa: [ADR 0002](0002-identidade-visual.md) e [ADR 0003](0003-cantos-macios-e-paineis.md)

## Contexto

O `DESIGN.md` e o `docs/04-ux/README.md` definem como a interface se parece e quais padrões de tela existem, e o `PRODUCT.md` pede que padrões familiares e decisões previsíveis reduzam a carga mental. Faltava um critério comum para julgar se uma tela é fácil de usar, além de "segue os primitivos" e "passa no axe". O responsável pelo projeto pediu que a Psique adote as heurísticas de usabilidade de Nielsen, com atenção à carga cognitiva.

## Decisão

1. As dez heurísticas de Nielsen passam a ser o padrão de revisão de toda tela nova ou alterada.
2. [`docs/04-ux/heuristicas-nielsen.md`](../04-ux/heuristicas-nielsen.md) traduz cada heurística em regra da Psique, aponta os padrões que já a cumprem e diz o que conferir. É a fonte de verdade da revisão.
3. A conferência entra na verificação obrigatória do `AGENTS.md` e na verificação visual de `docs/04-ux/README.md`.
4. As heurísticas não sobrepõem a identidade: ajuda e documentação continuam sem tours nem ilustrações, e as escolhas conscientes do `DESIGN.md` (busca sem atalho de teclado, grade semanal sem movimento) não são lacunas.

## Consequências

- Toda mudança de interface informa, como desvio restante, a heurística que ficou pendente e por quê.
- Heurística 3: "Marcar como realizada" ganhou "Desfazer" (API com prazo de 10 minutos, cancela só a cobrança automática pendente). Seguem sem "Desfazer": arquivar paciente e receber pagamento.
- Uma auditoria das telas existentes contra a lista é trabalho separado, a fazer por tela.
