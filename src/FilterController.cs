using System;
using System.Globalization;
using System.IO;
using System.Security;

namespace KeyDebounce
{
    internal static class Settings
    {
        internal static int Read(string path)
        {
            try
            {
                var info = new FileInfo(path);
                int ms;
                if (info.Exists && info.Length <= 32 && Int32.TryParse(File.ReadAllText(path).Trim(),
                    NumberStyles.None, CultureInfo.InvariantCulture, out ms) && ms >= DebounceEngine.MinMs && ms <= DebounceEngine.MaxMs)
                    return ms;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            return DebounceEngine.DefaultMs;
        }

        // Use a sibling temp file; only the threshold is ever written. A failed
        // save leaves the previous file intact and the new in-memory value active.
        internal static string Write(string path, int ms)
        {
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(tmp, ms.ToString(CultureInfo.InvariantCulture));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
                return null;
            }
            catch (IOException) { return "The settings file could not be written. This value still works for this session."; }
            catch (UnauthorizedAccessException) { return "No write access to the settings folder. This value still works for this session."; }
            catch (SecurityException) { return "Windows denied write access. This value still works for this session."; }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); }
                catch (IOException) { } catch (UnauthorizedAccessException) { } catch (SecurityException) { }
            }
        }
    }

    internal sealed class FilterController : IDisposable
    {
        readonly object gate = new object();
        readonly DebounceEngine engine;
        readonly KeyboardHook hook;
        readonly string path;
        internal FilterController(string settingsPath)
        {
            path = settingsPath;
            engine = new DebounceEngine(Settings.Read(path));
            hook = new KeyboardHook(engine, gate);
        }
        internal bool Available { get { return hook.Available; } }
        internal string Problem { get { return hook.Problem; } }
        internal string SaveWarning { get; private set; }
        internal bool Enabled
        {
            get { lock (gate) return engine.Enabled; }
            set { lock (gate) engine.Enabled = value; }
        }
        internal int WindowMs
        {
            get { lock (gate) return engine.WindowMs; }
            set
            {
                lock (gate) engine.WindowMs = value;
                SaveWarning = Settings.Write(path, value);
            }
        }
        internal long BlockedCount { get { lock (gate) return engine.BlockedCount; } }
        public void Dispose() { hook.Dispose(); }
    }
}
