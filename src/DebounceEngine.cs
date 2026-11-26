using System;

namespace KeyDebounce
{
    // A decision-only state machine. It sees physical key indices and times,
    // never characters, text, windows or applications. Caller serializes access.
    internal sealed class DebounceEngine
    {
        internal const int DefaultMs = 40, MinMs = 5, MaxMs = 200;
        const byte Idle = 0, Released = 1, Down = 2, Blocked = 3, FreeDown = 4, Held = 5;
        struct KeyState { internal byte Phase; internal uint Time; }
        readonly KeyState[] keys = new KeyState[1024];
        int windowMs;
        bool enabled = true;
        internal long BlockedCount { get; private set; }

        internal DebounceEngine(int ms) { WindowMs = ms; }
        internal int WindowMs
        {
            get { return windowMs; }
            set
            {
                if (value < MinMs || value > MaxMs) throw new ArgumentOutOfRangeException("value");
                windowMs = value;
            }
        }
        internal bool Enabled
        {
            get { return enabled; }
            set
            {
                if (value == enabled) return;
                enabled = value;
                // Forget old windows across a toggle. Drain any already swallowed
                // press through its release; never swallow the up of a passed down.
                for (int i = 0; i < keys.Length; ++i)
                {
                    if (keys[i].Phase == Released) keys[i].Phase = Idle;
                    else if (keys[i].Phase == Down || keys[i].Phase == Held) keys[i].Phase = FreeDown;
                }
            }
        }

        // Hardware scan codes keep left/right modifiers and the keypad distinct.
        // Rare keys without a scan code use a separate virtual-key namespace.
        internal static int KeyIndex(uint scan, uint vk, bool extended)
        {
            int offset = extended ? 256 : 0;
            if (scan > 0 && scan <= 255) return offset + (int)scan;
            if (scan == 0 && vk > 0 && vk <= 255) return 512 + offset + (int)vk;
            return -1;
        }

        // true = consume this edge; false = pass it unchanged and without delay.
        internal bool Consume(int id, bool down, uint time)
        {
            if ((uint)id >= (uint)keys.Length) return false;
            byte phase = keys[id].Phase;
            if (!down)
            {
                if (phase == Blocked || phase == Down || phase == Held || phase == FreeDown)
                {
                    keys[id].Phase = enabled && phase != FreeDown ? Released : Idle;
                    keys[id].Time = time;
                }
                return phase == Blocked;
            }
            if (phase == FreeDown || phase == Held) return false;
            // DWORD timestamps are event time (not message handling time).
            // Unsigned subtraction also works across the tick counter rollover.
            uint gap = unchecked(time - keys[id].Time);
            if (phase == Down || phase == Blocked)
            {
                // Compare to the initial make, NOT the last typematic repeat.
                // If a bouncing contact settles down and stays held, the first
                // later repeat is passed as a down, and its up must pass too.
                if (gap < windowMs)
                {
                    if (phase == Down) ++BlockedCount;
                    return true;
                }
                keys[id].Phase = enabled ? Held : FreeDown;
                return false;
            }
            if (enabled && phase == Released && gap < windowMs)
            {
                keys[id].Phase = Blocked;
                keys[id].Time = time;
                ++BlockedCount;
                return true;
            }
            keys[id].Phase = enabled ? Down : FreeDown;
            keys[id].Time = time;
            return false;
        }

    }
}
