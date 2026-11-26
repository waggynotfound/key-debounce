using System;
using System.IO;
using Microsoft.Win32;

namespace KeyDebounce
{
    internal enum StartupState { Off, On, OtherCopy, Conflict }

    // The Windows entry is the source of truth. Never create one just by
    // opening the panel, and never change Windows' own Startup Apps overrides.
    internal sealed class StartupRegistration
    {
        internal const string Switch = "--startup";
        internal const string ValueName = "Key Debounce";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        readonly string subkey, executable, command;

        internal StartupRegistration(string exe) : this(exe, RunKey) { }
        internal StartupRegistration(string exe, string subkey)
        {
            this.subkey = subkey;
            executable = Path.GetFullPath(exe);
            command = "\"" + executable + "\" " + Switch;
        }

        StartupState StateOf(RegistryKey key)
        {
            object raw = key == null ? null : key.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (raw == null) return StartupState.Off;
            string stored = raw as string;
            if (stored == null || key.GetValueKind(ValueName) != RegistryValueKind.String) return StartupState.Conflict;
            if (String.Equals(stored, command, StringComparison.OrdinalIgnoreCase)) return StartupState.On;
            // Recognize a moved copy by the exact command shape. Do not overwrite
            // an unrelated startup value that happens to share our display name.
            string suffix = "\\" + Path.GetFileName(executable) + "\" " + Switch;
            return stored.StartsWith("\"", StringComparison.Ordinal) && stored.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
                && stored.IndexOf('"', 1) == stored.Length - Switch.Length - 2 ? StartupState.OtherCopy : StartupState.Conflict;
        }

        internal StartupState Read()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subkey)) return StateOf(key);
        }

        internal void SetEnabled(bool enabled)
        {
            if (enabled && command.Length > 260)
                throw new InvalidOperationException("Move Key Debounce to a shorter path before enabling sign-in startup.");
            using (RegistryKey key = enabled ? Registry.CurrentUser.CreateSubKey(subkey) : Registry.CurrentUser.OpenSubKey(subkey, true))
            {
                StartupState state = StateOf(key);
                if (state == StartupState.Conflict) throw new InvalidOperationException("Another startup entry uses the name Key Debounce. It was not changed.");
                if (enabled && state != StartupState.On) key.SetValue(ValueName, command, RegistryValueKind.String);
                else if (!enabled && state == StartupState.On) key.DeleteValue(ValueName, false);
            }
        }
    }
}
