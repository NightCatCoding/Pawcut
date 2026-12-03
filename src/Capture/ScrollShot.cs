// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

static class ScrollShot
{
    public static Bitmap Capture(Rectangle region, out string note)
    {
        note = null;
        Point home = Cursor.Position;
        Point center = new Point(region.X + region.Width / 2, region.Y + region.Height / 2);
        Native.SetCursorPos(center.X, center.Y);
        Thread.Sleep(300);
        Native.GetAsyncKeyState(0x1B);
        bool[] unstable;
        Bitmap first = Settle(region, out unstable);
        Stitcher stitcher = new Stitcher(first, unstable);
        int notches = 1;
        double perNotch = 100;
        int steps = 0;
        try
        {
            while (!stitcher.Full && (Native.GetAsyncKeyState(0x1B) & 0x8001) == 0)
            {
                Native.SetCursorPos(center.X, center.Y);
                Native.mouse_event(0x0800, 0, 0, unchecked((uint)(-120 * notches)), UIntPtr.Zero);
                Bitmap frame = Settle(region, out unstable);
                int moved = stitcher.Add(frame, unstable, (int)(notches * perNotch));
                if (moved == 0) break;
                if (moved < 0)
                {
                    note = "畫面一次變化太大，長截圖先停在這裡。";
                    break;
                }
                steps++;
                perNotch = (double)moved / notches;
                notches = Math.Max(1, Math.Min(10, (int)(region.Height * 0.4 / perNotch)));
            }
        }
        finally
        {
            Native.SetCursorPos(home.X, home.Y);
        }
        if (steps == 0 && note == null) note = "沒有偵測到捲動，所以只存了一張一般截圖。\n\n請把框選範圍放在可以捲動的內容上（例如網頁內文）再試一次。";
        return stitcher.Result();
    }

    static Bitmap Settle(Rectangle region, out bool[] unstable)
    {
        Bitmap last = ScreenGrab.Shot(region, false);
        bool[] unused;
        ulong[] lastRows = Stitcher.Rows(last, out unused);
        unstable = new bool[lastRows.Length];
        for (int attempt = 0; attempt < 15; attempt++)
        {
            Thread.Sleep(80);
            Bitmap next = ScreenGrab.Shot(region, false);
            ulong[] nextRows = Stitcher.Rows(next, out unused);
            bool same = true;
            for (int y = 0; y < nextRows.Length; y++)
            {
                unstable[y] = nextRows[y] != lastRows[y];
                same &= !unstable[y];
            }
            last.Dispose();
            last = next;
            lastRows = nextRows;
            if (same) break;
        }
        return last;
    }
}
