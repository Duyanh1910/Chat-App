#!/usr/bin/env bash

set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

cd "$ROOT_DIR"

echo "==> Backend: dotnet test"
dotnet test "$ROOT_DIR/ChatApp.sln"

echo "==> Backend: dotnet format verification"
dotnet format "$ROOT_DIR/ChatApp.sln" --verify-no-changes --no-restore

cd "$ROOT_DIR/web"

#echo "==> Frontend: pnpm i18n:status"
#pnpm i18n:status

echo "==> Frontend: typecheck"
pnpm typecheck

echo "==> Frontend: React Doctor"
pnpm doctor

echo "==> Frontend: oxlint"
pnpm lint:oxlint

echo "==> Frontend: ESLint"
pnpm lint

echo "==> Frontend: pnpm test"
pnpm test

echo "==> Frontend: production build"
pnpm build

echo "==> Full stack verification passed"
