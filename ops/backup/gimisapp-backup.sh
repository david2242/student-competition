#!/usr/bin/env bash
# Nightly offsite backup of the data on LXC 101 that git cannot rebuild:
# the prod database, n8n's database and encryption key, and the prod env file.
# Kopia encrypts on this machine and sends the snapshot to the Hetzner
# Storage Box (sub-account of its own). Gatus is told the outcome either way;
# if nothing arrives for 26 hours, Gatus turns red.
#
# Runs as root from gimisapp-backup.timer. Install and restore: README.md.
set -euo pipefail

STAGING=/var/backups/gimisapp
N8N_DATA=/var/lib/docker/volumes/n8n_n8n-data/_data
PROD_ENV=/opt/student-competition/.env.prod

# GATUS_URL and GATUS_TOKEN. The Kopia password is kept by `kopia repository connect`.
# shellcheck source=/dev/null
source /etc/gimisapp-backup.env

report() {
  curl -fsS -m 10 -X POST -H "Authorization: Bearer ${GATUS_TOKEN}" \
    "${GATUS_URL}?success=$1&error=$2" >/dev/null || true
}
trap 'report false "failed-at-line-${LINENO}"' ERR

umask 077
mkdir -p "$STAGING"

# 1. Prod Postgres: a logical dump is consistent while the app writes.
postgres_container="$(docker ps -q \
  --filter label=com.docker.compose.project=prod \
  --filter label=com.docker.compose.service=postgres-prod)"
test -n "$postgres_container"
docker exec "$postgres_container" \
  sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" --format=custom' \
  > "$STAGING/prod.dump.tmp"
test -s "$STAGING/prod.dump.tmp"
mv "$STAGING/prod.dump.tmp" "$STAGING/prod.dump"

# 2. n8n: SQLite's online backup is safe while n8n writes; a plain copy is not.
#    `config` holds the key n8n encrypts its stored credentials with.
sqlite3 "$N8N_DATA/database.sqlite" ".backup '$STAGING/n8n.sqlite'"
cp "$N8N_DATA/config" "$STAGING/n8n-config"

# 3. The prod env file: database password and admin seed, needed for a rebuild.
cp "$PROD_ENV" "$STAGING/env.prod"

# 4. Encrypted, deduplicated snapshot to the Storage Box (retention: README.md).
kopia snapshot create "$STAGING" --description "nightly"

report true ""
