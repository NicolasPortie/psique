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
