#!/usr/bin/env bash
# Example: bash .github/scripts/test-linux-image.sh jtldemo:ci

# Exit the script immediately if any command errors, undefined variables, 
# or failures within a pipeline.
set -euo pipefail

# Start the Docker image,and assign output to 'container'.
container=$(docker run --detach --publish 127.0.0.1::8080 \
  --env ConnectionStrings__Wawi=ci-test "${1:?Pass the image to test}")

# Print diagnostics on failure and always remove the test container.
cleanup() {
  if (( $? != 0 )); then
    docker logs "$container" >&2
    docker inspect --format '{{json .State.Health}}' "$container" >&2
  fi
  docker rm --force "$container" >/dev/null
}

# Tells Bash to call the cleanup function whenever the script exits.
trap cleanup EXIT

# Wait up to 60 seconds for Docker's health check.
for _ in {1..60}; do
  state=$(docker inspect --format '{{.State.Status}}/{{.State.Health.Status}}' "$container")
  case "$state" in
    running/healthy) break ;;
    running/starting) sleep 1 ;;
    *) echo "Unexpected container state: $state" >&2; exit 1 ;;
  esac
done
[[ "$state" == running/healthy ]] || { echo 'Health check timed out' >&2; exit 1; }

# Verify container security and Linux API behavior.
uid=$(docker exec "$container" id -u)
[[ "$uid" =~ ^[1-9][0-9]*$ ]]
base_url="http://$(docker port "$container" 8080/tcp)"
[[ $(curl -fsS --max-time 5 "$base_url/healthz") == '{"status":"ok"}' ]]
[[ $(curl -fsS --max-time 5 "$base_url/api/stats") == '{"value":42}' ]]

# Windows-only routes must not be available in the Linux image.
for route in /api/printers /api/documents/1/preview; do
  status=$(curl -sS --max-time 5 -o /dev/null -w '%{http_code}' "$base_url$route")
  if [[ "$status" != 404 ]]; then
    echo "Expected 404 for $route, received $status" >&2
    exit 1
  fi
done
