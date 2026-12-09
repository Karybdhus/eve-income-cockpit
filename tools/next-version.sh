#!/usr/bin/env bash
# Prints the current version from Directory.Build.props and the next patch version.
set -euo pipefail
props="${1:-Directory.Build.props}"
current=$(grep -oP '(?<=<Version>)[0-9]+\.[0-9]+\.[0-9]+(?=</Version>)' "$props")
IFS=. read -r major minor patch <<< "$current"
echo "$current -> $major.$minor.$((patch + 1))"
