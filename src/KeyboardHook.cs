using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace KeyDebounce
{
    // A dedicated message thread: moving the window or writing a setting must
    // never stall keyboard input. No strings, I/O, UI calls or key history in
    // the callback. Windows removes the hook when the thread/process exits.
    internal sealed class KeyboardHook : IDisposable
    {
        readonly DebounceEngine engine;
        readonly object gate;
        readonly LowLevelProc proc;
        readonly Thread worker;
        uint threadId;
        volatile bool available;
        volatile string problem;
        bool disposed;
        internal bool Available { get { return available; } }
        internal string Problem { get { return problem; } }

        internal KeyboardHook(DebounceEngine engine, object gate)
        {
            this.engine = engine; this.gate = gate;
            proc = OnKeyboard; // root the delegate until the hook is removed
            using (var ready = new ManualResetEvent(false))
            {
                worker = new Thread(new ThreadStart(delegate { Listen(ready); }));
                worker.IsBackground = true;
                worker.Name = "Keyboard filter";
                worker.Start();
                ready.WaitOne();
            }
        }

        void Listen(ManualResetEvent ready)
        {
            IntPtr hook = IntPtr.Zero;
            bool signalled = false;
            try
            {
                threadId = GetCurrentThreadId();
                Msg msg;
                PeekMessageW(out msg, IntPtr.Zero, 0, 0, 0); // create thread queue before publishing ready
                hook = SetWindowsHookExW(13 /* WH_KEYBOARD_LL */, proc, GetModuleHandleW(null), 0);
                if (hook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
                available = true;
                signalled = true;
                ready.Set();
                for (;;)
                {
                    int result = GetMessageW(out msg, IntPtr.Zero, 0, 0);
                    if (result == 0) break;
                    if (result == -1) throw new Win32Exception(Marshal.GetLastWin32Error());
                    TranslateMessage(ref msg); DispatchMessageW(ref msg);
                }
            }
            catch (Exception e)
            {
                problem = "Windows could not run the keyboard filter. Close and reopen the app to retry. " + e.Message;
            }
            finally
            {
                available = false;
                if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
                if (!signalled) ready.Set();
            }
        }

        // WM_KEYDOWN/UP and WM_SYSKEYDOWN/UP share the same semantics here.
        internal static bool FilterEvent(DebounceEngine engine, int message, uint vk, uint scan, uint flags, uint time)
        {
            if ((flags & 0x12) != 0) return false; // injected input (including lower-integrity): leave it alone
            bool down = message == 0x100 || message == 0x104;
            if (!down && message != 0x101 && message != 0x105) return false;
            int id = DebounceEngine.KeyIndex(scan, vk, (flags & 1) != 0);
            return engine.Consume(id, down, time);
        }

        IntPtr OnKeyboard(int code, IntPtr message, IntPtr data)
        {
            if (code == 0 && data != IntPtr.Zero)
            {
                // KBDLLHOOKSTRUCT begins with four DWORDs on both 32/64-bit Windows.
                uint flags = unchecked((uint)Marshal.ReadInt32(data, 8));
                if ((flags & 0x12) == 0)
                {
                    uint vk = unchecked((uint)Marshal.ReadInt32(data, 0));
                    uint scan = unchecked((uint)Marshal.ReadInt32(data, 4));
                    uint time = unchecked((uint)Marshal.ReadInt32(data, 12));
                    lock (gate)
                        if (FilterEvent(engine, message.ToInt32(), vk, scan, flags, time)) return new IntPtr(1);
                }
            }
            return CallNextHookEx(IntPtr.Zero, code, message, data);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (worker.IsAlive)
            {
                PostThreadMessageW(threadId, 0x12 /* WM_QUIT */, UIntPtr.Zero, IntPtr.Zero);
                worker.Join(2000);
            }
            GC.KeepAlive(proc);
        }

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        delegate IntPtr LowLevelProc(int code, IntPtr message, IntPtr data);
        [StructLayout(LayoutKind.Sequential)]
        struct Msg
        {
            public IntPtr Hwnd; public uint Message; public UIntPtr WParam; public IntPtr LParam;
            public uint Time; public int X; public int Y; public uint Extra;
        }
        [DllImport("user32.dll", ExactSpelling=true, SetLastError=true)]
        static extern IntPtr SetWindowsHookExW(int id, LowLevelProc callback, IntPtr module, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr handle);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr msg, IntPtr data);
        [DllImport("user32.dll", ExactSpelling=true, SetLastError=true)] static extern int GetMessageW(out Msg msg, IntPtr hwnd, uint min, uint max);
        [DllImport("user32.dll", ExactSpelling=true)] static extern bool PeekMessageW(out Msg msg, IntPtr hwnd, uint min, uint max, uint remove);
        [DllImport("user32.dll")] static extern bool TranslateMessage(ref Msg msg);
        [DllImport("user32.dll", ExactSpelling=true)] static extern IntPtr DispatchMessageW(ref Msg msg);
        [DllImport("user32.dll", ExactSpelling=true)] static extern bool PostThreadMessageW(uint id, uint msg, UIntPtr wp, IntPtr lp);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)] static extern IntPtr GetModuleHandleW(string module);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    }
}
