# 02: Completar os fluxos na SPA

Status: ready-for-agent
Spec: .scratch/implantacao-desktop/spec.md
Dependencies: .scratch/implantacao-desktop/issues/01-api.md
Blocked by: .scratch/implantacao-desktop/issues/01-api.md

## Entrega

Levar os fluxos do modo Local à SPA existente.

## Critérios de aceite

- [ ] Roteamento carrega o modo informado pela API. No primeiro uso local, mostra a configuração do consultório. Em instalação configurada, abre o login. Erros de inicialização e indisponibilidade oferecem recuperação clara.
- [ ] Primeiro acesso usa o token disponível pelo preload, mostra o código de recuperação uma vez e orienta a guardá-lo. Recuperação local aceita e-mail, código e nova senha, exibe o código substituto e permite voltar ao login.
- [ ] Login, cadastro por e-mail, recuperação por e-mail e links diretos continuam funcionando no Hospedado. Rotas de autenticação incompatíveis com o modo encaminham para a opção disponível.

## Decisões e restrições

Usar React Router Data Mode, React Hook Form, Zod, cliente tipado e componentes de autenticação existentes. Reusar a mesma SPA e a sessão real da API. Evitar persistir ou enviar por telemetria token e código de recuperação.

## Validação

Build, lint, teste de tipos e testes de componente. Cobrir teclado, feedback de erro, tema e navegação em 390 e 320 px, além dos cenários web e Local do ticket 05.

## Comments

- Implementação em `e775533`. O loader consulta o modo na API e encaminha as rotas de acesso. O primeiro acesso usa o token pelo preload ao enviar. O formulário de recuperação exibe o código substituto e volta ao login. Os códigos ficam apenas na memória da tela.
- `npm run lint`, `npm run typecheck`, `npm test` (194 testes) e `npm run build` passaram. Os testes de componente cobriram teclado, validação, envio e tentativa de recuperação após erro.
- Chromium com respostas de API simuladas confirmou quatro rotas de acesso em 390 px no tema claro e em 320 px no tema escuro. As oito combinações passaram em axe A/AA com movimento reduzido, sem rolagem horizontal ou exceções JavaScript.
- O cadastro por e-mail contra a API real e o fluxo integrado ao Electron seguem na validação do ticket 05.
