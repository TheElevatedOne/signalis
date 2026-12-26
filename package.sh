#!/usr/bin/env bash
# Builds a Thunderstore-ready zip of one version of the mod:
#   <OUTPUT_DIR>/<NAMESPACE>-<package name>-<VERSION>.zip
# containing manifest.json, icon.png, README.md (from thunderstore/<loader>/README.md), CHANGELOG.md and the DLL:
#   melonloader   Mods/Radiowave.dll      (a mod manager puts it into the profile's Mods folder)
#   bepinex       plugins/Radiowave.dll   (goes to BepInEx/plugins/<NAMESPACE>-<NAME>/ by hand)
#
# Usage: ./package.sh melonloader|bepinex [path/to/Radiowave.dll]
set -euo pipefail

cd "$(dirname "$0")"
source ./thunderstore.conf

die() {
  echo "package.sh: $*" >&2
  exit 1
}

case ${1:-} in
  melonloader) PACKAGE=$MELONLOADER_NAME DESCRIPTION=$MELONLOADER_DESCRIPTION DEPENDENCIES=$MELONLOADER_DEPENDENCIES BUILD=MelonLoader FOLDER=Mods ;;
  bepinex) PACKAGE=$BEPINEX_NAME DESCRIPTION=$BEPINEX_DESCRIPTION DEPENDENCIES=$BEPINEX_DEPENDENCIES BUILD=BepInEx FOLDER=plugins ;;
  *) die "usage: ./package.sh melonloader|bepinex [path/to/$NAME.dll]" ;;
esac
LOADER=$1
DLL=${2:-bin/$BUILD/Release/$NAME.dll}
PAGE=thunderstore/$LOADER/README.md

[[ -f "$DLL" ]] || die "DLL not found at '$DLL' (run 'make build-$LOADER' first)"
[[ -f "$PAGE" ]] || die "$PAGE is missing"
[[ -f CHANGELOG.md ]] || die "CHANGELOG.md is missing"
[[ -f icon.png ]] || die "icon.png is missing"

[[ "$PACKAGE" =~ ^[A-Za-z0-9_]+$ ]] || die "the package name may only contain letters, digits and underscores"
[[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || die "VERSION must be Major.Minor.Patch"
((${#DESCRIPTION} <= 250)) || die "the description of $PACKAGE is longer than 250 characters (${#DESCRIPTION})"

# Thunderstore requires a 256x256 PNG icon. Read the size from the PNG IHDR chunk.
[[ "$(head -c 8 icon.png | od -An -tx1 | tr -d ' \n')" == "89504e470d0a1a0a" ]] || die "icon.png is not a PNG"
size=$(od -An -tu1 -j16 -N8 icon.png | awk '{print $1*16777216+$2*65536+$3*256+$4 "x" $5*16777216+$6*65536+$7*256+$8}')
[[ "$size" == "256x256" ]] || die "icon.png must be 256x256 (is $size)"

# Keep the mod's version and the changelog in sync with the package version.
src_version=$(grep -oP 'const string Version\s*=\s*"\K[^"]+' src/Common/Info.cs)
[[ "$src_version" == "$VERSION" ]] || die "Version in src/Common/Info.cs ($src_version) != VERSION in thunderstore.conf ($VERSION)"
log_version=$(grep -m1 -oP '^## \K[0-9]+\.[0-9]+\.[0-9]+' CHANGELOG.md || true)
[[ "$log_version" == "$VERSION" ]] || die "top CHANGELOG.md entry (${log_version:-none}) != VERSION in thunderstore.conf ($VERSION)"

# The DLL must be the version it is packaged as: each one only loads in its own loader.
marker=MelonInfoAttribute
[[ $LOADER == bepinex ]] && marker=BepInPlugin
grep -q -a "$marker" "$DLL" || die "'$DLL' is not the $BUILD version of the mod"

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
  "name": "$(json_escape "$PACKAGE")",
  "version_number": "$VERSION",
  "website_url": "$(json_escape "$WEBSITE_URL")",
  "description": "$(json_escape "$DESCRIPTION")",
  "dependencies": [$deps_json]
}
JSON

cp icon.png CHANGELOG.md "$staging/"
cp "$PAGE" "$staging/README.md"
mkdir -p "$staging/$FOLDER"
cp "$DLL" "$staging/$FOLDER/"

mkdir -p "$OUTPUT_DIR"
out="$(realpath "$OUTPUT_DIR")/${NAMESPACE}-${PACKAGE}-${VERSION}.zip"
rm -f "$out"
(cd "$staging" && zip -q -X -r "$out" manifest.json icon.png README.md CHANGELOG.md "$FOLDER")

echo "Created $out"
unzip -l "$out"
