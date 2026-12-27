#!/usr/bin/env bash
# Builds the Thunderstore zip of one mod of this repo:
#   <mod>/<OUTPUT_DIR>/<NAMESPACE>-<NAME>-<VERSION>.zip
# with manifest.json, icon.png, README.md (the mod's README_MOD.md), CHANGELOG.md and Mods/<NAME>.dll, which is the
# layout a mod manager installs for MelonLoader.
#
# Usage: tools/package.sh <mod directory> [path/to/<NAME>.dll]      (each mod's "make package" calls it)
set -euo pipefail

die() {
  echo "package.sh: $*" >&2
  exit 1
}

[[ $# -ge 1 && -f "$1/thunderstore.conf" ]] || die "usage: tools/package.sh <mod directory> [path/to/the.dll]"
dll_arg=${2:-}
[[ -z "$dll_arg" || "$dll_arg" == /* ]] || dll_arg="$PWD/$dll_arg"
cd "$1"
source ./thunderstore.conf

DLL=${dll_arg:-bin/Release/$NAME.dll}
INFO=src/$NAME/Info.cs

[[ -f "$DLL" ]] || die "DLL not found at '$DLL' (run 'make build' first)"
[[ -f README_MOD.md ]] || die "README_MOD.md is missing"
[[ -f CHANGELOG.md ]] || die "CHANGELOG.md is missing"
[[ -f icon.png ]] || die "icon.png is missing"

[[ "$NAME" =~ ^[A-Za-z0-9_]+$ ]] || die "NAME may only contain letters, digits and underscores"
[[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || die "VERSION must be Major.Minor.Patch"
((${#DESCRIPTION} <= 250)) || die "DESCRIPTION is longer than 250 characters (${#DESCRIPTION})"

# Thunderstore requires a 256x256 PNG icon. Read the size from the PNG IHDR chunk.
[[ "$(head -c 8 icon.png | od -An -tx1 | tr -d ' \n')" == "89504e470d0a1a0a" ]] || die "icon.png is not a PNG"
size=$(od -An -tu1 -j16 -N8 icon.png | awk '{print $1*16777216+$2*65536+$3*256+$4 "x" $5*16777216+$6*65536+$7*256+$8}')
[[ "$size" == "256x256" ]] || die "icon.png must be 256x256 (is $size)"

# Keep the mod's version and the changelog in sync with the package version.
src_version=$(grep -oP 'const string Version\s*=\s*"\K[^"]+' "$INFO")
[[ "$src_version" == "$VERSION" ]] || die "Version in $INFO ($src_version) != VERSION in thunderstore.conf ($VERSION)"
log_version=$(grep -m1 -oP '^## \K[0-9]+\.[0-9]+\.[0-9]+' CHANGELOG.md || true)
[[ "$log_version" == "$VERSION" ]] || die "top CHANGELOG.md entry (${log_version:-none}) != VERSION in thunderstore.conf ($VERSION)"

grep -q -a MelonInfoAttribute "$DLL" || die "'$DLL' is not a MelonLoader mod"

json_escape() {
  local s=${1//\\/\\\\}
  s=${s//\"/\\\"}
  printf '%s' "$s"
}

deps_json=""
for dep in $DEPENDENCIES; do
  [[ "$dep" =~ ^[A-Za-z0-9_]+-[A-Za-z0-9_]+-[0-9]+\.[0-9]+\.[0-9]+$ ]] || die "bad dependency string '$dep'"
  deps_json+="${deps_json:+, }\"$dep\""
done

staging=$(mktemp -d)
trap 'rm -rf "$staging"' EXIT

cat >"$staging/manifest.json" <<JSON
{
  "name": "$(json_escape "$NAME")",
  "version_number": "$VERSION",
  "website_url": "$(json_escape "$WEBSITE_URL")",
  "description": "$(json_escape "$DESCRIPTION")",
  "dependencies": [$deps_json]
}
JSON

cp icon.png CHANGELOG.md "$staging/"
cp README_MOD.md "$staging/README.md"
mkdir -p "$staging/Mods"
cp "$DLL" "$staging/Mods/"

mkdir -p "$OUTPUT_DIR"
out="$(realpath "$OUTPUT_DIR")/${NAMESPACE}-${NAME}-${VERSION}.zip"
rm -f "$out"
(cd "$staging" && zip -q -X -r "$out" manifest.json icon.png README.md CHANGELOG.md Mods)

echo "Created $out"
unzip -l "$out"
