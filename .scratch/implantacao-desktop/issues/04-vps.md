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

## Comments

- Implementação em `61deaf1`. O instalador valida o Compose, os campos obrigatórios e o par senha/PFX. A subida e a confirmação por HTTPS têm prazos. O diagnóstico exibe o estado dos serviços. O backup usa nomes distintos mesmo após reinício no mesmo minuto.
- `bash -n` nos scripts e `docker compose -f docker-compose.yml -f docker-compose.producao.yml config --quiet` passaram em diretório descartável. A geração real do PFX passou. Um contêiner conferiu que o Compose preserva uma senha SMTP fictícia com apóstrofo, espaço, cerquilha e cifrão.
- Com a subida e o HTTPS simulados, a primeira execução, a repetição e a retomada após erro passaram. As somas SHA-256 de .env e PFX permaneceram iguais. O preflight também rejeitou um domínio com esquema.
- A pilha real de produção, o cadastro, o backup e a restauração estão pendentes. O proxy bloqueou o download da imagem SQL Server nesta máquina. A simulação valida o controle do instalador, sem exercitar os contêineres de produção.
