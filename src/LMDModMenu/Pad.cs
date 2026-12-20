using System.Runtime.InteropServices;

namespace LMDModMenu;

/// <summary>The pad's View button, read straight from XInput. In Options, Rewired's cancel action is B, Menu and View alike, so it can't tell View apart.</summary>
internal static class Pad
{
    private const ushort Back = 0x0020;

    private static bool _was;
    private static bool _unavailable;

    [StructLayout(LayoutKind.Sequential)]
    private struct State
    {
        public uint PacketNumber;
        public ushort Buttons;
        public byte LeftTrigger;
        public byte RightTrigger;
        public short ThumbLX;
        public short ThumbLY;
        public short ThumbRX;
        public short ThumbRY;
    }

    [DllImport("xinput1_4.dll")]
    private static extern uint XInputGetState(uint userIndex, out State state);

    private static int _pads;
    private static uint _probe;
    private static float _nextProbe;

    // XInputGetState on an empty slot costs about 0.05 ms, which adds up across mods at 240 fps. Pads that answered are read every
    // frame, and empty slots are tried one at a time every 0.25 s, so a new pad shows up within a second.
    private static bool Read(uint slot, out State state)
    {
        var bit = 1 << (int)slot;
        var probe = false;
        if (slot == _probe && UnityEngine.Time.unscaledTime >= _nextProbe)
        {
            probe = true;
            _probe = (_probe + 1) & 3;
            _nextProbe = UnityEngine.Time.unscaledTime + 0.25f;
        }

        if ((_pads & bit) == 0 && !probe)
        {
            state = default;
            return false;
        }

        if (XInputGetState(slot, out state) == 0)
        {
            _pads |= bit;
            return true;
        }

        _pads &= ~bit;
        return false;
    }

    public static bool BackPressed { get; private set; }

    public static void Poll()
    {
        var held = false;
        if (!_unavailable)
        {
            try
            {
                for (uint i = 0; i < 4; i++)
                {
                    held |= Read(i, out var state) && (state.Buttons & Back) != 0;
                }
            }
            catch (Exception)
            {
                // No XInput on this PC. The keyboard's Delete still works.
                _unavailable = true;
            }
        }

        BackPressed = held && !_was;
        _was = held;
    }
}
