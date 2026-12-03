# Implantação em produção

Este guia sobe a Psique num servidor próprio com HTTPS, e-mail e backup automático.
Tudo roda em Docker: `docker-compose.yml` define os serviços e `docker-compose.producao.yml`
ajusta para produção.

## O que é preciso

- **Servidor Linux x86-64** (por exemplo Ubuntu 24.04) com pelo menos 2 vCPU, 4 GB de memória e 40 GB de disco,
  com Docker, o plugin Compose v2 (com suporte a `!reset`), Bash, OpenSSL, curl, Python 3,
  flock e timeout. O SQL Server sozinho pede 2 GB de memória.
- **Domínio** com um registro `A` apontando para o IP do servidor e as portas 80/TCP e 443/TCP liberadas (443/UDP se usar HTTP/3).
  O certificado HTTPS é emitido e renovado sozinho pelo Caddy (Let's Encrypt).
- **SMTP transacional** (Amazon SES, Brevo, Resend, Google Workspace etc.). Sem e-mail não há
  confirmação de cadastro nem recuperação de senha. Na porta 587 a conexão usa STARTTLS; na 465,
  defina `Email__UsarSsl=true` no `.env`.
- **Edição do SQL Server**, informada em `SQL_EDICAO`:

  | Edição | Custo | Limite | TDE (disco do banco cifrado) |
  | --- | --- | --- | --- |
  | `Express` | gratuita | 10 GB por banco | não |
  | `Standard` (chave do produto) | licença paga | sem limite prático | sim |

  A imagem padrão sobe como Developer, que a licença proíbe em produção; por isso a variável é obrigatória.
  Nos dois casos os dados pessoais e clínicos já chegam ao banco cifrados pela API (prefixo `cf1:`).
  Com Express, ative também a cifra de disco do servidor, que a maioria dos provedores oferece.

## Primeira subida

Na raiz do repositório, no servidor:

```bash
bash infra/instalar.sh
```

Na primeira execução, o script pergunta o domínio, os e-mails e a configuração SMTP.
Ele gera as senhas no `.env` e o PFX que protege o chaveiro de cifra em
`segredos/chaves-protecao.pfx`. Na porta 465 a geração seleciona TLS direto. Use
STARTTLS na configuração de porta 587. O servidor SMTP pode usar autenticação ou
permitir envio pelo IP do servidor.

Em seguida, o script valida a configuração, constrói as imagens, executa as
migrações e liga o TDE quando a edição permite. Ele aguarda uma resposta saudável
pelo domínio HTTPS e confere se a página inicial abre. Os limites padrão são 900
segundos para a subida dos serviços e 180 para a verificação HTTPS, ajustáveis
por `PSIQUE_PRAZO_SUBIDA` e `PSIQUE_PRAZO_SAUDE`.

Depois de corrigir uma falha, execute o mesmo comando novamente. O script
reutiliza o par `.env` e PFX e os volumes existentes. Se um dos arquivos do par
estiver ausente, restaure o original antes de repetir. Para uma produção que
ainda tem volumes existentes, preserve o chaveiro do Redis. Evite `docker compose
down -v`, pois ele remove os volumes da pilha.

Confira:

```bash
docker compose -f docker-compose.yml -f docker-compose.producao.yml ps
curl https://SEU-DOMINIO/api/v1/saude
docker compose -f docker-compose.yml -f docker-compose.producao.yml logs backup
```

A saúde deve responder `{"status":"Disponivel"}` e o log do backup terminar em `Backup concluído`.
Abra `https://SEU-DOMINIO` e crie a primeira conta com um endereço de teste. Confirme que o código chega por e-mail e que um backup posterior ao cadastro contém o banco e o chaveiro do mesmo horário.

## O que guardar fora do servidor

Sem estes arquivos, nenhum backup pode ser lido. Guarde-os num cofre (gerenciador de senhas ou
armazenamento cifrado), **separados** da cópia dos backups:

- `.env` (senhas, chaves de JWT e de hash, senhas do TDE);
- `segredos/chaves-protecao.pfx`;
- `backups/chaves/PsiqueTde.cer` e `PsiqueTde.pvk`, quando a edição for Standard.

## Backups

O serviço `backup` roda logo ao subir e depois a cada `BACKUP_INTERVALO_HORAS` (padrão 6 h), e guarda
`BACKUP_RETENCAO_DIAS` dias (padrão 14) em `backups/`:

- `backups/banco/Psique-AAAAMMDD-HHMMSS-NNNNNNNNN.bak`: banco completo, verificado com `RESTORE VERIFYONLY`;
- `backups/chaves/protecao-dados-AAAAMMDD-HHMMSS-NNNNNNNNN.txt`: o chaveiro da API no mesmo instante, cifrado pelo PFX.

O banco usa o modelo de recuperação simples, então o ponto de recuperação é o último backup: com o
padrão, perde-se no máximo 6 horas. Diminua o intervalo se precisar de menos.

Backup que fica só no servidor some junto com ele. Copie a pasta para fora com frequência, por exemplo
com `rclone` num agendamento do `cron`:

```bash
0 */6 * * * rclone sync /caminho/do/repositorio/backups remoto:psique-backups
```

## Restaurar

Coloque o `.bak` e o `.txt` de chaves do mesmo horário em `backups/banco` e `backups/chaves`, garanta que
`.env` e `segredos/chaves-protecao.pfx` são os originais, e rode:

```bash
bash infra/restaurar-backup.sh Psique-AAAAMMDD-HHMMSS-NNNNNNNNN.bak
```

O script para a API, recria o certificado do TDE quando ele existe, restaura o banco e o chaveiro e sobe
o sistema de novo. Ele substitui o banco atual. Teste a restauração num servidor separado de tempos em
tempos: backup que nunca foi restaurado não é garantia.

## Atualizar

```bash
git pull
bash infra/instalar.sh
```

As migrações rodam antes da API. Antes de atualizar, confira que o último backup terminou bem.

## Antes de abrir para outros psicólogos

- Revise os termos de uso e a política de privacidade com assessoria jurídica. O sistema guarda dados de
  saúde, que a LGPD trata como sensíveis.
- Defina o canal de contato e o encarregado de dados, e coloque os dois na política de privacidade.
- Ao mudar os termos, aumente `Seguranca:VersaoTermosUso` e a versão em `frontend/src/app/features/legal/documento-legal.tsx`.

## Evidências desta revisão

A validação do Compose e a geração do PFX passaram em Linux. Um ensaio do
instalador com subida e HTTPS simulados confirmou a repetição após falha sem
alterar o par .env/PFX. Em Development com Redis e Mailpit descartáveis, a API
entregou por STARTTLS e confirmou o código de cadastro. Um proxy Caddy local
serviu o front e a API em HTTPS com uma CA de teste. A saúde respondeu 503 sem
SQL Server.

A pilha completa ainda precisa ser ensaiada em uma VPS descartável. Confirme
a emissão do certificado pelo Caddy, o cadastro com e-mail real de teste,
o primeiro backup com chaveiro e a restauração em um segundo ambiente.
Registre os resultados no [ticket de validação](../../.scratch/implantacao-desktop/issues/05-validacao.md).
