#!/usr/bin/env bash
set -euo pipefail

project_dir="$(cd "$(dirname "$0")/.." && pwd)"
build_dir="$(mktemp -d /tmp/cibers-frontend.XXXXXX)"

cleanup() {
  rm -rf "$build_dir"
}
trap cleanup EXIT

rsync -a --exclude node_modules "$project_dir/frontend/" "$build_dir/frontend/"
cp -R "$project_dir/frontend/node_modules" "$build_dir/frontend/node_modules"

(
  cd "$build_dir/frontend"
  npm run build
)

mkdir -p "$project_dir/wwwroot"
rsync -a --delete "$build_dir/wwwroot/" "$project_dir/wwwroot/"
