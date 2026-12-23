#!/bin/bash
# 在服务器上以 root 运行：bash /opt/aiyz-game/server/deploy/deploy.sh
set -euo pipefail
APP_DIR=/opt/aiyz-game
SRV="$APP_DIR/server"
NODE_BIN=/www/server/nodejs/v24.24.0/bin
NODE="$NODE_BIN/node"
NPM="$NODE_BIN/npm"
export PATH="$NODE_BIN:$PATH"

mkdir -p "$APP_DIR/logs"
cd "$SRV"

if [ ! -f .env ]; then
  echo "缺少 $SRV/.env"; exit 1
fi
set -a; . ./.env; set +a

MYSQL_BIN=$(command -v mysql || echo /www/server/mysql/bin/mysql)

echo "==> npm install"
$NPM install --omit=dev --no-audit --no-fund

echo "==> import schema"
"$MYSQL_BIN" -h127.0.0.1 -u"$DB_USER" -p"$DB_PASS" "$DB_NAME" < sql/schema.sql

echo "==> seed"
set -a; . ./.env; set +a
$NODE src/seed.js

echo "==> systemd"
cp deploy/aiyz-game.service /etc/systemd/system/aiyz-game.service
systemctl daemon-reload
systemctl enable aiyz-game >/dev/null
systemctl restart aiyz-game

echo "==> nginx"
CONF=$(grep -rl "game.aiyz.cloud" /www/server/panel/vhost/nginx/ | head -1 || true)
if [ -n "$CONF" ] && ! grep -q "location /game-api/" "$CONF"; then
  python3 - "$CONF" "$SRV/deploy/nginx-locations.conf" <<'PY'
import sys
conf, frag = sys.argv[1], sys.argv[2]
s = open(conf).read()
add = open(frag).read()
idx = s.find('location')
if idx == -1:
    idx = s.rfind('}')
open(conf, 'w').write(s[:idx] + add + '\n' + s[idx:])
PY
  nginx -t
  nginx -s reload
fi

sleep 1
echo "==> health"
curl -s -m 5 http://127.0.0.1:3100/game-api/health; echo
curl -s -m 5 https://game.aiyz.cloud/game-api/health; echo
echo "==> done"
