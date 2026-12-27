using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MenuModule
{
    // Development only: Mode in [MenuModule_Test] names a script that runs after the game has started. It writes PASS /
    // FAIL lines to UserData/menumoduletest/results.txt; lines that start with "@x " are xdotool arguments and "@shot
    // NAME" asks for a screenshot (tools/rig.sh does both), so a test uses the real keyboard and mouse.
    internal static class SelfTest
    {
        public static string Folder { get; private set; }

        private static IEnumerator<float> run;
        private static float waitUntil;
        private static string path;
        private static bool done;

        public static void Update()
        {
            if (done) return;
            string mode = MenuModuleMod.TestMode.Value;
            if (string.IsNullOrEmpty(mode)) { done = true; return; }
            if (run == null)
            {
                Folder = Path.Combine(MelonLoader.MelonUtils.UserDataDirectory, "menumoduletest");
                Directory.CreateDirectory(Folder);
                path = Path.Combine(Folder, "results.txt");
                File.WriteAllText(path, "");
                run = mode == "probe" ? Probe.Script() : mode == "look" ? MenuTest.Look() : mode == "all" ? MenuTest.All() : null;
                if (run == null) { Log($"FAIL script: no test called '{mode}'"); Finish(); return; }
            }
            if (Time.unscaledTime < waitUntil) return;
            try
            {
                if (run.MoveNext()) waitUntil = Time.unscaledTime + run.Current;
                else Finish();
            }
            catch (Exception e) { Log("FAIL script: " + e); Finish(); }
        }

        private static void Finish() { done = true; Log("DONE"); }

        public static void Log(string line)
        {
            File.AppendAllText(path, line + "\r\n");
            if (!line.StartsWith("@")) MenuModuleMod.Log.Msg("test: " + line);
        }

        public static void Check(string name, bool ok, string detail) => Log($"{(ok ? "PASS" : "FAIL")} {name}: {detail}");
    }
}
