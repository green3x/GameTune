using System;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace GameTune
{
    public static class HotkeyModifiers
    {
        public const int None = 0;
        public const int Control = 1;
        public const int Shift = 2;
        public const int Alt = 4;
        public const int All = Control | Shift | Alt;
    }

    /// <summary>
    /// Serializable global hotkey: modifier flags from HotkeyModifiers plus a virtual-key code (Keys).
    /// A null Hotkey means "not assigned".
    /// </summary>
    public class Hotkey
    {
        public int Modifiers;
        public int Key;

        public Hotkey()
        {
        }

        public Hotkey(int modifiers, Keys key)
        {
            Modifiers = modifiers & HotkeyModifiers.All;
            Key = (int)(key & Keys.KeyCode);
        }

        public static Hotkey Create(int modifiers, Keys key)
        {
            return new Hotkey(modifiers, key);
        }

        public static Hotkey DefaultQuickPanel()
        {
            return new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Shift, Keys.O);
        }

        public static Hotkey[] CreateDefaultPresetHotkeys()
        {
            Keys[] keys = new Keys[]
            {
                Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5,
                Keys.D6, Keys.D7, Keys.D8, Keys.D9
            };
            Hotkey[] result = new Hotkey[keys.Length];
            for (int i = 0; i < keys.Length; i++)
                result[i] = new Hotkey(HotkeyModifiers.Control, keys[i]);
            return result;
        }

        public Hotkey Clone()
        {
            if (this == null) return null;
            return new Hotkey(Modifiers, (Keys)Key);
        }

        public static Hotkey CloneValid(Hotkey hotkey)
        {
            if (hotkey == null || !hotkey.IsValid) return null;
            return hotkey.Clone();
        }

        [ScriptIgnore]
        public bool IsValid
        {
            get
            {
                if ((Modifiers & ~HotkeyModifiers.All) != 0) return false;
                if ((Modifiers & HotkeyModifiers.All) == 0) return false;
                return IsBindableKey((Keys)Key);
            }
        }

        [ScriptIgnore]
        public uint NativeModifiers
        {
            get
            {
                uint result = 0;
                int mods = Modifiers & HotkeyModifiers.All;
                if ((mods & HotkeyModifiers.Control) != 0) result |= Native.MOD_CONTROL;
                if ((mods & HotkeyModifiers.Shift) != 0) result |= Native.MOD_SHIFT;
                if ((mods & HotkeyModifiers.Alt) != 0) result |= Native.MOD_ALT;
                return result;
            }
        }

        public static bool IsModifierKey(Keys key)
        {
            Keys code = key & Keys.KeyCode;
            return code == Keys.ControlKey || code == Keys.LControlKey || code == Keys.RControlKey
                || code == Keys.ShiftKey || code == Keys.LShiftKey || code == Keys.RShiftKey
                || code == Keys.Menu || code == Keys.LMenu || code == Keys.RMenu
                || code == Keys.LWin || code == Keys.RWin;
        }

        public static bool IsBindableKey(Keys key)
        {
            Keys code = key & Keys.KeyCode;
            if (code == Keys.None) return false;
            if (code == Keys.Escape || code == Keys.Back || code == Keys.Delete) return false;
            if (IsModifierKey(code)) return false;
            return true;
        }

        public bool SameAs(Hotkey other)
        {
            if (other == null || !IsValid || !other.IsValid) return false;
            return (Modifiers & HotkeyModifiers.All) == (other.Modifiers & HotkeyModifiers.All) && Key == other.Key;
        }

        public string ToDisplayString()
        {
            return ToDisplayString(false);
        }

        public string ToDisplayString(bool compact)
        {
            if (!IsValid) return "Не задано";
            string sep = compact ? "+" : " + ";
            StringBuilder sb = new StringBuilder();
            if ((Modifiers & HotkeyModifiers.Control) != 0) AppendPart(sb, "Ctrl", sep);
            if ((Modifiers & HotkeyModifiers.Alt) != 0) AppendPart(sb, "Alt", sep);
            if ((Modifiers & HotkeyModifiers.Shift) != 0) AppendPart(sb, "Shift", sep);
            AppendPart(sb, KeyDisplayName((Keys)Key), sep);
            return sb.ToString();
        }

        private static void AppendPart(StringBuilder sb, string part, string sep)
        {
            if (sb.Length > 0) sb.Append(sep);
            sb.Append(part);
        }

        public static string KeyDisplayName(Keys key)
        {
            Keys code = key & Keys.KeyCode;
            if (code >= Keys.D0 && code <= Keys.D9) return ((int)(code - Keys.D0)).ToString();
            if (code >= Keys.NumPad0 && code <= Keys.NumPad9) return "Num " + ((int)(code - Keys.NumPad0)).ToString();
            switch (code)
            {
                case Keys.Oemplus: return "+";
                case Keys.OemMinus: return "-";
                case Keys.Oemcomma: return ",";
                case Keys.OemPeriod: return ".";
                case Keys.OemQuestion: return "/";
                case Keys.Oemtilde: return "~";
                case Keys.OemOpenBrackets: return "[";
                case Keys.OemCloseBrackets: return "]";
                case Keys.OemPipe: return "\\";
                case Keys.OemQuotes: return "'";
                case Keys.OemSemicolon: return ";";
                case Keys.Oem8: return "OEM";
                case Keys.Space: return "Space";
                case Keys.Return: return "Enter";
                case Keys.Escape: return "Esc";
                case Keys.Back: return "Backspace";
                case Keys.PageUp: return "Page Up";
                case Keys.PageDown: return "Page Down";
                case Keys.Capital: return "Caps Lock";
                case Keys.Scroll: return "Scroll Lock";
                case Keys.PrintScreen: return "Print Screen";
                case Keys.LWin: return "Win";
                case Keys.RWin: return "Win";
                default: return code.ToString();
            }
        }

        public override string ToString()
        {
            return ToDisplayString();
        }
    }
}
