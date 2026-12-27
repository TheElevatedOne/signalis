#!/usr/bin/env bash
# decompile.sh [--unity] NAME|RVA...: C-like code of methods of the game ("StreamingManager::UpdateOffset", or an address
# in hex), or with --unity of functions of the engine (address or part of a name in unityplayer.sym).
#
# Needs a Ghidra project with both DLLs, imported once:
#   tools/decompile.sh --import
# and .tools/types + .claude/sym from tools/types.py (which needs Il2CppDumper output in .tools/dump).
set -euo pipefail
ROOT=$(cd "$(dirname "$0")/.." && pwd)
GHIDRA=${GHIDRA:-$(ls -d "$HOME"/workdir/modding/solar/.tools/ghidra/ghidra_*_PUBLIC | tail -1)}
dll=GameAssembly.dll types=$ROOT/.tools/types sym=$ROOT/.claude/sym/gameassembly.full.sym
[ "${1:-}" = --unity ] && { shift; dll=UnityPlayer.dll types=- sym=$ROOT/.claude/sym/unityplayer.sym; }
if [ "${1:-}" = --import ]; then
    mkdir -p "$ROOT/ghidra-project"
    exec "$GHIDRA/support/analyzeHeadless" "$ROOT/ghidra-project" Signalis -import "$ROOT/.rig/game-melon/GameAssembly.dll" "$ROOT/.rig/game-melon/UnityPlayer.dll" -noanalysis
fi
rvas=()
for want in "$@"; do
    if [[ $want =~ ^(0x)?[0-9a-fA-F]{5,8}$ ]]; then rvas+=("$want"); continue; fi
    if [ "$types" = - ]; then hits=$(grep -F -- "$want" "$sym" || true); else hits=$(awk -v w="$want" '{n=$0; sub(/^[^ ]+ \.?/, "", n)} n == w' "$sym"); fi
    [ -z "$hits" ] && { echo "// not found: $want" >&2; continue; }
    [ "$(wc -l <<< "$hits")" -gt 6 ] && { echo "// too many matches for $want:" >&2; head -6 <<< "$hits" >&2; continue; }
    while read -r a _; do rvas+=("$a"); done <<< "$hits"
done
[ ${#rvas[@]} = 0 ] && exit 1
out=$(mktemp --suffix=.c)
"$GHIDRA/support/analyzeHeadless" "$ROOT/ghidra-project" Signalis -process "$dll" -noanalysis -readOnly -scriptPath "$ROOT/tools/ghidra" \
    -postScript Decompile.java "$out" "$types" "${rvas[@]}" > "$ROOT/ghidra-project/decompile.log" 2>&1 || { tail -5 "$ROOT/ghidra-project/decompile.log" >&2; exit 1; }
# Names for what is left as an address.
python3 -I - "$out" "$sym" <<'PY'
import re, sys
names = {}
for line in open(sys.argv[2]):
    a, _, n = line.rstrip("\n").partition(" ")
    names.setdefault(int(a, 16), re.sub(r"[^A-Za-z0-9_:<>]", "_", n.lstrip(".?")[:70]))
text = open(sys.argv[1]).read()
def name(m):
    rva = int(m.group(1), 16) - 0x180000000
    return names.get(rva, "FUN_%x" % rva)
print(re.sub(r"\bFUN_(18[0-9a-f]{7})\b", name, text))
PY
rm -f "$out"
