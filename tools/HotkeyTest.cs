using System;
using System.Windows.Forms;
using QrScan;

internal static class HotkeyTest
{
    private static int failures;

    private static int Main()
    {
        Check("Ctrl+Shift+Q", true);
        Check("Alt+Q", true);
        Check("F8", true);
        Check("Q", false);
        Check("Ctrl+Shift+1", true);
        Check("Shift+Alt+F12", true);
        Check("Ctrl++", false);
        Check("", false);
        Check("Ctrl+Shift", false);
        Check("Ctrl+Shift+й", false);

        uint mods;
        uint vk;
        bool parsed = HotkeyWindow.TryParse("Ctrl+Shift+Q", out mods, out vk);
        Console.WriteLine((parsed && mods == 6 && vk == 0x51 ? "PASS" : "FAIL") + "  parse Ctrl+Shift+Q -> mods=" + mods + " vk=0x" + vk.ToString("X2"));
        if (!(parsed && mods == 6 && vk == 0x51)) failures++;

        Console.WriteLine();
        Console.WriteLine(failures == 0 ? "ALL PASSED" : "FAILURES: " + failures);
        return failures == 0 ? 0 : 1;
    }

    private static void Check(string combo, bool expected)
    {
        bool actual = HotkeyWindow.IsValidCombo(combo);
        Console.WriteLine((actual == expected ? "PASS" : "FAIL") + "  [" + combo + "] expected=" + expected + " actual=" + actual);
        if (actual != expected) failures++;
    }
}
