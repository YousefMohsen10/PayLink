#!/usr/bin/env bash
set -Eeuo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
WATCH_BRANCH="${PAYLINK_WATCH_BRANCH:-develop}"
DEPLOY_DIR="${PAYLINK_DEPLOY_DIR:-$HOME/PayLink-deploy}"
POLL_SECONDS="${PAYLINK_POLL_SECONDS:-20}"
UNIT_NAME="paylink-watcher.service"
UNIT_DIR="${XDG_CONFIG_HOME:-$HOME/.config}/systemd/user"
SERVICE_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/paylink-watcher"
UNIT_FILE="$UNIT_DIR/$UNIT_NAME"
WRAPPER="$SERVICE_DIR/watch-and-deploy.sh"

if ! command -v systemctl >/dev/null 2>&1; then
  echo "systemctl is required to install the user service." >&2
  exit 1
fi
if [[ ! -f "$REPO_ROOT/.env" ]]; then
  echo "Note: $REPO_ROOT/.env is missing; the watcher will fall back to the deployment clone's .env.example."
fi

mkdir -p "$UNIT_DIR" "$SERVICE_DIR"
install -m 755 "$REPO_ROOT/deploy/watch-and-deploy.sh" "$WRAPPER"

cat >"$UNIT_FILE" <<EOF
[Unit]
Description=PayLink local auto-deploy watcher (${WATCH_BRANCH})

[Service]
Type=simple
WorkingDirectory=${REPO_ROOT}
Environment="PAYLINK_SOURCE_REPO=${REPO_ROOT}"
Environment="PAYLINK_DEPLOY_DIR=${DEPLOY_DIR}"
Environment="PAYLINK_WATCH_BRANCH=${WATCH_BRANCH}"
Environment="PAYLINK_POLL_SECONDS=${POLL_SECONDS}"
ExecStart=/bin/bash "${WRAPPER}"
Restart=always
RestartSec=10

[Install]
WantedBy=default.target
EOF

systemctl --user daemon-reload
systemctl --user enable "$UNIT_NAME"
systemctl --user restart "$UNIT_NAME"
sleep 1
systemctl --user --no-pager --full status "$UNIT_NAME" || true
echo "PayLink watcher installed. Website: http://localhost:3000 (deploys on updates to origin/${WATCH_BRANCH})."
echo "Logs: journalctl --user -u ${UNIT_NAME} -f"

if command -v loginctl >/dev/null 2>&1; then
  if [[ "$(loginctl show-user "$USER" -p Linger --value 2>/dev/null || true)" != "yes" ]]; then
    echo "Note: run 'sudo loginctl enable-linger $USER' to keep the watcher running after logout/reboot."
  fi
fi
