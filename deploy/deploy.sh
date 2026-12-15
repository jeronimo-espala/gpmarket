#!/usr/bin/env bash
# Envia a API, as migrations e estes arquivos para a VPS e sobe tudo.
# Uso (na raiz do projeto): deploy/deploy.sh root@<ip-da-vps>
# Vai o que está no disco (arquivos do git, inclusive os ainda não commitados), sem o que o .gitignore ignora.
set -euo pipefail
SERVIDOR=${1:?uso: deploy/deploy.sh root@<ip-da-vps>}
cd "$(git rev-parse --show-toplevel)"

git ls-files -co --exclude-standard backend/GpMarket.Api database deploy \
  | tar -cz -T - \
  | ssh "$SERVIDOR" 'set -e; mkdir -p /opt/gpmarket && cd /opt/gpmarket \
      && rm -rf backend database && tar -xz && chmod +x deploy/*.sh'

ssh "$SERVIDOR" 'set -e; cd /opt/gpmarket/deploy \
  && docker compose up -d --build --remove-orphans \
  && docker image prune -f >/dev/null \
  && docker compose ps'
