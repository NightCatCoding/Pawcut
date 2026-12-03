// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;

static class Hotkey
{
    static readonly Dictionary<string, Keys> Names = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase)
    {
        { "Win", Keys.LWin }, { "Ctrl", Keys.ControlKey }, { "Control", Keys.ControlKey },
        { "Alt", Keys.Menu }, { "Shift", Keys.ShiftKey },
        { "Esc", Keys.Escape }, { "Del", Keys.Delete }, { "Backspace", Keys.Back }, { "Ins", Keys.Insert },
        { "PrtSc", Keys.PrintScreen }, { "PrintScreen", Keys.PrintScreen },
        { "PgUp", Keys.PageUp }, { "PgDn", Keys.PageDown },
        { "Mute", Keys.VolumeMute }, { "PlayPause", Keys.MediaPlayPause }, { "Plus", Keys.Oemplus },
        { ".", Keys.OemPeriod }, { ",", Keys.Oemcomma }, { ";", Keys.OemSemicolon }, { "/", Keys.OemQuestion },
        { "`", Keys.Oemtilde }, { "-", Keys.OemMinus }, { "=", Keys.Oemplus },
        { "[", Keys.OemOpenBrackets }, { "]", Keys.OemCloseBrackets }, { "\\", Keys.OemPipe }, { "'", Keys.OemQuotes },
    };

    public static List<Keys> Parse(string text)
    {
        string s = text.Replace('＋', '+').Trim();
        if (s.EndsWith("++")) s = s.Substring(0, s.Length - 1) + "Plus";
        List<Keys> keys = new List<Keys>();
        foreach (string part in s.Split('+'))
        {
            Keys key;
            if (!TryGetKey(part.Trim(), out key)) return null;
            keys.Add(key);
        }
        return keys;
    }

    public static void Send(List<Keys> keys)
    {
        foreach (Keys key in keys) Press((byte)key, false);
        Thread.Sleep(30);
        for (int i = keys.Count - 1; i >= 0; i--) Press((byte)keys[i], true);
    }

    static bool TryGetKey(string name, out Keys key)
    {
        if (Names.TryGetValue(name, out key)) return true;
        if (name.Length == 1)
        {
            char c = char.ToUpperInvariant(name[0]);
            key = (Keys)c;
            return (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
        }
        return name.Length > 1 && char.IsLetter(name[0]) && Enum.TryParse(name, true, out key) && (int)key > 0 && (int)key < 256;
    }

    static void Press(byte vk, bool release)
    {
        bool extended = (vk >= 0x21 && vk <= 0x2E) || (vk >= 0x5B && vk <= 0x5D) || (vk >= 0xA6 && vk <= 0xB7)
                        || vk == 0x6F || vk == 0x90 || vk == 0xA3 || vk == 0xA5;
        uint flags = (extended ? 1u : 0u) | (release ? 2u : 0u);
        Native.keybd_event(vk, (byte)Native.MapVirtualKey(vk, 0), flags, UIntPtr.Zero);
    }
}
