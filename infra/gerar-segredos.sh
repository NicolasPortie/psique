#!/usr/bin/env bash
# Prepara um servidor novo: gera o .env de produção com senhas aleatórias e o certificado (PFX)
# que protege as chaves de cifra. Rode uma única vez, na raiz do repositório, no próprio servidor.
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -e .env ] || [ -e segredos/chaves-protecao.pfx ]; then
  echo "Já existe .env ou segredos/chaves-protecao.pfx. Nada foi alterado." >&2
  exit 1
fi

read -rp "Domínio do sistema (ex.: app.seudominio.com.br): " dominio
read -rp "E-mail para avisos do certificado HTTPS: " email_acme
read -rp "Edição do SQL Server (Express ou a chave da Standard) [Express]: " edicao
edicao=${edicao:-Express}
read -rp "Servidor SMTP: " smtp
read -rp "Porta SMTP [587]: " porta
porta=${porta:-587}
usar_ssl=false
if [[ $porta == 465 ]]; then usar_ssl=true; fi
read -rp "Usuário SMTP: " smtp_usuario
read -rsp "Senha SMTP: " smtp_senha; echo
read -rp "E-mail remetente: " remetente

aleatorio() { openssl rand -hex "$1"; }
senha_certificado=$(aleatorio 24)

umask 077
temporario=$(mktemp -d .env.gerando.XXXXXX)
publicou_certificado=false
limpar() {
  if $publicou_certificado && [[ ! -e .env ]]; then
    rm -f segredos/chaves-protecao.pfx
  fi
  rm -rf "$temporario"
}
trap limpar EXIT
trap 'exit 1' HUP INT TERM
mkdir -p segredos backups
openssl req -x509 -newkey rsa:3072 -sha256 -days 3650 -nodes -subj "/CN=Psique chaves de dados" \
  -keyout "$temporario/chave.pem" -out "$temporario/certificado.pem" 2>/dev/null
PSIQUE_SENHA_PFX=$senha_certificado openssl pkcs12 -export \
  -inkey "$temporario/chave.pem" -in "$temporario/certificado.pem" \
  -out "$temporario/chaves-protecao.pfx" -passout env:PSIQUE_SENHA_PFX
chmod 644 "$temporario/chaves-protecao.pfx"

# Aspas simples preservam $, # e espaços digitados nas configurações SMTP.
literal_env() {
  local valor=$1
  valor=${valor//\'/\\\'}
  printf "'%s'" "$valor"
}

cat > "$temporario/configuracao" <<EOF
DOMINIO=$(literal_env "$dominio")
EMAIL_ACME=$(literal_env "$email_acme")
SQL_EDICAO=$(literal_env "$edicao")

JWT_CHAVE=$(aleatorio 32)
HASH_CHAVE=$(openssl rand -base64 32)
SQL_SENHA=Vc!$(aleatorio 12)Aa1
REDIS_SENHA=$(aleatorio 16)
TDE_SENHA_CHAVE_MESTRA=Tm!$(aleatorio 12)Aa1
TDE_SENHA_BACKUP=Tb!$(aleatorio 12)Aa1
CERTIFICADO_CHAVES_SENHA=$senha_certificado

Email__ServidorSmtp=$(literal_env "$smtp")
Email__Porta=$(literal_env "$porta")
Email__UsarSsl=$usar_ssl
Email__Usuario=$(literal_env "$smtp_usuario")
Email__Senha=$(literal_env "$smtp_senha")
Email__EmailRemetente=$(literal_env "$remetente")

BACKUP_INTERVALO_HORAS=6
BACKUP_RETENCAO_DIAS=14
EOF

# Links no mesmo sistema de arquivos publicam os arquivos sem sobrescrever uma configuração existente.
ln "$temporario/chaves-protecao.pfx" segredos/chaves-protecao.pfx
publicou_certificado=true
ln "$temporario/configuracao" .env

echo
echo "Pronto: .env e segredos/chaves-protecao.pfx criados."
echo "Guarde uma cópia dos dois num cofre fora deste servidor. Sem eles, os backups não podem ser lidos."
