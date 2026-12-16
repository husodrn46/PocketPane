namespace PocketPane.Input;

// Windows Set 1 make codes to USB keyboard usages. The phone applies its
// hardware layout, including the Turkish Q keys on the US punctuation positions.
internal static class PhysicalKeys
{
    public static byte Usage(int scan, bool extended) => (byte)(extended ? scan switch
    {
        0x48 => 82, 0x50 => 81, 0x4b => 80, 0x4d => 79, 0x53 => 76,
        0x47 => 74, 0x4f => 77, 0x49 => 75, 0x51 => 78, 0x1c => 88, _ => 0
    } : scan switch
    {
        >= 2 and <= 11 => (byte)(scan + 28),
        >= 16 and <= 25 => Letter("qwertyuiop"[scan - 16]),
        >= 30 and <= 38 => Letter("asdfghjkl"[scan - 30]),
        >= 44 and <= 50 => Letter("zxcvbnm"[scan - 44]),
        12 => 45, 13 => 46, 14 => 42, 26 => 47, 27 => 48, 28 => 40,
        39 => 51, 40 => 52, 41 => 53, 43 => 49, 51 => 54, 52 => 55,
        53 => 56, 57 => 44, 86 => 100, _ => 0
    });

    private static byte Letter(char c) => (byte)(c - 'a' + 4);
}
