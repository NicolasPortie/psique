#!/usr/bin/env bash
# Primeira instalação ou reaplicação do Compose de produção.
set -euo pipefail
cd "$(dirname "$0")/.."

falhar() { printf '%s\n' "$*" >&2; exit 1; }

[[ $(uname -s) == Linux ]] || falhar "Execute a instalação hospedada num servidor Linux."
for comando in docker openssl curl python3 flock timeout; do
  command -v "$comando" >/dev/null || falhar "Instale o comando $comando antes de continuar."
done
docker compose version >/dev/null 2>&1 || falhar "Instale o plugin Docker Compose v2."
docker info >/dev/null 2>&1 || falhar "O Docker não respondeu. Verifique o daemon e o acesso do seu usuário."

umask 077
exec 9>>.env.instalar.lock
flock -n 9 || falhar "Já existe uma instalação ou atualização em andamento neste diretório."
certificado=segredos/chaves-protecao.pfx
if [[ ! -e .env && ! -e $certificado ]]; then
  bash infra/gerar-segredos.sh
fi
[[ -s .env && -s $certificado ]] ||
  falhar "A configuração está incompleta. Restaure o par original .env e $certificado antes de repetir."
chmod 600 .env

# Use o mesmo .env no preflight e na subida, com a mesma precedência de variáveis do Compose.
compose=(docker compose --env-file .env -f docker-compose.yml -f docker-compose.producao.yml)
if ! "${compose[@]}" config --quiet >/dev/null 2>&1; then
  falhar "A configuração de produção é inválida. Confira os campos obrigatórios no .env e o suporte do Compose a !reset."
fi

validar_configuracao() {
  python3 -c '
import base64
import json
import os
import re
import subprocess
import sys

servicos = json.load(sys.stdin)["services"]
def ambiente(servico):
    # O Compose escapa cifrões ao exibir o modelo renderizado.
    return {chave: valor.replace("$$", "$") if isinstance(valor, str) else valor
            for chave, valor in servicos[servico]["environment"].items()}

api = ambiente("api")
caddy = ambiente("caddy")
sql = ambiente("sqlserver")
cifra = ambiente("cifra-banco")
redis = ambiente("redis")

def verificar(condicao, campo):
    if not condicao:
        sys.exit(f"Revise {campo} no .env.")

dominio = caddy["DOMINIO"]
host = r"(?=.{1,253}$)(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?"
verificar(re.fullmatch(host, dominio), "DOMINIO (nome DNS público, sem protocolo ou porta)")
for endereco, campo in ((caddy["EMAIL_ACME"], "EMAIL_ACME"), (api["Email__EmailRemetente"], "Email__EmailRemetente")):
    verificar(re.fullmatch(r"[^@\s]+@[^@\s]+\.[^@\s]+", endereco), campo)
verificar(re.fullmatch(host, api["Email__ServidorSmtp"]), "Email__ServidorSmtp (nome DNS)")
porta = api["Email__Porta"]
verificar(porta.isascii() and porta.isdigit() and len(porta) <= 5 and 1 <= int(porta) <= 65535, "Email__Porta")
verificar(api["Email__UsarSsl"].lower() in {"true", "false"}, "Email__UsarSsl")
verificar(bool(api["Email__Usuario"]) == bool(api["Email__Senha"]), "Email__Usuario e Email__Senha")
edicao = sql["MSSQL_PID"]
verificar(edicao.lower() == "express" or re.fullmatch(r"(?:[A-Za-z0-9]{5}-){4}[A-Za-z0-9]{5}", edicao), "SQL_EDICAO (Express ou chave Standard)")
verificar(len(api["Jwt__Chave"]) >= 32, "JWT_CHAVE")
try:
    hash_valido = len(base64.b64decode(api["Seguranca__ChaveHashDados"], validate=True)) >= 32
except ValueError:
    hash_valido = False
verificar(hash_valido, "HASH_CHAVE")
senha_sql = sql["MSSQL_SA_PASSWORD"]
grupos = sum(bool(re.search(padrao, senha_sql)) for padrao in (r"[A-Z]", r"[a-z]", r"[0-9]", r"[^A-Za-z0-9]"))
verificar(8 <= len(senha_sql) <= 128 and grupos >= 3 and not re.search(r"[\x27\x22;\r\n]", senha_sql), "SQL_SENHA")
for campo in ("TDE_SENHA_CHAVE_MESTRA", "TDE_SENHA_BACKUP"):
    valor = cifra[campo]
    verificar(len(valor) >= 8 and not re.search(r"[\x27\x22\r\n]", valor), campo)
verificar(bool(redis["REDISCLI_AUTH"]) and not re.search(r"[,\r\n]", redis["REDISCLI_AUTH"]), "REDIS_SENHA")
pfx = subprocess.run(
    ["openssl", "pkcs12", "-in", sys.argv[1], "-noout", "-passin", "env:PSIQUE_SENHA_PFX"],
    env={**os.environ, "PSIQUE_SENHA_PFX": api["Seguranca__CertificadoChavesSenha"]},
    stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
)
verificar(pfx.returncode == 0, "CERTIFICADO_CHAVES_SENHA e segredos/chaves-protecao.pfx")
print(f"https://{dominio}")
' "$certificado"
}

if ! url=$("${compose[@]}" config --format json 2>/dev/null | validar_configuracao); then
  falhar "Corrija a configuração indicada e execute infra/instalar.sh novamente."
fi

prazo_subida=${PSIQUE_PRAZO_SUBIDA:-900}
prazo_saude=${PSIQUE_PRAZO_SAUDE:-180}
[[ $prazo_subida =~ ^[1-9][0-9]{0,5}$ && $prazo_saude =~ ^[1-9][0-9]{0,5}$ ]] ||
  falhar "Informe prazos em segundos inteiros positivos em PSIQUE_PRAZO_SUBIDA e PSIQUE_PRAZO_SAUDE."

diagnosticar() {
  "${compose[@]}" ps --all --format '{{.Service}}: {{.Status}}' 2>/dev/null || true
  printf '%s\n' "Confira os serviços com docker compose -f docker-compose.yml -f docker-compose.producao.yml ps -a." >&2
}

printf 'Subindo os serviços de produção para %s…\n' "$url"
if ! timeout "$prazo_subida" "${compose[@]}" up --detach --build >/dev/null 2>&1; then
  diagnosticar
  falhar "A subida falhou ou excedeu o prazo. Confira o daemon, as imagens e os jobs migracoes e cifra-banco. Corrija a causa e execute novamente."
fi

fim=$((SECONDS + prazo_saude))
while (( SECONDS < fim )); do
  if curl -fsS --max-time 5 "$url/api/v1/saude" 2>/dev/null |
      python3 -c 'import json, sys; sys.exit(json.load(sys.stdin).get("status") != "Disponivel")' 2>/dev/null &&
      curl -fsS --max-time 5 -o /dev/null "$url/" 2>/dev/null; then
    printf 'Psique disponível em %s\n' "$url"
    exit 0
  fi
  sleep 2
done

diagnosticar
falhar "A saúde não confirmou prontidão em $url. Confira o DNS, as portas 80/443, o certificado HTTPS e o estado de api, sqlserver e redis."
