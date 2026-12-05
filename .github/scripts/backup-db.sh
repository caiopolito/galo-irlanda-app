#!/usr/bin/env bash
# Copia o banco (pg_dump) e prova que a cópia volta, restaurando num Postgres descartável (ADR 0005).
# Uso: DATABASE_URL=postgresql://... backup-db.sh saida.dump
# O repositório é público e os logs também: nada daqui pode imprimir endereço, senha ou dados do banco.
set -euo pipefail

out=${1:?"informe o arquivo de saída"}
: "${DATABASE_URL:?"falta DATABASE_URL (conexão direta do Neon, formato postgresql://)"}"
case $DATABASE_URL in
  postgres://* | postgresql://*) ;;
  *) echo "DATABASE_URL precisa estar no formato postgresql:// (não o 'Host=...' da API)."; exit 1 ;;
esac

# O host do banco não aparece nem em mensagem de erro de conexão.
host=${DATABASE_URL#*@}
host=${host%%[:/?]*}
[ -n "${GITHUB_ACTIONS:-}" ] && echo "::add-mask::$host"

verify="backup-verify-$$"
errors=$(mktemp)
trap 'docker rm -f "$verify" >/dev/null 2>&1 || true; rm -f "$errors"' EXIT

# O pg_dump tem que ser da mesma versão principal do servidor.
version=$(docker run --rm -e DATABASE_URL postgres:alpine \
  sh -c 'psql "$DATABASE_URL" -XAtc "show server_version_num"')
major=$((version / 10000))
image="postgres:$major-alpine"
echo "Postgres $major"

docker run --rm -e DATABASE_URL "$image" \
  sh -c 'pg_dump "$DATABASE_URL" --format=custom --no-owner --no-privileges' >"$out"
echo "Cópia feita: $(du -h "$out" | cut -f1)"

docker run -d --name "$verify" -e POSTGRES_PASSWORD=descartavel "$image" >/dev/null
# Pela rede (-h): o servidor temporário da inicialização só atende no socket.
for _ in $(seq 60); do
  docker exec "$verify" pg_isready -q -h 127.0.0.1 -U postgres && break
  sleep 1
done

# A saída do pg_restore pode citar linhas das tabelas: fica fora do log.
if ! docker exec -i "$verify" pg_restore -h 127.0.0.1 -U postgres -d postgres \
  --no-owner --no-privileges --exit-on-error <"$out" >/dev/null 2>"$errors"; then
  echo "A cópia não restaurou. Reproduza fora do CI para ver o erro (docs/backup.md)."
  exit 1
fi

migrations=$(docker exec "$verify" psql -h 127.0.0.1 -U postgres -XAtc 'select count(*) from "__EFMigrationsHistory"' 2>/dev/null) || migrations=0
if [ "$migrations" -lt 1 ]; then
  echo "A cópia restaurou, mas sem o histórico de migrations: o banco está certo?"
  exit 1
fi
echo "Restauração conferida: $migrations migrations."
