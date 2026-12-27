#!/usr/bin/env python3
"""xref.py NAME...: the methods of GameAssembly.dll whose code refers to a metadata global (a class: "Cheats_TypeInfo",
a string: "str_kami", a method: "M_...") or calls a method ("Interaction::setInRange"), found by scanning the code for
RIP-relative references."""
import bisect, os, struct, sys
import numpy as np
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
p = open(os.path.join(ROOT, ".rig/game-melon/GameAssembly.dll"), "rb").read()
pe = struct.unpack_from("<I", p, 0x3c)[0]; n = struct.unpack_from("<H", p, pe + 6)[0]
sec = pe + 24 + struct.unpack_from("<H", p, pe + 20)[0]
targets, where = [], []
for i in range(n):
    if p[sec + 40 * i:sec + 40 * i + 8].rstrip(b"\0") not in (b".text", b"il2cpp"): continue
    vsize, va, rsize, raw = struct.unpack_from("<IIII", p, sec + 40 * i + 8)
    code = np.frombuffer(p, dtype=np.uint8, count=min(vsize, rsize), offset=raw)
    # every position read as a little-endian int32 displacement; target = rva of the byte after it + displacement
    d = (code[:-3].astype(np.uint32) | (code[1:-2].astype(np.uint32) << 8) | (code[2:-1].astype(np.uint32) << 16) | (code[3:].astype(np.uint32) << 24)).astype(np.int32)
    at = np.arange(len(d), dtype=np.int64) + va
    targets.append(at + 4 + d); where.append(at)
target, where = np.concatenate(targets), np.concatenate(where)
globals_ = {}
for line in open(os.path.join(ROOT, ".tools/types/script.names")):
    a, _, name = line.rstrip("\n").partition(" ")
    globals_.setdefault(name, int(a, 16))
addrs, names = [], []
for line in open(os.path.join(ROOT, ".claude/sym/gameassembly.full.sym")):
    a, _, name = line.rstrip("\n").partition(" ")
    addrs.append(int(a, 16)); names.append(name)
for want in sys.argv[1:]:
    wanted = [globals_[want]] if want in globals_ else [a for a, name in zip(addrs, names) if name == want]
    if not wanted: print("// not found:", want); continue
    hits = where[np.isin(target, wanted)]
    seen = []
    for h in hits:
        i = bisect.bisect_right(addrs, int(h)) - 1
        if i >= 0 and names[i] not in seen: seen.append(names[i])
    print("## %s: %s" % (want, "  ".join(seen)))
