using System;
using System.IO;
using Microsoft.Win32;

namespace KeyDebounce
{
    internal static class StartupTests
    {
        static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
        static int Main()
        {
            // Not a Run key. Windows will never execute anything written by these tests.
            string key = @"Software\KeyDebounceTest-" + Guid.NewGuid().ToString("N");
            string exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "folder with spaces", "KeyDebounce.exe");
            var entry = new StartupRegistration(exe, key);
            try
            {
                Check(entry.Read() == StartupState.Off, "must default off"); entry.SetEnabled(false);
                using (var existing = Registry.CurrentUser.OpenSubKey(key)) Check(existing == null, "read/off created a key");
                Console.WriteLine("PASS  Startup is opt-in; reading and disabling create nothing");
                using (var testKey = Registry.CurrentUser.CreateSubKey(key)) testKey.SetValue("Neighbour", "unrelated");
                entry.SetEnabled(true); entry.SetEnabled(true);
                var reopened = new StartupRegistration(exe, key);
                Check(reopened.Read() == StartupState.On, "not persisted");
                using (var testKey = Registry.CurrentUser.OpenSubKey(key))
                    Check((string)testKey.GetValue(StartupRegistration.ValueName) == "\"" + exe + "\" --startup", "path not quoted or wrong launch mode");
                Console.WriteLine("PASS  Enabling is idempotent and persists the quoted tray launch command");
                var moved = new StartupRegistration(Path.Combine(Path.GetDirectoryName(exe),"new","KeyDebounce.exe"), key);
                Check(moved.Read() == StartupState.OtherCopy, "moved copy didn't notice old location");
                moved.SetEnabled(false); Check(reopened.Read() == StartupState.On, "disabled the wrong copy");
                moved.SetEnabled(true); Check(moved.Read() == StartupState.On && reopened.Read() == StartupState.OtherCopy, "didn't repoint entry");
                Console.WriteLine("PASS  Moving the exe requires an explicit click to repoint startup");
                moved.SetEnabled(false); moved.SetEnabled(false);
                Check(moved.Read() == StartupState.Off, "removal did not persist");
                using (var testKey = Registry.CurrentUser.OpenSubKey(key))
                    Check((string)testKey.GetValue("Neighbour") == "unrelated" && testKey.ValueCount == 1, "changed unrelated values");
                Console.WriteLine("PASS  Disabling removes just the app's entry");
                foreach (object foreign in new object[] { "other.exe", 123 })
                {
                    using (var testKey = Registry.CurrentUser.OpenSubKey(key,true)) testKey.SetValue(StartupRegistration.ValueName,foreign);
                    Check(moved.Read() == StartupState.Conflict, "missed conflict");
                    foreach (bool enabled in new bool[] { true,false })
                    {
                        bool refused = false;
                        try { moved.SetEnabled(enabled); } catch (InvalidOperationException) { refused = true; }
                        Check(refused, "modified existing unrelated entry");
                    }
                    using (var testKey = Registry.CurrentUser.OpenSubKey(key))
                        Check(Object.Equals(testKey.GetValue(StartupRegistration.ValueName),foreign), "conflicting value changed");
                }
                Console.WriteLine("PASS  Name conflicts are preserved, not overwritten or deleted");
                return 0;
            }
            catch (Exception ex) { Console.WriteLine("FAIL  " + ex.Message); return 1; }
            finally { Registry.CurrentUser.DeleteSubKey(key, false); } // only this run's unique, disposable key
        }
    }
}
