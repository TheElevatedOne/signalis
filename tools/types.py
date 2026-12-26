#!/usr/bin/env python3
"""types.py: turns Il2CppDumper's output (.tools/dump) into what tools/decompile.sh needs: .tools/types/
gameassembly.types and .methods (classes with field offsets, methods with signatures), script.names (addresses of
classes, methods and strings in the data section) and .claude/sym/gameassembly.full.sym (every compiled method)."""
import json, os, re
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DUMP, TYPES, SYM = (os.path.join(ROOT, p) for p in (".tools/dump", ".tools/types", ".claude/sym"))
os.makedirs(TYPES, exist_ok=True); os.makedirs(SYM, exist_ok=True)

ALIAS = {"void": "System.Void", "bool": "System.Boolean", "byte": "System.Byte", "sbyte": "System.SByte",
         "short": "System.Int16", "ushort": "System.UInt16", "char": "System.Char", "int": "System.Int32",
         "uint": "System.UInt32", "long": "System.Int64", "ulong": "System.UInt64", "float": "System.Single",
         "double": "System.Double", "IntPtr": "System.IntPtr", "UIntPtr": "System.UIntPtr", "object": "System.Object",
         "string": "System.String"}
SIZE = {"System.Boolean": 1, "System.Byte": 1, "System.SByte": 1, "System.Int16": 2, "System.UInt16": 2,
        "System.Char": 2, "System.Int32": 4, "System.UInt32": 4, "System.Single": 4}

def norm(t):
    t = t.strip()
    by_ref = False
    for word in ("ref ", "out ", "in ", "params "):
        if t.startswith(word): t = t[len(word):]; by_ref = by_ref or word in ("ref ", "out ")
    arrays = ""
    while t.endswith("[]"): t = t[:-2]; arrays += "[]"
    return ALIAS.get(t, t) + arrays + ("&" if by_ref else "")

def split(s):
    out, depth, cur = [], 0, ""
    for c in s:
        if c in "<([": depth += 1
        elif c in ">)]": depth -= 1
        if c == "," and depth == 0: out.append(cur); cur = ""
        else: cur += c
    if cur.strip(): out.append(cur)
    return out

MODS = r"((?:(?:public|private|protected|internal|static|readonly|const|volatile|override|virtual|abstract|sealed|extern|unsafe|new|async) )*)"
head = re.compile(r"^(?:\w+ )*(class|struct|enum|interface) (.+?)(?: : (.+?))? // TypeDefIndex")
field = re.compile(r"^\t(?:\[[^\]]*\] )*" + MODS + r"(\S.*?) (\S+)(?: = .*)?; // 0x([0-9A-Fa-f]+)$")
method = re.compile(r"^\t" + MODS + r"(\S.*?) ([^\s(]+)\((.*)\) \{ \}$")
classes, order, methods = {}, [], []
cur, rva = None, None
for line in open(os.path.join(DUMP, "dump.cs"), encoding="utf-8"):
    line = line.rstrip("\n")
    m = head.match(line)
    if m:
        kind, name, parents = m.groups()
        name = name.replace("|", "!")       # (local functions; "|" separates the columns of the lists)
        parent = split(parents)[0].strip() if parents else ("System.ValueType" if kind != "class" else "System.Object")
        cur = {"name": name, "parent": ALIAS.get(parent, parent), "value": kind in ("struct", "enum"), "fields": []}
        if name not in classes: classes[name] = cur; order.append(cur)
        rva = None
        continue
    if cur is None: continue
    if line.startswith("\t// RVA: 0x"): rva = int(line.split()[2], 16); continue
    m = field.match(line)
    if m and "(" not in line.split(" // ")[0]:
        mods, typ, name, off = m.groups()
        typ, name = typ.replace("|", "!"), name.replace("|", "!")
        if " const " in " " + mods: continue
        cur["fields"].append([int(off, 16), " static " in " " + mods, norm(typ), name])
        continue
    m = method.match(line)
    if m and rva is not None:
        mods, ret, name, params = (g.replace("|", "!") for g in m.groups())
        ps = []
        for p in split(params):
            p = p.split(" = ")[0].strip()
            typ, _, pname = p.rpartition(" ")
            ps.append("%s %s" % (norm(typ), pname))
        if rva > 0: methods.append((rva, cur["name"], name, "S" if " static " in " " + mods else "I", norm(ret), ";".join(ps)))
    rva = None

def size(t, depth=0):
    if t in SIZE: return SIZE[t]
    k = classes.get(t)
    if k is None or not k["value"] or t.endswith("[]") or depth > 6: return 8
    return max(1, body(k, depth + 1))

def body(k, depth=0):
    # Bytes of a value type's own fields (Il2CppDumper leaves the object header out of their offsets).
    return max([off + size(t, depth) for off, static, t, _ in k["fields"] if not static] or [0])

for k in order:
    if k["value"]: k["size"] = 0x10 + body(k)
for k in order:
    if k["value"]: continue
    end, c, seen = 0x10, k, 0
    while c is not None and seen < 40:
        end = max([end] + [off + size(t) for off, static, t, _ in c["fields"] if not static])
        c = classes.get(c["parent"]); seen += 1
    k["size"] = (end + 7) & ~7

with open(os.path.join(TYPES, "gameassembly.types"), "w", encoding="latin-1", errors="replace") as f:
    for k in order:
        f.write("C %s|%s|%s%x|\n" % (k["name"], k["parent"], "V" if k["value"] else "R", k["size"]))
        for off, static, t, name in k["fields"]:
            f.write("F %x|%s|%s|%s\n" % (off + (0x10 if k["value"] and not static else 0), "S" if static else "I", t, name))
with open(os.path.join(TYPES, "gameassembly.methods"), "w", encoding="latin-1", errors="replace") as f:
    for m in methods: f.write("%x|%s|%s|%s|%s|%s\n" % m)

d = json.load(open(os.path.join(DUMP, "script.json"), encoding="utf-8"))
with open(os.path.join(TYPES, "script.names"), "w") as f:
    for m in d["ScriptMetadata"]: f.write("%x %s\n" % (m["Address"], m["Name"].replace(" ", "")))
    for m in d["ScriptMetadataMethod"]: f.write("%x %s\n" % (m["Address"], "M_" + m["Name"].replace(" ", "")))
    for s in d["ScriptString"]: f.write("%x str_%s\n" % (s["Address"], re.sub(r"[^A-Za-z0-9_]+", "_", s["Value"])[:60]))
names = {}
for m in d["ScriptMethod"]: names.setdefault(m["Address"], m["Name"].replace("$$", "::"))
with open(os.path.join(SYM, "gameassembly.full.sym"), "w") as f:
    for a in sorted(names): f.write("%x %s\n" % (a, names[a]))
print("%d classes, %d methods, %d names" % (len(order), len(methods), len(names)))
