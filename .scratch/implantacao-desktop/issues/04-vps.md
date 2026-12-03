# 04: Simplificar a instalação hospedada

Status: ready-for-agent
Spec: .scratch/implantacao-desktop/spec.md
Dependencies: none
Blocked by: none

## Entrega

Entregar o fluxo documentado de primeira instalação na VPS Linux.

## Critérios de aceite

- [ ] `infra/instalar.sh` usa os Compose existentes, valida dependências e valores obrigatórios, reutiliza `infra/gerar-segredos.sh`, sobe os serviços e aguarda saúde com prazo. A saída aponta a URL e fornece diagnóstico sem expor segredos.
- [ ] Uma segunda execução não sobrescreve `.env`, PFX, chaveiro, banco ou backups. Uma falha parcial permite repetir o processo com os dados preservados.
- [ ] O guia cobre domínio, portas, SMTP, edição do SQL, HTTPS, migrações, saúde, backup, restauração e atualização. A geração de segredos e a subida usam o Compose de produção e passam por teste em Linux.

## Decisões e restrições

Manter Caddy, Redis, SQL Server e a composição existentes. Ao validar, usar ambiente descartável e credenciais próprias de teste. Este ticket pode ser implementado pela ordem do plano sem depender do executável Windows.

## Validação

Sintaxe dos scripts, `docker compose -f docker-compose.yml -f docker-compose.producao.yml config --quiet`, subida limpa e repetida, recuperação após erro e smoke test com saúde, cadastro e backup.
