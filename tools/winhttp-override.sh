#!/usr/bin/env bash
# winhttp-override.sh PREFIX on|off
# BepInEx starts from a winhttp.dll next to the game. Wine prefers its own winhttp unless told otherwise; this sets
# (or removes) that override in one prefix's registry, so that no Steam launch option is needed.
set -euo pipefail
prefix=${1:?prefix}; mode=${2:?on or off}
reg=$prefix/user.reg
[ -f "$reg" ] || { echo "winhttp-override: no $reg (start the game once first)" >&2; exit 1; }
for p in $(pgrep -f 'wineserver' || true); do
    if grep -qz "^WINEPREFIX=$prefix\$" "/proc/$p/environ" 2>/dev/null; then
        echo "winhttp-override: the prefix is in use, close the game first" >&2; exit 1
    fi
done
[ -f "$reg.before-radiowave" ] || cp -p "$reg" "$reg.before-radiowave"
python3 -I - "$reg" "$mode" <<'EOF'
import sys, time
path, mode = sys.argv[1:]
raw = open(path, encoding="utf-8", errors="surrogateescape", newline="").read()
nl = "\r\n" if "\r\n" in raw else "\n"
lines = raw.split(nl)
head = "[Software\\\\Wine\\\\DllOverrides]"
entry = '"winhttp"="native,builtin"'
start = next((i for i, l in enumerate(lines) if l.startswith(head)), -1)
if start >= 0:
    end = next((i for i in range(start + 1, len(lines)) if lines[i].startswith("[")), len(lines))
    keep = [l for l in lines[start + 1:end] if not l.startswith('"winhttp"=')]
    if mode == "on":
        at = 1 if keep and keep[0].startswith("#time=") else 0
        keep.insert(at, entry)
    lines[start + 1:end] = keep
elif mode == "on":
    while lines and lines[-1] == "": lines.pop()
    lines += ["", "%s %d" % (head, time.time()), entry, ""]
open(path, "w", encoding="utf-8", errors="surrogateescape", newline="").write(nl.join(lines))
print("winhttp override %s in %s" % (mode, path))
EOF
