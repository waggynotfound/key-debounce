using System;
using System.IO;

namespace KeyDebounce
{
    internal static class IntegrationTests
    {
        static int passed, failed;
        static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
        static void Case(string name, Action test)
        {
            try { test(); Console.WriteLine("PASS  " + name); ++passed; }
            catch (Exception e) { Console.WriteLine("FAIL  " + name + ": " + e.Message); ++failed; }
        }
        static int Main()
        {
            Case("Normal and system messages share the physical switch", delegate {
                var e = new DebounceEngine(40);
                Check(!KeyboardHook.FilterEvent(e,0x104,65,30,0x20,10), "first system down");
                Check(!KeyboardHook.FilterEvent(e,0x105,65,30,0xa0,30), "first system up");
                Check(KeyboardHook.FilterEvent(e,0x100,65,30,0,35), "bounce down");
                Check(KeyboardHook.FilterEvent(e,0x101,65,30,0x80,40), "bounce up");
            });
            Case("Injected/accessibility input passes without changing physical history", delegate {
                var e = new DebounceEngine(40);
                Check(!KeyboardHook.FilterEvent(e,0x100,65,30,0x10,0), "injected down");
                Check(!KeyboardHook.FilterEvent(e,0x101,65,30,0x92,2), "injected up");
                Check(!KeyboardHook.FilterEvent(e,0x100,65,30,0,3), "first hardware down");
                Check(!KeyboardHook.FilterEvent(e,0x101,65,30,0x80,4), "hardware up");
                Check(!KeyboardHook.FilterEvent(e,0x100,65,30,0x10,5), "injected bypass during debounce");
                Check(KeyboardHook.FilterEvent(e,0x100,65,30,0,6), "hardware bounce still caught");
            });
            Case("Keypad Enter and main Enter do not collide; non-key messages pass", delegate {
                var e = new DebounceEngine(40);
                Check(!KeyboardHook.FilterEvent(e,0x100,13,28,0,10), "main enter");
                Check(!KeyboardHook.FilterEvent(e,0x101,13,28,0x80,15), "main enter up");
                Check(!KeyboardHook.FilterEvent(e,0x100,13,28,1,17), "keypad enter");
                Check(!KeyboardHook.FilterEvent(e,0x999,13,28,0,18), "unknown message");
                Check(KeyboardHook.FilterEvent(e,0x100,13,28,0,19), "main enter bounce");
            });
            Case("A patterned mix of taps, holds and toggles never leaves a key down", delegate {
                var e = new DebounceEngine(40); var rng = new Random(14); uint t = 0;
                for (int i=0; i<2000; ++i)
                {
                    int id=rng.Next(4); bool appDown = !e.Consume(id,true,t);
                    if (rng.Next(7)==0) e.Enabled=!e.Enabled;
                    int repeats=rng.Next(5);
                    for (int j=0;j<repeats;j++) { t+=(uint)rng.Next(1,30); if (!e.Consume(id,true,t)) appDown=true; }
                    t+=(uint)rng.Next(1,25);
                    bool passUp=!e.Consume(id,false,t);
                    Check(appDown==passUp,"unmatched final edge in group " + i);
                    t+=(uint)rng.Next(1,45);
                }
            });
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"settings-case-" + Guid.NewGuid().ToString("N"));
            string file = Path.Combine(dir,"window-ms.txt");
            try
            {
                Case("Settings default on first launch; save, replace, and reload", delegate {
                    Check(Settings.Read(file)==40,"first launch"); Check(Settings.Write(file,65)==null,"first save");
                    Check(File.ReadAllText(file)=="65" && Settings.Read(file)==65,"reload");
                    Check(Settings.Write(file,25)==null && Settings.Read(file)==25,"replace");
                });
                Case("Corrupt or out-of-bounds settings safely revert to 40 ms", delegate {
                    foreach (string bad in new string[] { "", "0", "-1", "201", "xyz", new string('5',100) })
                    { File.WriteAllText(file,bad); Check(Settings.Read(file)==40, "bad input accepted"); }
                    File.WriteAllText(file," 75\r\n"); Check(Settings.Read(file)==75,"whitespace");
                });
                Case("An unwritable settings path returns a usable warning", delegate {
                    Check(!String.IsNullOrEmpty(Settings.Write(Path.Combine(file,"bad.txt"),60)),"missing warning");
                    Check(Settings.Read(file)==75, "previous value lost");
                });
            }
            finally { if (File.Exists(file)) File.Delete(file); if (Directory.Exists(dir)) Directory.Delete(dir); }
            Console.WriteLine("\nIntegration cases: " + passed + " passed, " + failed + " failed.");
            return failed == 0 ? 0 : 1;
        }
    }
}
