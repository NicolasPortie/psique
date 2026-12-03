# 05: Validar a primeira versão e documentar

Status: ready-for-agent
Spec: .scratch/implantacao-desktop/spec.md
Dependencies: .scratch/implantacao-desktop/issues/01-api.md, .scratch/implantacao-desktop/issues/02-spa.md, .scratch/implantacao-desktop/issues/03-electron.md, .scratch/implantacao-desktop/issues/04-vps.md
Blocked by: .scratch/implantacao-desktop/issues/01-api.md, .scratch/implantacao-desktop/issues/02-spa.md, .scratch/implantacao-desktop/issues/03-electron.md, .scratch/implantacao-desktop/issues/04-vps.md

## Entrega

Verificar os dois modos e registrar instruções que possam ser repetidas.

## Critérios de aceite

- [ ] CI de backend e frontend passa. E2E no navegador cobre desktop e mobile, fluxo de e-mail no Hospedado, axe, ausência de rolagem horizontal em 390/320 px e console sem erros inesperados.
- [ ] O Windows valida ponta a ponta instalação, primeira conta, login, recuperação, reuso negado do código, invalidação de sessões e dados disponíveis após reinício. Verificar persistência do chaveiro e migrações.
- [ ] Uma VPS descartável valida HTTPS, SMTP, Redis, saúde, backup e restauração em ambiente separado. O guia registra as evidências reais e as pendências, sem declarar homologações que não ocorreram.

## Decisões e restrições

Usar dados fictícios. Conferir documentação, comandos de empacotamento e limites da primeira versão. Não promover o commit de trabalho nem implantar em servidor real como parte desta verificação.

## Validação

`dotnet build backend/Psique.slnx --nologo`, `dotnet test backend/Psique.Api.Tests/Psique.Api.Tests.csproj --no-build --nologo`, lint, typecheck, testes, build e `npm run test:e2e` no frontend. Rodar `npm run contraste` se tokens mudarem e conferir temas claro e escuro.

## Comments

- Entrega em `8732aca`. Os guias documentam o empacotamento Windows, o roteiro do runner, o uso de LocalDB e a verificação da VPS. A suíte ganhou cenários de modo Local, restrições de loopback e migração de um usuário preexistente.
- `dotnet build backend/Psique.slnx --nologo` passou com zero avisos. `dotnet test backend/Psique.Api.Tests/Psique.Api.Tests.csproj --no-build --nologo` passou com 271 aprovados e 30 pulados. Redis real e Mailpit com STARTTLS estavam ativos. O script idempotente EF foi gerado e o modelo não tem alterações pendentes.
- `npm run lint`, `npm run typecheck`, `npm test` (194 aprovados), `npm run build`, `npm run contraste` e `npm audit --audit-level=high` passaram. A auditoria do frontend retornou zero vulnerabilidades.
- `PSIQUE_CHROMIUM_EXECUTABLE=/usr/bin/chromium npm run test:e2e -- --grep 'Rotas de acesso no modo Local|telas públicas não têm violações|o código responde a cada dígito'` aprovou 10 cenários em desktop e mobile, incluindo axe, 390/320 px e console das rotas locais. Esses cenários simulam o modo Local e a tela de confirmação por e-mail. Pela API real em Development, a consulta retornou Hospedado, as rotas exclusivas do Local deram 404 e a solicitação do código de cadastro foi aceita.
- O Linux desta tarefa não executa LocalDB/DPAPI. A matriz em Windows e a suíte autenticada completa ficaram pendentes. A saúde do fluxo web real retornou 503 sem SQL Server. O 403 no domínio de camadas da MCR também impediu os testes de concorrência e migração relacional e a subida do Compose para produção.
- A validação HTTPS, SMTP integrado ao cadastro, backup e restauração em VPS descartável segue pendente. Os testes separados de Redis e SMTP não equivalem à validação da pilha de produção. O trabalho ficou em commits locais de `codex/desktop-wip`.
- Ensaio adicional em Development com Redis e Mailpit reais: a API enviou o código do cadastro por STARTTLS, consumiu o código recebido e rejeitou a segunda tentativa com 400. Num proxy Caddy local, um cliente que confiava na CA do ensaio confirmou TLS, HSTS, HTML e a rota de implantação. A saúde via proxy manteve 503 enquanto o SQL Server estava ausente.
- O rascunho Cloud contém `install_script`, `start_skill` e a inclusão de `centralus.data.mcr.microsoft.com`. A reinstalação das dependências no checkout passou. A política ativa ainda não inclui o domínio e o ambiente não foi publicado.
