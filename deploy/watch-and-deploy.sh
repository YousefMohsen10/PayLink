#!/usr/bin/env bash
set -Eeuo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SOURCE_REPO="${PAYLINK_SOURCE_REPO:-$(cd "$SCRIPT_DIR/.." && pwd)}"
DEPLOY_DIR="${PAYLINK_DEPLOY_DIR:-$HOME/PayLink-deploy}"
WATCH_BRANCH="${PAYLINK_WATCH_BRANCH:-develop}"
PROJECT_NAME="${PAYLINK_PROJECT_NAME:-paylink}"
POLL_SECONDS="${PAYLINK_POLL_SECONDS:-20}"
RETRY_SECONDS="${PAYLINK_RETRY_SECONDS:-300}"
HEALTH_TIMEOUT_SECONDS="${PAYLINK_HEALTH_TIMEOUT_SECONDS:-180}"
SITE_URL="${PAYLINK_SITE_URL:-http://localhost:3000}"
STATE_DIR="${PAYLINK_STATE_DIR:-${XDG_STATE_HOME:-$HOME/.local/state}/paylink-watcher}"
STATE_FILE="$STATE_DIR/last-deployed-${WATCH_BRANCH}.sha"
LOCK_FILE="$STATE_DIR/watcher.lock"
ONCE=0

if [[ "${1:-}" == "--once" ]]; then
  ONCE=1
fi

log() {
  printf '%s %s\n' "$(date -Is)" "$*"
}

find_pwsh() {
  if [[ -n "${PAYLINK_PWSH:-}" ]]; then
    printf '%s\n' "$PAYLINK_PWSH"
  elif command -v pwsh >/dev/null 2>&1; then
    command -v pwsh
  elif [[ -x "$HOME/.local/share/powershell/pwsh" ]]; then
    printf '%s\n' "$HOME/.local/share/powershell/pwsh"
  else
    return 1
  fi
}

PWSH="$(find_pwsh || true)"
if [[ -z "$PWSH" ]]; then
  echo "PowerShell 7 (pwsh) is required. Install it or set PAYLINK_PWSH." >&2
  exit 1
fi
for tool in git curl python3 docker flock; do
  command -v "$tool" >/dev/null 2>&1 || {
    echo "Required command not found: $tool" >&2
    exit 1
  }
done

mkdir -p "$STATE_DIR"
exec 9>"$LOCK_FILE"
if ! flock -n 9; then
  echo "Another PayLink watcher is already running (lock: $LOCK_FILE)." >&2
  exit 1
fi

REPO_URL="${PAYLINK_REPO_URL:-$(git -C "$SOURCE_REPO" remote get-url origin)}"
if [[ -z "$REPO_URL" ]]; then
  echo "Could not determine repository URL from $SOURCE_REPO." >&2
  exit 1
fi

ensure_deploy_clone() {
  if [[ ! -d "$DEPLOY_DIR/.git" ]]; then
    mkdir -p "$(dirname "$DEPLOY_DIR")"
    log "Cloning $REPO_URL into $DEPLOY_DIR"
    git clone --quiet --no-checkout --branch "$WATCH_BRANCH" --single-branch "$REPO_URL" "$DEPLOY_DIR"
  fi
  git -C "$DEPLOY_DIR" remote set-url origin "$REPO_URL"
}

fetch_remote_sha() {
  git -C "$DEPLOY_DIR" fetch --quiet --prune origin "+refs/heads/${WATCH_BRANCH}:refs/remotes/origin/${WATCH_BRANCH}"
  git -C "$DEPLOY_DIR" rev-parse "origin/${WATCH_BRANCH}"
}

sync_env_file() {
  if [[ -f "$SOURCE_REPO/.env" ]]; then
    install -m 600 "$SOURCE_REPO/.env" "$DEPLOY_DIR/.env"
  elif [[ ! -f "$DEPLOY_DIR/.env" ]]; then
    install -m 600 "$DEPLOY_DIR/.env.example" "$DEPLOY_DIR/.env"
  fi
}

verify_site() {
  curl --fail --silent --show-error --max-time 10 "$SITE_URL/" | grep -Fq '<div id="root"></div>' &&
    curl --fail --silent --show-error --max-time 10 "$SITE_URL/api/health" |
    python3 -c 'import json, sys; data = json.load(sys.stdin); raise SystemExit(0 if data.get("status") == "Healthy" else 1)'
}

deploy_sha() {
  local sha="$1"
  git -C "$DEPLOY_DIR" checkout --quiet --force --detach "$sha"
  git -C "$DEPLOY_DIR" clean -fd --quiet
  sync_env_file
  log "Deploying $WATCH_BRANCH@${sha:0:12} to project $PROJECT_NAME"
  if ! "$PWSH" -NoLogo -NoProfile -File "$DEPLOY_DIR/deploy/deploy-local.ps1" \
    -ProjectName "$PROJECT_NAME" -HealthTimeoutSeconds "$HEALTH_TIMEOUT_SECONDS"; then
    log "deploy/deploy-local.ps1 failed for $WATCH_BRANCH@${sha:0:12}"
    return 1
  fi
  if ! verify_site; then
    log "Website verification failed at $SITE_URL after deployment"
    return 1
  fi
  printf '%s\n' "$sha" >"$STATE_FILE"
  log "Deployment succeeded: $WATCH_BRANCH@${sha:0:12}; website is live at $SITE_URL"
}

while true; do
  if ! ensure_deploy_clone; then
    log "Unable to prepare deployment clone at $DEPLOY_DIR; retrying in ${RETRY_SECONDS}s"
    if ((ONCE)); then exit 1; fi
    sleep "$RETRY_SECONDS"
    continue
  fi

  if ! REMOTE_SHA="$(fetch_remote_sha)"; then
    log "Unable to fetch $WATCH_BRANCH from origin; retrying in ${RETRY_SECONDS}s"
    if ((ONCE)); then exit 1; fi
    sleep "$RETRY_SECONDS"
    continue
  fi

  LAST_SHA="$(cat "$STATE_FILE" 2>/dev/null || true)"
  if [[ "$REMOTE_SHA" != "$LAST_SHA" ]]; then
    if ! deploy_sha "$REMOTE_SHA"; then
      if ((ONCE)); then exit 1; fi
      log "Deployment failed; retrying in ${RETRY_SECONDS}s"
      sleep "$RETRY_SECONDS"
      continue
    fi
  fi

  if ((ONCE)); then exit 0; fi
  sleep "$POLL_SECONDS"
done
