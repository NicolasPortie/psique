# 01: Completar a API e o modelo

Status: ready-for-agent
Spec: .scratch/implantacao-desktop/spec.md
Dependencies: none
Blocked by: none

## Entrega

Fechar a implementação parcial da API e manter o contrato do modo Hospedado.

## Critérios de aceite

- [ ] Build volta a passar. DTOs validam formato, tamanho, senha e aceite aplicável dos termos. O hash do código de recuperação é opcional na entidade, com migração aditiva e snapshot; usuários existentes continuam válidos.
- [ ] O front consegue consultar modo e necessidade de primeiro acesso, com resposta mínima e escopo compatível com o modo. No Local, o primeiro acesso requer token aleatório de instalação e banco vazio sob trava. A criação usa a transação, auditoria e emissão de sessão já existentes. Dois pedidos simultâneos produzem uma única conta.
- [ ] A recuperação local valida o código por hash, limita tentativas, troca senha e código uma vez sob concorrência e invalida sessões anteriores. Falhas deixam o banco consistente. Código e token ficam fora de logs, URLs e auditoria.
- [ ] Cadastro e recuperação por e-mail permanecem funcionais no Hospedado. Rotas exclusivas de cada modo retornam 404 no outro. Alinhe no ADR o caso de instalação já configurada com a resposta 409 prevista no serviço.
- [ ] No Local, a API aceita somente loopback, impede origem ou host indevidos nas operações com credenciais, usa DPAPI para o chaveiro e aplica migrações antes de atender. Conferir binding e middleware, inclusive interações com proxies e cabeçalhos encaminhados. Cookies seguem o contrato por modo e CSP/cache preservam a separação entre SPA e API. Rota desconhecida da API responde como API.

## Decisões e restrições

Revisar `Program.cs`, `AutenticacaoController`, `IAutenticacaoService`, `AutenticacaoService`, `Usuario`, `AppDbContext`, `TravaOperacao` e `SaudeController`. Mantenha os atalhos de Development fora de Local e preserve a validação de Redis/SMTP/HTTPS em produção.

## Validação

Build da solução, testes de autenticação e integridade relacional, regressões de concorrência e migração em banco criado antes da mudança. Verificar o script idempotente e a ausência de mudanças pendentes no modelo EF.
