#!/usr/bin/env bash
# Lists each ESI scope constant and how often code outside EsiScopes.cs references it.
set -euo pipefail
root="${1:-src}"
file=$(grep -rl 'class EsiScopes' "$root" --include=*.cs | head -1)
grep -oE 'public const string [A-Za-z]+ = "esi-[^"]+"' "$file" | while read -r _ _ _ name _ scope; do
  uses=$(grep -rE "EsiScopes\.$name\b" "$root" --include=*.cs | grep -v '/obj/' | grep -vc "$file" || true)
  printf '%3d  %-28s %s\n' "$uses" "$name" "${scope//\"/}"
done | sort -n
