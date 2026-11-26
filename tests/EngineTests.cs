using System;

namespace KeyDebounce
{
    // Run using .\test.ps1. Deterministic event traces, never real keystrokes.
    internal static class EngineTests
    {
        static int passed, failed;
        const int A = 30, B = 48;
        static void Check(bool condition, string why)
        { if (!condition) throw new Exception(why); }
        static void Case(string name, Action<DebounceEngine> test)
        {
            try { test(new DebounceEngine(40)); Console.WriteLine("PASS  " + name); ++passed; }
            catch (Exception ex) { Console.WriteLine("FAIL  " + name + ": " + ex.Message); ++failed; }
        }
        static void Edge(DebounceEngine e, int id, bool down, uint t, bool block)
        {
            bool result = e.Consume(id, down, t);
            Check(result == block, String.Format("{0} at {1} ms: expected {2}",
                down ? "press" : "release", t, block ? "block" : "pass"));
        }
        public static int Main()
        {
            Case("First tap immediate; chatter down+up swallowed together", delegate(DebounceEngine e) {
                Edge(e,A,true,0,false); Edge(e,A,false,80,false); Edge(e,A,true,82,true); Edge(e,A,false,84,true);
                Check(e.BlockedCount == 1, "a pair counts once");
            });
            Case("Separate keys and overlapping key presses stay independent", delegate(DebounceEngine e) {
                Edge(e,A,true,1,false); Edge(e,B,true,2,false); Edge(e,A,false,3,false);
                Edge(e,A,true,5,true); Edge(e,B,false,6,false); Edge(e,A,false,7,true);
            });
            Case("Cutoff is strict; quiet for exactly the window permits a new tap", delegate(DebounceEngine e) {
                Edge(e,A,true,0,false); Edge(e,A,false,10,false); Edge(e,A,true,49,true);
                Edge(e,A,false,52,true); Edge(e,A,true,92,false); Edge(e,A,false,100,false);
            });
            Case("Repeated bounce extends until the switch is quiet", delegate(DebounceEngine e) {
                Edge(e,A,true,120,false); Edge(e,A,false,121,false);
                for (uint t=130; t<=220; t+=30) { Edge(e,A,true,t,true); Edge(e,A,false,t+2,true); }
                Edge(e,A,true,263,false); Check(e.BlockedCount == 4, "wrong blocked count");
            });
            Case("Down-only chatter filtered without dropping the release", delegate(DebounceEngine e) {
                Edge(e,A,true,50,false); Edge(e,A,true,51,true); Edge(e,A,true,55,true); Edge(e,A,false,61,false);
            });
            Case("Held Backspace repeats at normal speed, including after a bounce", delegate(DebounceEngine e) {
                Edge(e,A,true,5,false); Edge(e,A,true,505,false); Edge(e,A,true,535,false); Edge(e,A,true,550,false);
                Edge(e,A,false,603,false); Edge(e,A,true,606,true); Edge(e,A,false,610,true);
            });
            Case("A bounced make that becomes a hold recovers on real autorepeat", delegate(DebounceEngine e) {
                Edge(e,A,true,0,false); Edge(e,A,false,3,false); Edge(e,A,true,6,true); Edge(e,A,true,9,true);
                Edge(e,A,true,506,false); Edge(e,A,true,526,false); Edge(e,A,false,555,false);
                Check(e.BlockedCount == 1, "one suppressed press, not each event in the burst");
            });
            Case("Pause/resume doesn't suppress an ordinary held key's release", delegate(DebounceEngine e) {
                Edge(e,A,true,10,false); e.Enabled=false; e.Enabled=true;
                Edge(e,A,true,13,false); Edge(e,A,false,14,false); Edge(e,A,true,15,false);
            });
            Case("Pausing drains a swallowed down; unrelated keys pass", delegate(DebounceEngine e) {
                Edge(e,A,true,1,false); Edge(e,A,false,3,false); Edge(e,A,true,4,true);
                e.Enabled=false; Edge(e,B,true,5,false); Edge(e,B,false,6,false); Edge(e,A,false,8,true);
                Edge(e,A,true,9,false); Edge(e,A,false,10,false); e.Enabled=true; Edge(e,A,true,12,false);
            });
            Case("Pausing clears release windows and preserves a key pressed while paused", delegate(DebounceEngine e) {
                Edge(e,A,true,1,false); Edge(e,A,false,2,false); e.Enabled=false; e.Enabled=true; Edge(e,A,true,3,false);
                e.Enabled=false; Edge(e,B,true,5,false); e.Enabled=true; Edge(e,B,true,6,false); Edge(e,B,false,7,false);
            });
            Case("Unknown release and unsupported scan codes pass through", delegate(DebounceEngine e) {
                Edge(e,A,false,1,false); Edge(e,A,true,2,false); Edge(e,-1,true,3,false); Edge(e,1500,false,4,false);
            });
            Case("Right/left, extended and scan-less identities are separate", delegate(DebounceEngine e) {
                Check(DebounceEngine.KeyIndex(28,13,false) != DebounceEngine.KeyIndex(28,13,true), "keypad enter");
                Check(DebounceEngine.KeyIndex(0,28,false) != DebounceEngine.KeyIndex(28,13,false), "virtual fallback");
                Check(DebounceEngine.KeyIndex(30,65,false) == DebounceEngine.KeyIndex(30,81,false), "layout independence");
                Check(DebounceEngine.KeyIndex(0,0,true)<0 && DebounceEngine.KeyIndex(300,4,false)<0, "invalid identities");
            });
            Case("Elapsed time across native 32-bit event timestamp wraparound", delegate(DebounceEngine e) {
                Edge(e,A,true,0xfffffff0U,false); Edge(e,A,false,0xfffffffeU,false); Edge(e,A,true,3,true);
                Edge(e,A,false,9,true); Edge(e,A,true,50,false);
            });
            Case("New threshold applies immediately; values stay bounded", delegate(DebounceEngine e) {
                Edge(e,A,true,0,false); Edge(e,A,false,5,false); e.WindowMs=100; Edge(e,A,true,75,true); Edge(e,A,false,77,true);
                e.WindowMs=5; Edge(e,A,true,83,false);
                bool threw=false; try { e.WindowMs=1000; } catch (ArgumentOutOfRangeException) { threw=true; }
                Check(threw && e.WindowMs == 5, "out-of-range threshold");
            });
            Console.WriteLine("\nEngine cases: " + passed + " passed, " + failed + " failed.");
            return failed == 0 ? 0 : 1;
        }
    }
}
