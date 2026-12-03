# Implantação da Psique em Windows e em VPS

## Comece aqui

Continue a implementação na branch `codex/desktop-wip`. O commit `6e223dd` preserva o trabalho da sessão do Claude de 2 de dezembro de 2026. A sessão parou enquanto escrevia a autenticação do modo Local. A tag `v0.2.0` aponta para `01b925e` na `main`, a base hospedada anterior ao trabalho desktop.

Leia o [ADR 0006](../../docs/adr/0006-app-desktop-e-modos-de-implantacao.md), o [glossário](../../GLOSSARY.md), o [planejamento](../../docs/01-produto/PLANEJAMENTO.md), as [convenções](../../docs/01-produto/CONVENCOES_NOMENCLATURA.md), as arquiteturas de [backend](../../docs/02-arquitetura/BACKEND_STACK_E_ARQUITETURA.md) e [frontend](../../docs/02-arquitetura/FRONTEND_STACK_E_ARQUITETURA.md), as [regras de segurança](../../docs/03-modelagem/04-seguranca-privacidade.md), o [design](../../DESIGN.md) e o [guia de implantação](../../docs/05-operacao/IMPLANTACAO.md).

## Resultado esperado

- **Local**. A psicóloga instala e abre a Psique no Windows. O Electron inicia a API e carrega a mesma SPA por loopback. Os dados ficam no SQL Server LocalDB e o primeiro acesso e a recuperação funcionam sem SMTP. A instalação e a rotina de uso dispensam Docker, domínio e terminal.
- **Hospedado**. A mesma aplicação roda em VPS Linux com Docker Compose, HTTPS via Caddy, SQL Server, Redis, SMTP, migrações e backup. Um comando orienta a primeira instalação e sinaliza falhas. O modo Hospedado continua sendo o padrão.
- **Acesso de outros computadores**. O pedido da sessão permanece registrado. O ADR 0006 deixa o cliente pareado por código com confiança no certificado do servidor local para uma etapa posterior. Este plano encerra a primeira versão com acesso por loopback. O ticket de acompanhamento registra o que precisa ser definido antes de habilitar a rede.

## Ponto de partida

A branch já contém o ADR, a configuração dos modos, a trava de loopback, mudanças no startup da API, serve-static e CSP preliminares, condições para a cota de IA e partes dos métodos de primeiro acesso e recuperação. O build parou com CS0246 para `PrimeiroAcessoRequest`, `ResultadoPrimeiroAcesso` e `RecuperarAcessoLocalRequest`. O serviço também referencia `Usuario.CodigoRecuperacaoHash`, que precisa ser modelado e migrado. Faltam contratos, endpoints completos, interface, casca Electron, instalador Windows, script de VPS e validação. Trate o código parcial como ponto de partida para conferência, inclusive o contrato de respostas HTTP do ADR.

Preserve autorização, auditoria, cifra de colunas e isolamento por `ContaPsicologoId`. Segredos ficam fora do Git e da linha de comando pública. A API é a autoridade sobre o modo, a validação e o resultado de cada operação. O front usa a stack e os primitivos existentes, com texto em português do Brasil, marca de estado acompanhada de texto e navegação acessível. Use Redis quando configurado. A memória fica restrita a Development ou ao modo Local de instância única quando faltar Redis.

## Ordem de execução

1. [01 — Completar a API e o modelo](issues/01-api.md)
2. [02 — Completar os fluxos na SPA](issues/02-spa.md)
3. [03 — Construir a casca e o instalador Windows](issues/03-electron.md)
4. [04 — Simplificar a instalação hospedada](issues/04-vps.md)
5. [05 — Validar a primeira versão e documentar](issues/05-validacao.md)
6. [06 — Registrar a próxima etapa de acesso pela rede](issues/06-rede-local.md)

Execute e valide um ticket por vez. Registre em `## Comments` o que foi feito, o commit, os comandos e as limitações verificadas. A primeira versão se encerra no ticket 05. O ticket 06 acompanha a decisão posterior.

## Critério de conclusão

Código e migrações passam no CI, os fluxos web passam em desktop e mobile e a instalação Windows é exercitada em máquina limpa com LocalDB. A configuração de produção é verificada em ambiente descartável com HTTPS, SMTP e backup. Se o ambiente de execução for Linux, use um runner Windows para os testes que exigem Electron, DPAPI ou LocalDB e registre qualquer verificação que depender de infraestrutura externa. O plano pode ser executado no Codex na nuvem. A publicação em servidor real é uma ação posterior.
