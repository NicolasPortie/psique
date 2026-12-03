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
