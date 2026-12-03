// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

static class Ui
{
    public static readonly Color Navy = Color.FromArgb(11, 35, 48);
    public static readonly Color Cyan = Color.FromArgb(56, 200, 227);
    public static readonly Color Red = Color.FromArgb(222, 56, 48);
    public static readonly Color Green = Color.FromArgb(34, 160, 90);

    static float scale;

    public static float Scale
    {
        get
        {
            if (scale == 0)
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            return scale;
        }
    }

    public static void Error(string message)
    {
        MessageBox.Show(message, "喵捷鍵", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static void About()
    {
        MessageBox.Show(
            "喵捷鍵 Pawcut  v" + Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + "\n\n"
            + "主角：A羅喵（ErrorMeow），一隻趴在時鐘上的懶貓。\n"
            + "盯著滑鼠、幫你看時間、幫你記快捷鍵。\n\n"
            + "開源授權：GNU AGPL-3.0（詳見資料夾裡的 LICENSE）\n"
            + "原始碼：資料夾裡的 src 資料夾\n\n"
            + "本程式不提供任何擔保。",
            "關於喵捷鍵", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static void Later(int milliseconds, Action action)
    {
        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = milliseconds };
        timer.Tick += delegate
        {
            timer.Dispose();
            action();
        };
        timer.Start();
    }
}

static class Fonts
{
    public static readonly FontFamily Ui = Pick("Microsoft JhengHei UI");
    public static readonly FontFamily Digits = Pick("Segoe UI");

    static FontFamily Pick(string name)
    {
        try
        {
            return new FontFamily(name);
        }
        catch (ArgumentException)
        {
            return SystemFonts.MessageBoxFont.FontFamily;
        }
    }
}
