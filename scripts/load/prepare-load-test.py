#!/usr/bin/env python3
"""Provision funded PayLink load-test accounts and write their JWTs to tokens.json.

The default fraud configuration allows five payment attempts per account per
60 seconds. A 100 TPS / 60 second run needs at least 1,200 distinct accounts;
the default creates 1,500 accounts so every account stays below the velocity
limit even if iterations are delivered slightly faster than scheduled.
"""

from __future__ import annotations

import argparse
import concurrent.futures
import json
import os
import secrets
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DEFAULT_TOKENS_FILE = ROOT / "scripts" / "load" / "tokens.json"
DEFAULT_METADATA_FILE = ROOT / "artifacts" / "load-test" / "provisioning.json"
DEFAULT_PASSWORD = "LoadTest-Password-2026!"


def default_admin_password() -> str | None:
    if os.environ.get("DEVELOPMENT_SEED_PASSWORD"):
        return os.environ["DEVELOPMENT_SEED_PASSWORD"]
    env_file = ROOT / ".env"
    if env_file.exists():
        for line in env_file.read_text().splitlines():
            key, separator, value = line.partition("=")
            if separator and key.strip() == "DEVELOPMENT_SEED_PASSWORD":
                return value.strip().strip("\"'")
    return None


def request_json(
    base_url: str,
    method: str,
    path: str,
    payload: dict | None = None,
    headers: dict[str, str] | None = None,
    timeout: float = 60.0,
) -> tuple[int, dict | list | str | None]:
    data = None if payload is None else json.dumps(payload).encode()
    request = urllib.request.Request(
        base_url.rstrip("/") + path,
        data=data,
        method=method,
        headers={"Content-Type": "application/json", **(headers or {})},
    )
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            body = response.read().decode()
            return response.status, json.loads(body) if body else None
    except urllib.error.HTTPError as error:
        body = error.read().decode()
        try:
            parsed = json.loads(body) if body else None
        except json.JSONDecodeError:
            parsed = body
        return error.code, parsed


def request_with_retry(
    base_url: str,
    method: str,
    path: str,
    payload: dict | None = None,
    headers: dict[str, str] | None = None,
    attempts: int = 6,
) -> tuple[int, dict | list | str | None]:
    delay = 0.2
    last_error: Exception | None = None
    for attempt in range(1, attempts + 1):
        try:
            status, body = request_json(base_url, method, path, payload, headers)
            if status < 500 or status == 501:
                return status, body
            last_error = RuntimeError(f"HTTP {status} {body}")
        except (urllib.error.URLError, TimeoutError, OSError) as error:
            last_error = error
        if attempt < attempts:
            time.sleep(delay)
            delay = min(delay * 2, 5.0)
    raise RuntimeError(f"{method} {path} failed after {attempts} attempts: {last_error}")


def register_account(
    base_url: str,
    run_id: str,
    index: int,
    password: str,
) -> dict:
    email = f"load-{run_id}-{index:04d}@paylink.local"
    status, body = request_with_retry(
        base_url,
        "POST",
        "/api/auth/register",
        {
            "fullName": f"Load Test User {index:04d}",
            "email": email,
            "phoneNumber": None,
            "password": password,
            "role": "Customer",
        },
    )
    if status == 409:
        # A transient failure may have committed the registration before returning 5xx.
        status, body = request_with_retry(
            base_url,
            "POST",
            "/api/auth/login",
            {"email": email, "password": password},
        )
    if status not in (200, 201) or not isinstance(body, dict) or "accessToken" not in body:
        raise RuntimeError(f"Registration failed for {email}: HTTP {status} {body}")

    return {
        "index": index,
        "email": email,
        "accountId": body["accountId"],
        "token": body["accessToken"],
    }


def login_admin(base_url: str, password: str) -> str:
    status, body = request_with_retry(
        base_url,
        "POST",
        "/api/auth/login",
        {"email": "admin@paylink.local", "password": password},
    )
    if status != 200 or not isinstance(body, dict) or "accessToken" not in body:
        raise RuntimeError(f"Admin login failed: HTTP {status} {body}")
    return body["accessToken"]


def verify_account(base_url: str, account: dict, admin_token: str, password: str) -> dict:
    status, body = request_with_retry(
        base_url,
        "PATCH",
        f"/api/admin/accounts/{account['accountId']}/verify",
        headers={"Authorization": f"Bearer {admin_token}"},
    )
    if status != 200 or not isinstance(body, dict):
        raise RuntimeError(f"Account verification failed for {account['email']}: HTTP {status} {body}")
    status, body = request_with_retry(
        base_url,
        "POST",
        "/api/auth/login",
        {"email": account["email"], "password": password},
    )
    if status != 200 or not isinstance(body, dict) or "accessToken" not in body:
        raise RuntimeError(f"Verified account login failed for {account['email']}: HTTP {status} {body}")
    account["token"] = body["accessToken"]
    return account


def top_up_account(base_url: str, run_id: str, account: dict, password: str, top_up_amount: float) -> float | None:
    index = account["index"]
    idempotency_key = f"load-topup-{run_id}-{index:04d}"
    status, body = request_with_retry(
        base_url,
        "POST",
        "/api/wallets/top-up/card",
        {"amount": top_up_amount, "idempotencyKey": idempotency_key, "cardLast4": "4242"},
        headers={"Authorization": f"Bearer {account['token']}", "Idempotency-Key": idempotency_key},
    )
    if status != 200 or not isinstance(body, dict):
        raise RuntimeError(f"Top-up failed for {account['email']}: HTTP {status} {body}")
    return body.get("availableBalance")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base-url", default=os.environ.get("PAYLINK_URL", "http://localhost:5080"))
    parser.add_argument("--accounts", type=int, default=1500)
    parser.add_argument("--top-up", type=float, default=1500.00)
    parser.add_argument("--concurrency", type=int, default=8)
    parser.add_argument("--password", default=DEFAULT_PASSWORD)
    parser.add_argument(
        "--admin-password",
        default=default_admin_password(),
        help="Local seed admin password. Defaults to DEVELOPMENT_SEED_PASSWORD in the environment or .env.",
    )
    parser.add_argument("--run-id", default=None)
    parser.add_argument("--tokens-file", type=Path, default=DEFAULT_TOKENS_FILE)
    parser.add_argument("--metadata-file", type=Path, default=DEFAULT_METADATA_FILE)
    args = parser.parse_args()

    if args.accounts < 1:
        parser.error("--accounts must be at least 1")
    if not args.admin_password:
        parser.error("--admin-password or DEVELOPMENT_SEED_PASSWORD is required to verify payment accounts")

    run_id = args.run_id or f"{time.strftime('%Y%m%d%H%M%S')}-{secrets.token_hex(3)}"
    started = time.perf_counter()
    results: list[dict] = []

    print(
        f"Registering {args.accounts} accounts against {args.base_url} "
        f"(top-up {args.top_up:.2f} EGP each, concurrency {args.concurrency}, run {run_id})..."
    )
    with concurrent.futures.ThreadPoolExecutor(max_workers=args.concurrency) as pool:
        futures = {
            pool.submit(
                register_account,
                args.base_url,
                run_id,
                index,
                args.password,
            ): index
            for index in range(args.accounts)
        }
        for completed, future in enumerate(concurrent.futures.as_completed(futures), start=1):
            try:
                results.append(future.result())
            except Exception as error:  # noqa: BLE001 - surface provisioning failures clearly
                for pending in futures:
                    pending.cancel()
                print(f"ERROR: {error}", file=sys.stderr)
                return 1
            if completed % 100 == 0 or completed == args.accounts:
                elapsed = time.perf_counter() - started
                print(f"  registered {completed}/{args.accounts} ({elapsed:.1f}s)")

    results.sort(key=lambda item: item["index"])
    admin_token = login_admin(args.base_url, args.admin_password)
    print(f"Verifying {args.accounts} accounts and refreshing their tokens...")
    with concurrent.futures.ThreadPoolExecutor(max_workers=args.concurrency) as pool:
        futures = {
            pool.submit(verify_account, args.base_url, account, admin_token, args.password): account
            for account in results
        }
        for completed, future in enumerate(concurrent.futures.as_completed(futures), start=1):
            try:
                future.result()
            except Exception as error:  # noqa: BLE001 - surface provisioning failures clearly
                for pending in futures:
                    pending.cancel()
                print(f"ERROR: {error}", file=sys.stderr)
                return 1
            if completed % 100 == 0 or completed == args.accounts:
                print(f"  verified {completed}/{args.accounts}")

    print(f"Funding {args.accounts} wallets (concurrency {args.concurrency})...")
    with concurrent.futures.ThreadPoolExecutor(max_workers=args.concurrency) as pool:
        futures = {
            pool.submit(
                top_up_account,
                args.base_url,
                run_id,
                account,
                args.password,
                args.top_up,
            ): account
            for account in results
        }
        for completed, future in enumerate(concurrent.futures.as_completed(futures), start=1):
            account = futures[future]
            try:
                account["availableBalance"] = future.result()
            except Exception as error:  # noqa: BLE001 - surface provisioning failures clearly
                for pending in futures:
                    pending.cancel()
                print(f"ERROR: {error}", file=sys.stderr)
                return 1
            if completed % 100 == 0 or completed == args.accounts:
                elapsed = time.perf_counter() - started
                print(f"  funded {completed}/{args.accounts} ({elapsed:.1f}s)")

    tokens = [item["token"] for item in results]

    args.tokens_file.parent.mkdir(parents=True, exist_ok=True)
    temporary = args.tokens_file.with_suffix(args.tokens_file.suffix + ".tmp")
    temporary.write_text(json.dumps(tokens))
    temporary.replace(args.tokens_file)

    metadata = {
        "runId": run_id,
        "baseUrl": args.base_url,
        "accounts": args.accounts,
        "topUpPerAccount": args.top_up,
        "tokensFile": str(args.tokens_file),
        "createdAtUtc": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
        "durationSeconds": round(time.perf_counter() - started, 2),
        "accountsDetail": [
            {"email": item["email"], "accountId": item["accountId"]} for item in results
        ],
    }
    args.metadata_file.parent.mkdir(parents=True, exist_ok=True)
    args.metadata_file.write_text(json.dumps(metadata, indent=2))

    print(
        f"Wrote {len(tokens)} tokens to {args.tokens_file} in "
        f"{time.perf_counter() - started:.1f}s."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
