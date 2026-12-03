// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

class Stitcher
{
    const int MaxHeight = 20000;
    readonly List<Bitmap> strips = new List<Bitmap>();
    readonly int width;
    readonly int height;
    Bitmap last;
    ulong[] lastRows;
    bool[] lastUnstable;
    bool started;
    int footer;
    int total;

    public Stitcher(Bitmap first, bool[] unstable)
    {
        width = first.Width;
        height = first.Height;
        last = first;
        lastUnstable = unstable;
        bool[] unused;
        lastRows = Rows(first, out unused);
    }

    public bool Full
    {
        get { return total >= MaxHeight; }
    }

    public int Add(Bitmap frame, bool[] unstable, int expected)
    {
        bool[] usable;
        ulong[] rows = Rows(frame, out usable);
        bool[] same = new bool[height];
        bool unchanged = true;
        for (int y = 0; y < height; y++)
        {
            same[y] = rows[y] == lastRows[y] || unstable[y] || lastUnstable[y];
            unchanged &= same[y];
            usable[y] &= !unstable[y];
        }
        if (unchanged)
        {
            frame.Dispose();
            return 0;
        }
        int top = 0;
        while (same[top]) top++;
        int bottom = 0;
        while (same[height - 1 - bottom]) bottom++;
        top = Math.Min(top, height / 3);
        bottom = Math.Min(bottom, started ? footer : height / 3);
        int moved = Offset(lastRows, lastUnstable, rows, usable, top, height - bottom, expected);
        if (moved <= 0)
        {
            frame.Dispose();
            return -1;
        }
        if (!started) Keep(Slice(last, 0, height - bottom));
        else if (bottom < footer) Keep(Slice(last, height - footer, footer - bottom));
        Keep(Slice(frame, height - bottom - moved, moved));
        started = true;
        footer = bottom;
        last.Dispose();
        last = frame;
        lastRows = rows;
        lastUnstable = unstable;
        return moved;
    }

    void Keep(Bitmap strip)
    {
        strips.Add(strip);
        total += strip.Height;
    }

    public Bitmap Result()
    {
        if (!started) return last;
        if (footer > 0) strips.Add(Slice(last, height - footer, footer));
        last.Dispose();
        int sum = 0;
        foreach (Bitmap strip in strips) sum += strip.Height;
        Bitmap result = new Bitmap(width, sum, PixelFormat.Format32bppRgb);
        using (Graphics g = Graphics.FromImage(result))
        {
            int y = 0;
            foreach (Bitmap strip in strips)
            {
                g.DrawImage(strip, new Rectangle(0, y, width, strip.Height));
                y += strip.Height;
                strip.Dispose();
            }
        }
        return result;
    }

    public static ulong[] Rows(Bitmap frame, out bool[] informative)
    {
        int w = frame.Width;
        int h = frame.Height;
        ulong[] rows = new ulong[h];
        informative = new bool[h];
        int[] line = new int[w];
        BitmapData data = frame.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        try
        {
            for (int y = 0; y < h; y++)
            {
                Marshal.Copy(data.Scan0 + y * data.Stride, line, 0, w);
                ulong hash = 14695981039346656037UL;
                int firstPixel = line[0] & 0xFFFFFF;
                bool varied = false;
                for (int x = 0; x < w; x++)
                {
                    int pixel = line[x] & 0xFFFFFF;
                    varied |= pixel != firstPixel;
                    hash = (hash ^ (ulong)pixel) * 1099511628211UL;
                }
                rows[y] = hash;
                informative[y] = varied;
            }
        }
        finally
        {
            frame.UnlockBits(data);
        }
        return rows;
    }

    static int Offset(ulong[] before, bool[] shaky, ulong[] after, bool[] usable, int top, int bottom, int expected)
    {
        int band = bottom - top;
        int limit = band - Math.Max(16, band / 8);
        int[] matched = new int[limit + 1];
        int[] counted = new int[limit + 1];
        for (int shift = 1; shift <= limit; shift++)
        {
            for (int y = top; y + shift < bottom; y++)
            {
                if (!usable[y] || shaky[y + shift]) continue;
                counted[shift]++;
                if (after[y] == before[y + shift]) matched[shift]++;
            }
        }
        int chosen = Pick(matched, counted, 1.0, expected);
        if (chosen < 0) chosen = Pick(matched, counted, 0.9, expected);
        if (chosen < 0)
        {
            for (int shift = 1; shift <= limit; shift++)
                if (counted[shift] == 0 && (chosen < 0 || Math.Abs(shift - expected) < Math.Abs(chosen - expected))) chosen = shift;
        }
        return chosen;
    }

    static int Pick(int[] matched, int[] counted, double agreement, int expected)
    {
        int strongest = 0;
        for (int shift = 1; shift < matched.Length; shift++)
            if (counted[shift] > 0 && matched[shift] >= counted[shift] * agreement) strongest = Math.Max(strongest, matched[shift]);
        if (strongest == 0) return -1;
        int chosen = -1;
        for (int shift = 1; shift < matched.Length; shift++)
            if (counted[shift] > 0 && matched[shift] >= counted[shift] * agreement && matched[shift] >= strongest * 0.8
                && (chosen < 0 || Math.Abs(shift - expected) < Math.Abs(chosen - expected))) chosen = shift;
        return chosen;
    }

    static Bitmap Slice(Bitmap source, int y, int h)
    {
        Bitmap part = new Bitmap(source.Width, h, PixelFormat.Format32bppRgb);
        using (Graphics g = Graphics.FromImage(part))
            g.DrawImage(source, new Rectangle(0, 0, source.Width, h), new Rectangle(0, y, source.Width, h), GraphicsUnit.Pixel);
        return part;
    }
}
