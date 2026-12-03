# 06: Definir acesso de outros computadores na rede

Status: draft
Spec: .scratch/implantacao-desktop/spec.md
Dependencies: .scratch/implantacao-desktop/issues/05-validacao.md
Blocked by: .scratch/implantacao-desktop/issues/05-validacao.md; decisão de produto para iniciar a etapa de rede

## Entrega

Registrar uma segunda etapa para acesso de outros computadores do consultório.

## Critérios de aceite

- [ ] Definir topologia servidor/cliente, descoberta ou endereço manual, pareamento, expiração e revogação de dispositivos, confiança e rotação do certificado e recuperação quando o servidor troca.
- [ ] Formalizar a decisão com critérios verificáveis para TLS, cookies, autorização de usuários, isolamento dos dados, logs e teste em pelo menos dois computadores.

## Decisões e restrições

O ADR sugere cliente Electron pareado por código com certificado fixado. Desenvolver a etapa de rede depois de uma decisão explícita e de testes de confiança TLS. A versão Local inicial mantém binding e proteção de loopback.

## Validação

O resultado deste ticket é um escopo decidido e documentado. A validação da primeira versão termina no ticket 05.
