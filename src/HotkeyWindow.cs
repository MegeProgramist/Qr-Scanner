using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QrScan
{
    /// <summary>
    /// Невидимое окно, которое принимает глобальную горячую клавишу через RegisterHotKey.
    /// </summary>
    internal sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const int HotkeyId = 0x51A7;

        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_WIN = 0x0008;
        private const uint MOD_NOREPEAT = 0x4000;

        private static readonly IntPtr HWND_MESSAGE = new IntPtr(-3);

        private bool registered;

        public event EventHandler HotkeyPressed;

        public HotkeyWindow()
        {
            CreateParams cp = new CreateParams();
            cp.Caption = "QrScanHotkeyWindow";
            cp.Parent = HWND_MESSAGE;
            CreateHandle(cp);
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public bool Register(string combo, out string error)
        {
            error = null;
            Unregister();

            uint mods;
            uint vk;
            if (!TryParse(combo, out mods, out vk))
            {
                error = "Некорректная комбинация клавиш.";
                return false;
            }

            if (mods == 0 && (vk < (uint)Keys.F1 || vk > (uint)Keys.F24))
            {
                error = "Добавьте Ctrl, Alt или Shift — одиночная клавиша перехватит ввод во всех программах.";
                return false;
            }

            if (!RegisterHotKey(Handle, HotkeyId, mods | MOD_NOREPEAT, vk))
            {
                error = "Эта комбинация уже занята другой программой (код ошибки "
                        + Marshal.GetLastWin32Error() + ").";
                return false;
            }

            registered = true;
            return true;
        }

        public void Unregister()
        {
            if (!registered)
                return;

            UnregisterHotKey(Handle, HotkeyId);
            registered = false;
        }

        public static bool IsValidCombo(string combo)
        {
            uint mods;
            uint vk;
            if (!TryParse(combo, out mods, out vk))
                return false;
            if (mods != 0)
                return true;
            return vk >= (uint)Keys.F1 && vk <= (uint)Keys.F24;
        }

        public static bool TryParse(string combo, out uint mods, out uint vk)
        {
            mods = 0;
            vk = 0;
            if (string.IsNullOrEmpty(combo))
                return false;

            string[] parts = combo.Split(new char[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return false;

            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length == 0)
                    return false;

                if (i < parts.Length - 1)
                {
                    switch (part.ToLowerInvariant())
                    {
                        case "ctrl":
                        case "control":
                            mods |= MOD_CONTROL;
                            break;
                        case "shift":
                            mods |= MOD_SHIFT;
                            break;
                        case "alt":
                            mods |= MOD_ALT;
                            break;
                        case "win":
                        case "windows":
                            mods |= MOD_WIN;
                            break;
                        default:
                            return false;
                    }
                }
                else
                {
                    if (part.Length == 1 && part[0] >= '0' && part[0] <= '9')
                    {
                        vk = (uint)(Keys.D0 + (part[0] - '0'));
                    }
                    else
                    {
                        Keys key;
                        if (!Enum.TryParse<Keys>(part, true, out key))
                            return false;
                        if (key == Keys.None || IsModifierKey(key))
                            return false;
                        vk = (uint)key;
                    }
                }
            }

            return vk != 0 && vk <= 0xFE;
        }

        private static bool IsModifierKey(Keys key)
        {
            switch (key)
            {
                case Keys.ShiftKey:
                case Keys.ControlKey:
                case Keys.Menu:
                case Keys.LWin:
                case Keys.RWin:
                case Keys.LShiftKey:
                case Keys.RShiftKey:
                case Keys.LControlKey:
                case Keys.RControlKey:
                case Keys.LMenu:
                case Keys.RMenu:
                    return true;
            }
            return false;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                EventHandler handler = HotkeyPressed;
                if (handler != null)
                    handler(this, EventArgs.Empty);
                return;
            }

            base.WndProc(ref m);
        }

        public void Dispose()
        {
            Unregister();
            if (Handle != IntPtr.Zero)
                DestroyHandle();
        }
    }
}
