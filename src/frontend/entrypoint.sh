#!/bin/sh
set -eu

TOKEN="__VITE_API_URL__"
TARGET="/usr/share/nginx/html/index.html"

VITE_API_URL_VALUE="${VITE_API_URL:-}"

# Replace the placeholder token in the built index.html at container startup.
# Use a non-slash delimiter to reduce escaping needs.
ESCAPED=$(printf '%s' "$VITE_API_URL_VALUE" | sed -e 's/[&]/\\&/g')

if [ -f "$TARGET" ]; then
  sed -i "s|$TOKEN|$ESCAPED|g" "$TARGET"
fi

exec nginx -g 'daemon off;'
