// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Windows.Forms;

static class Actions
{
    public static string Hint(string action)
    {
        string options;
        bool gif;
        if (IsScrollShot(action)) return "框選後自動捲動";
        if (IsRecording(action, out gif)) return "框選後開始錄";
        if (Speech.Match(action, out options)) return Speech.Running ? "點我停止朗讀" : "選取後點我";
        if (Hotkey.Parse(action) != null) return action;
        ApiCall call = ApiCall.Parse(action);
        return (call != null ? call.NeedsText : Placeholder.In(action)) ? "選取後點我" : "";
    }

    public static void Run(CatWindow cat, string action)
    {
        string options;
        bool gif;
        if (IsScrollShot(action))
        {
            Ui.Later(150, delegate { CaptureSession.StartScrollShot(cat); });
            return;
        }
        if (IsRecording(action, out gif))
        {
            Ui.Later(150, delegate { CaptureSession.StartRecording(cat, gif); });
            return;
        }
        if (Speech.Match(action, out options))
        {
            if (Speech.Running) Speech.Stop();
            else WithSelection(cat, delegate(string text) { Speech.Speak(options, text); });
            return;
        }
        ApiCall call = ApiCall.Parse(action);
        if (call != null)
        {
            if (call.NeedsText) WithSelection(cat, call.Send);
            else call.Send(null);
            return;
        }
        if (Placeholder.In(action))
        {
            WithSelection(cat, delegate(string text) { Launcher.Open(Placeholder.Fill(action, Uri.EscapeDataString(text))); });
            return;
        }

        List<Keys> keys = Hotkey.Parse(action);
        if (keys == null)
        {
            Launcher.Open(action);
            return;
        }
        Ui.Later(120, delegate
        {
            cat.FocusBack();
            Ui.Later(80, delegate { Hotkey.Send(keys); });
        });
    }

    static void WithSelection(CatWindow cat, Action<string> use)
    {
        Ui.Later(120, delegate
        {
            cat.FocusBack();
            Ui.Later(80, delegate
            {
                string text = Selection.Copy();
                if (text == null) Ui.Error("沒有抓到選取的文字。\n\n請先在其他程式裡選取一段文字，再點這個功能。");
                else use(text);
            });
        });
    }

    static bool IsScrollShot(string action)
    {
        string rest;
        return Verb.Is(action, "長截圖", out rest) || Verb.Is(action, "scrollshot", out rest);
    }

    static bool IsRecording(string action, out bool gif)
    {
        string options;
        bool match = Verb.Is(action, "錄影", out options) || Verb.Is(action, "record", out options);
        gif = options.Equals("gif", StringComparison.OrdinalIgnoreCase);
        return match;
    }
}

static class Verb
{
    public static bool Is(string action, string keyword, out string rest)
    {
        rest = "";
        if (action.Equals(keyword, StringComparison.OrdinalIgnoreCase)) return true;
        if (!action.StartsWith(keyword + " ", StringComparison.OrdinalIgnoreCase)) return false;
        rest = action.Substring(keyword.Length + 1).Trim();
        return true;
    }
}

static class Placeholder
{
    static readonly string[] Names = { "{選取}", "{text}" };

    public static bool In(string s)
    {
        foreach (string name in Names)
            if (s.Contains(name)) return true;
        return false;
    }

    public static string Fill(string s, string value)
    {
        foreach (string name in Names) s = s.Replace(name, value);
        return s;
    }
}
