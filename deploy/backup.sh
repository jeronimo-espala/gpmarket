#!/usr/bin/env bash
# Backup diário do banco (roda no servidor pelo cron). Guarda 14 dias em /opt/gpmarket/backups.
set -euo pipefail
umask 077
DESTINO=/opt/gpmarket/backups
mkdir -p "$DESTINO"
ARQUIVO="$DESTINO/gpmarket-$(date +%F-%H%M).sql.gz"
docker compose -f /opt/gpmarket/deploy/compose.yml exec -T postgres \
  pg_dump -U gpmarket -d gpmarket --no-owner | gzip > "$ARQUIVO.tmp"
mv "$ARQUIVO.tmp" "$ARQUIVO"
find "$DESTINO" -name 'gpmarket-*.sql.gz' -mtime +14 -delete
