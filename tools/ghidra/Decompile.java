// Decompiles methods of GameAssembly.dll (or functions of UnityPlayer.dll) by address, without analysing the whole
// program first. Methods get their real signatures and classes their fields, from the probe's type dump and
// Il2CppDumper's list of metadata addresses.
// Arguments: output file, directory with gameassembly.types / .methods / script.names (or "-"), then RVAs (hex).
import java.io.*;
import java.util.*;

import ghidra.app.cmd.disassemble.DisassembleCommand;
import ghidra.app.cmd.function.CreateFunctionCmd;
import ghidra.app.decompiler.*;
import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.data.*;
import ghidra.program.model.listing.*;
import ghidra.program.model.symbol.*;

public class Decompile extends GhidraScript {
    static class Field { int offset; boolean isStatic; String type, name; }
    static class Klass { String name, parent; boolean value; int size; List<Field> fields = new ArrayList<>(); Structure struct, statics; }
    static class Method { long rva; String klass, name, ret; boolean isStatic; List<String[]> params = new ArrayList<>(); }

    // Pointers need their size spelled out: without a program they are 4 bytes long.
    static final DataType VOIDP = new PointerDataType(VoidDataType.dataType, 8);

    final Map<String, Klass> classes = new HashMap<>();
    final Map<Long, Method> methods = new HashMap<>();
    final Set<Long> named = new HashSet<>();
    CategoryPath cat = new CategoryPath("/game");

    void load(String dir) throws IOException {
        Klass k = null;
        for (String line : read(dir + "/gameassembly.types")) {
            String[] p = line.substring(2).split("\\|", -1);
            if (line.startsWith("C ")) {
                k = new Klass(); k.name = p[0]; k.parent = p[1]; k.value = p[2].startsWith("V"); k.size = Integer.parseInt(p[2].substring(1), 16);
                if (!classes.containsKey(k.name)) classes.put(k.name, k);
            } else {
                Field f = new Field(); f.offset = (int) Long.parseLong(p[0], 16); f.isStatic = p[1].equals("S"); f.type = p[2]; f.name = p[3];
                k.fields.add(f);
            }
        }
        for (String line : read(dir + "/gameassembly.methods")) {
            String[] p = line.split("\\|", -1);
            Method m = new Method(); m.rva = Long.parseLong(p[0], 16); m.klass = p[1]; m.name = p[2]; m.isStatic = p[3].equals("S"); m.ret = p[4];
            if (!p[5].isEmpty()) for (String a : p[5].split(";")) { int s = a.lastIndexOf(' '); if (s < 0) { a = a + " p" + m.params.size(); s = a.lastIndexOf(' '); } m.params.add(new String[] { a.substring(0, s), a.substring(s + 1) }); }
            methods.putIfAbsent(m.rva, m);
        }
    }

    static List<String> read(String path) throws IOException { return java.nio.file.Files.readAllLines(java.nio.file.Paths.get(path), java.nio.charset.StandardCharsets.ISO_8859_1); }

    static String clean(String s) { return s.replaceAll("[^A-Za-z0-9_]", "_"); }

    static DataType primitive(String t) {
        switch (t) {
            case "System.Void": return VoidDataType.dataType;
            case "System.Boolean": return BooleanDataType.dataType;
            case "System.Byte": return ByteDataType.dataType;
            case "System.SByte": return SignedByteDataType.dataType;
            case "System.Int16": return ShortDataType.dataType;
            case "System.UInt16": case "System.Char": return UnsignedShortDataType.dataType;
            case "System.Int32": return IntegerDataType.dataType;
            case "System.UInt32": return UnsignedIntegerDataType.dataType;
            case "System.Int64": return LongLongDataType.dataType;
            case "System.UInt64": return UnsignedLongLongDataType.dataType;
            case "System.Single": return FloatDataType.dataType;
            case "System.Double": return DoubleDataType.dataType;
            case "System.IntPtr": case "System.UIntPtr": return VOIDP;
        }
        return null;
    }

    // A field or parameter of this type as the compiled code sees it.
    DataType typeOf(String t, int depth) {
        DataType p = primitive(t);
        if (p != null) return p;
        if (t.endsWith("&") || t.endsWith("*")) return new PointerDataType(typeOf(t.substring(0, t.length() - 1), depth), 8);
        if (t.endsWith("[]")) return new PointerDataType(array(t.substring(0, t.length() - 2), depth), 8);
        Klass k = classes.get(t);
        if (k == null) return VOIDP;
        if (k.value) {
            if (k.fields.stream().anyMatch(f -> f.name.equals("value__"))) return IntegerDataType.dataType;
            return struct(k, depth);
        }
        return new PointerDataType(struct(k, depth), 8);
    }

    DataType array(String element, int depth) {
        String name = clean(element) + "_array";
        DataType known = currentProgram.getDataTypeManager().getDataType(cat, name);
        if (known != null) return known;
        StructureDataType s = new StructureDataType(cat, name, 0x20);
        s.replaceAtOffset(0x18, IntegerDataType.dataType, 4, "Length", null);
        DataType e = typeOf(element, depth + 1);
        if (e.getLength() > 0) s.add(new ArrayDataType(e, 4, e.getLength()), "items", null);
        return s;
    }

    Structure struct(Klass k, int depth) {
        if (k.struct != null) return k.struct;
        int header = k.value ? 0x10 : 0;     // offsets of value types count the header they don't have when embedded
        int size = Math.max(1, k.size - header);
        StructureDataType s = new StructureDataType(cat, clean(k.name), size);
        k.struct = s;
        if (depth > 3) { k.struct = null; return s; }
        for (Klass c = k; c != null && !c.name.equals("System.Object"); c = classes.get(c.parent)) {
            for (Field f : c.fields) {
                if (f.isStatic) continue;
                int at = f.offset - header;
                DataType t = typeOf(f.type, depth + 1);
                if (at < 0 || t.getLength() <= 0 || at + t.getLength() > size) continue;
                try { s.replaceAtOffset(at, t, t.getLength(), clean(f.name), null); } catch (Exception e) { }
            }
            if (k.value) break;
        }
        return s;
    }

    // Large structs are returned through a hidden first parameter and passed by pointer.
    boolean byPointer(DataType t) { int n = t.getLength(); return t instanceof Structure && n != 1 && n != 2 && n != 4 && n != 8; }

    void name(Method m, Function f) {
        if (!named.add(m.rva)) return;
        try {
            List<Parameter> ps = new ArrayList<>();
            DataType ret = typeOf(m.ret, 0);
            if (byPointer(ret)) { ps.add(new ParameterImpl("result", new PointerDataType(ret, 8), currentProgram)); ret = new PointerDataType(ret, 8); }
            if (!m.isStatic) {
                Klass k = classes.get(m.klass);
                ps.add(new ParameterImpl("self", k == null ? VOIDP : new PointerDataType(struct(k, 0), 8), currentProgram));
            }
            for (String[] a : m.params) {
                DataType t = typeOf(a[0], 0);
                if (byPointer(t)) t = new PointerDataType(t, 8);
                String n = clean(a[1]);
                for (Parameter q : ps) if (q.getName().equals(n)) n += "_";
                ps.add(new ParameterImpl(n, t, currentProgram));
            }
            ps.add(new ParameterImpl("method", VOIDP, currentProgram));
            f.setCallingConvention("__fastcall");
            f.replaceParameters(ps, Function.FunctionUpdateType.DYNAMIC_STORAGE_ALL_PARAMS, true, SourceType.USER_DEFINED);
            f.setReturnType(ret, SourceType.USER_DEFINED);
            f.setName(clean(m.klass) + "$$" + clean(m.name), SourceType.USER_DEFINED);
        } catch (Exception e) { println("name " + m.klass + "." + m.name + ": " + e.getMessage()); }
    }

    Function function(Address a) throws Exception {
        Function f = getFunctionAt(a);
        if (f != null) return f;
        new DisassembleCommand(a, null, true).applyTo(currentProgram, monitor);
        new CreateFunctionCmd(a).applyTo(currentProgram, monitor);
        return getFunctionAt(a);
    }

    @Override
    public void run() throws Exception {
        String[] args = getScriptArgs();
        long base = currentProgram.getImageBase().getOffset();
        boolean typed = !args[1].equals("-");
        if (typed) {
            load(args[1]);
            // Addresses of classes, methods and strings the code refers to.
            File names = new File(args[1] + "/script.names");
            if (names.exists() && currentProgram.getOptions("game").getString("names", "").isEmpty()) {
                for (String line : read(names.getPath())) {
                    int s = line.indexOf(' ');
                    try { createLabel(toAddr(base + Long.parseLong(line.substring(0, s), 16)), clean(line.substring(s + 1)), true, SourceType.USER_DEFINED); } catch (Exception e) { }
                }
                currentProgram.getOptions("game").setString("names", "done");
            }
        }
        DecompInterface decompiler = new DecompInterface();
        DecompileOptions options = new DecompileOptions(); options.setMaxPayloadMBytes(400); options.setMaxInstructions(1000000);
        decompiler.setOptions(options);
        decompiler.openProgram(currentProgram);
        try (PrintWriter out = new PrintWriter(args[0])) {
            for (int i = 2; i < args.length; i++) {
                long rva = Long.parseLong(args[i].replace("0x", ""), 16);
                Function f = function(toAddr(base + rva));
                if (f == null) { out.println("// no function at " + args[i]); continue; }
                Method m = methods.get(rva);
                if (m != null) name(m, f);
                // The functions it calls, so that arguments and results get their types.
                for (Function c : f.getCalledFunctions(monitor)) {
                    Method cm = methods.get(c.getEntryPoint().getOffset() - base);
                    if (cm != null) name(cm, c);
                }
                decompiler.flushCache();
                DecompileResults r = decompiler.decompileFunction(f, 900, monitor);
                out.println("// ---- rva 0x" + Long.toHexString(rva) + (m != null ? "  " + m.klass + "::" + m.name : ""));
                out.println(r.decompileCompleted() ? r.getDecompiledFunction().getC() : "// failed: " + r.getErrorMessage());
            }
        }
    }
}
