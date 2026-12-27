#!/usr/bin/env bash
# wine-dll-override.sh PREFIX DLL on|off
# A mod loader starts from a DLL next to the game (MelonLoader: version.dll; BepInEx: winhttp.dll). Wine prefers its own
# copy of such a DLL unless told otherwise; this sets (or removes) that override in one prefix's registry, so that no
# Steam launch option is needed. The registry as it was before the first change stays beside it as a backup.
set -euo pipefail
prefix=${1:?prefix}; dll=${2:?dll name without .dll}; mode=${3:?on or off}
[[ "$dll" =~ ^[A-Za-z0-9_]+$ ]] || { echo "wine-dll-override: bad DLL name '$dll'" >&2; exit 1; }
[ "$mode" = on ] || [ "$mode" = off ] || { echo "wine-dll-override: on or off, not '$mode'" >&2; exit 1; }
reg=$prefix/user.reg
[ -f "$reg" ] || { echo "wine-dll-override: no $reg (start the game once first)" >&2; exit 1; }
for p in $(pgrep -f 'wineserver' || true); do
    if grep -qz "^WINEPREFIX=$prefix\$" "/proc/$p/environ" 2>/dev/null; then
        echo "wine-dll-override: the prefix is in use, close the game first" >&2; exit 1
    fi
done
[ -f "$reg.before-radiowave" ] || [ -f "$reg.before-mods" ] || cp -p "$reg" "$reg.before-mods"
python3 -I - "$reg" "$dll" "$mode" <<'EOF'
import sys, time
path, dll, mode = sys.argv[1:]
raw = open(path, encoding="utf-8", errors="surrogateescape", newline="").read()
nl = "\r\n" if "\r\n" in raw else "\n"
lines = raw.split(nl)
head = "[Software\\\\Wine\\\\DllOverrides]"
entry = '"%s"="native,builtin"' % dll
start = next((i for i, l in enumerate(lines) if l.startswith(head)), -1)
if start >= 0:
    end = next((i for i in range(start + 1, len(lines)) if lines[i].startswith("[")), len(lines))
    keep = [l for l in lines[start + 1:end] if not l.lower().startswith('"%s"=' % dll.lower())]
    if mode == "on":
        at = 1 if keep and keep[0].startswith("#time=") else 0
        keep.insert(at, entry)
    lines[start + 1:end] = keep
elif mode == "on":
    while lines and lines[-1] == "": lines.pop()
    lines += ["", "%s %d" % (head, time.time()), entry, ""]
open(path, "w", encoding="utf-8", errors="surrogateescape", newline="").write(nl.join(lines))
print("%s override %s in %s" % (dll, mode, path))
EOF
