# 03: Construir a casca e o instalador Windows

Status: ready-for-agent
Spec: .scratch/implantacao-desktop/spec.md
Dependencies: .scratch/implantacao-desktop/issues/01-api.md, .scratch/implantacao-desktop/issues/02-spa.md
Blocked by: .scratch/implantacao-desktop/issues/01-api.md, .scratch/implantacao-desktop/issues/02-spa.md

## Entrega

Entregar executável instalável que gerencia a API da Psique no Windows.

## Critérios de aceite

- [ ] Uma instância do Electron inicia apenas um processo da API em endereço de loopback, espera saúde com prazo e carrega a SPA pela mesma origem. Encerrar o app encerra o processo filho. Falhas e LocalDB ausente geram instruções acionáveis.
- [ ] O processo principal gera e preserva os segredos duráveis usando safeStorage/DPAPI, gera um token de instalação novo a cada abertura e configura a pasta de dados do usuário. O preload expõe apenas o necessário à SPA da origem esperada, com isolamento de contexto e Node desabilitado no renderer.
- [ ] O instalador empacota a casca, a publicação Windows da API e a SPA. Reinstalação ou atualização preserva banco, segredos e chaveiro. Abrir novamente usa o mesmo consultório.

## Decisões e restrições

Usar `desktop/` com TypeScript. Manter autorização e regras de negócio na API. Restringir navegação, abertura de janelas e IPC à finalidade aprovada. A instalação automática do LocalDB, atualização automática e backup automático local ficam para etapas futuras conforme ADR.

## Validação

Gerar instalador em runner Windows. Exercitar abertura, encerramento, segunda instância, primeira configuração, reinício e reinstalação em ambiente Windows com LocalDB. Verificar acesso bloqueado de outro computador e comportamento quando falta LocalDB.

## Comments

- Implementação em `fea95d1`. A casca usa trava de instância, inicia e supervisiona um processo da API em loopback, expõe apenas o token pelo preload da tela de primeiro acesso e mantém os segredos em DPAPI.
- `npm --prefix desktop run build`, `npm --prefix desktop run publish:api` e a checagem do script do runner passaram. O Electron Builder montou `win-unpacked` com executável da API, SPA e ASAR. Um processo de teste Linux confirmou a espera por saúde, encerramento do filho e mensagem quando o executável falta.
- A primeira tentativa de compilar o NSIS no Linux parou por falta de Wine. O workflow `desktop-windows` empacota e exercita instalação, segunda instância, loopback, recuperação, revogação e reinstalação em Windows com LocalDB. Ele não foi executado nesta instância. A abertura sem LocalDB e o acesso por outro computador também precisam do ensaio Windows.
- A auditoria das dependências do empacotador retornou zero alertas após as atualizações em `ebde4f7`. A compilação TypeScript passou novamente.
- A tentativa com Wine e Xvfb recompilou o pacote x64 e montou a carga do NSIS, mas o Wine falhou ao executar o gerador do desinstalador. Os executáveis incompletos foram descartados. O NSIS final e o teste nativo dependem da execução de `desktop-windows`.
