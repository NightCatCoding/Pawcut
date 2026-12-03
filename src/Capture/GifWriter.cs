// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

class GifWriter : IFrameWriter
{
    readonly FileStream file;
    readonly int width;
    readonly int height;
    readonly int[] counts = new int[32768];
    readonly int[] sumR = new int[32768];
    readonly int[] sumG = new int[32768];
    readonly int[] sumB = new int[32768];
    readonly byte[] map = new byte[32768];
    int[] previous;
    byte[] pending;
    TimeSpan pendingTime;

    public GifWriter(string path, Size size)
    {
        width = size.Width;
        height = size.Height;
        file = new FileStream(path, FileMode.Create, FileAccess.Write);
        Write(Encoding.ASCII.GetBytes("GIF89a"));
        Write(new[] { (byte)width, (byte)(width >> 8), (byte)height, (byte)(height >> 8), (byte)0x70, (byte)0, (byte)0 });
        Write(new byte[] { 0x21, 0xFF, 0x0B });
        Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"));
        Write(new byte[] { 0x03, 0x01, 0x00, 0x00, 0x00 });
    }

    public void Write(Bitmap frame, TimeSpan time)
    {
        int[] pixels = Pixels(frame);
        Rectangle changed = previous == null ? new Rectangle(0, 0, width, height) : Changed(previous, pixels);
        if (changed.IsEmpty) return;
        Flush(time);
        pending = Encode(pixels, changed);
        pendingTime = time;
        previous = pixels;
    }

    public void Finish(TimeSpan end)
    {
        Flush(end);
        file.WriteByte(0x3B);
        file.Flush();
    }

    public void Dispose()
    {
        file.Dispose();
    }

    void Write(byte[] bytes)
    {
        file.Write(bytes, 0, bytes.Length);
    }

    void Flush(TimeSpan until)
    {
        if (pending == null) return;
        int delay = (int)Math.Max(2, Math.Min(65535, Math.Round((until - pendingTime).TotalMilliseconds / 10)));
        Write(new byte[] { 0x21, 0xF9, 0x04, 0x04, (byte)delay, (byte)(delay >> 8), 0x00, 0x00 });
        Write(pending);
        pending = null;
    }

    int[] Pixels(Bitmap frame)
    {
        int[] pixels = new int[width * height];
        BitmapData data = frame.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        try
        {
            for (int y = 0; y < height; y++) Marshal.Copy(data.Scan0 + y * data.Stride, pixels, y * width, width);
        }
        finally
        {
            frame.UnlockBits(data);
        }
        for (int i = 0; i < pixels.Length; i++) pixels[i] &= 0xFFFFFF;
        return pixels;
    }

    Rectangle Changed(int[] before, int[] after)
    {
        int top = 0;
        while (top < height && SameRow(before, after, top)) top++;
        if (top == height) return Rectangle.Empty;
        int bottom = height - 1;
        while (SameRow(before, after, bottom)) bottom--;
        int left = width;
        int right = -1;
        for (int y = top; y <= bottom; y++)
        {
            int row = y * width;
            for (int x = 0; x < left; x++)
                if (before[row + x] != after[row + x]) { left = x; break; }
            for (int x = width - 1; x > right; x--)
                if (before[row + x] != after[row + x]) { right = x; break; }
        }
        return Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
    }

    bool SameRow(int[] before, int[] after, int y)
    {
        int row = y * width;
        for (int x = 0; x < width; x++)
            if (before[row + x] != after[row + x]) return false;
        return true;
    }

    byte[] Encode(int[] pixels, Rectangle area)
    {
        List<int> used = new List<int>();
        for (int y = area.Top; y < area.Bottom; y++)
            for (int x = area.Left; x < area.Right; x++)
            {
                int c = pixels[y * width + x];
                int key = Key(c);
                if (counts[key]++ == 0) used.Add(key);
                sumR[key] += (c >> 16) & 0xFF;
                sumG[key] += (c >> 8) & 0xFF;
                sumB[key] += c & 0xFF;
            }
        used.Sort((a, b) => counts[b].CompareTo(counts[a]));

        int colors = Math.Min(256, used.Count);
        byte[] palette = new byte[256 * 3];
        for (int i = 0; i < colors; i++)
        {
            int k = used[i];
            palette[i * 3] = (byte)(sumR[k] / counts[k]);
            palette[i * 3 + 1] = (byte)(sumG[k] / counts[k]);
            palette[i * 3 + 2] = (byte)(sumB[k] / counts[k]);
        }
        for (int i = 0; i < used.Count; i++)
        {
            int k = used[i];
            if (i < colors)
            {
                map[k] = (byte)i;
            }
            else
            {
                int r = sumR[k] / counts[k], g = sumG[k] / counts[k], b = sumB[k] / counts[k];
                int best = 0, bestDistance = int.MaxValue;
                for (int j = 0; j < colors; j++)
                {
                    int dr = r - palette[j * 3], dg = g - palette[j * 3 + 1], db = b - palette[j * 3 + 2];
                    int distance = dr * dr + dg * dg + db * db;
                    if (distance < bestDistance) { bestDistance = distance; best = j; }
                }
                map[k] = (byte)best;
            }
        }
        foreach (int k in used) counts[k] = sumR[k] = sumG[k] = sumB[k] = 0;

        byte[] indices = new byte[area.Width * area.Height];
        int n = 0;
        for (int y = area.Top; y < area.Bottom; y++)
            for (int x = area.Left; x < area.Right; x++)
                indices[n++] = map[Key(pixels[y * width + x])];

        MemoryStream block = new MemoryStream();
        block.WriteByte(0x2C);
        foreach (int value in new[] { area.Left, area.Top, area.Width, area.Height })
        {
            block.WriteByte((byte)value);
            block.WriteByte((byte)(value >> 8));
        }
        block.WriteByte(0x87);
        block.Write(palette, 0, palette.Length);
        Lzw(block, indices);
        return block.ToArray();
    }

    static int Key(int c)
    {
        return ((c >> 9) & 0x7C00) | ((c >> 6) & 0x3E0) | ((c >> 3) & 0x1F);
    }

    static void Lzw(Stream output, byte[] data)
    {
        MemoryStream bytes = new MemoryStream();
        Dictionary<int, int> table = new Dictionary<int, int>();
        int codeSize = 9, next = 258, buffer = 0, bits = 0;
        Action<int> emit = code =>
        {
            buffer |= code << bits;
            bits += codeSize;
            while (bits >= 8)
            {
                bytes.WriteByte((byte)buffer);
                buffer >>= 8;
                bits -= 8;
            }
        };
        emit(256);
        int prefix = data[0];
        for (int i = 1; i < data.Length; i++)
        {
            int key = (prefix << 8) | data[i];
            int code;
            if (table.TryGetValue(key, out code))
            {
                prefix = code;
                continue;
            }
            emit(prefix);
            table[key] = next++;
            if (next > (1 << codeSize) && codeSize < 12) codeSize++;
            if (next == 4096)
            {
                emit(256);
                table.Clear();
                next = 258;
                codeSize = 9;
            }
            prefix = data[i];
        }
        emit(prefix);
        emit(257);
        if (bits > 0) bytes.WriteByte((byte)buffer);

        output.WriteByte(8);
        byte[] all = bytes.ToArray();
        for (int start = 0; start < all.Length; start += 255)
        {
            int length = Math.Min(255, all.Length - start);
            output.WriteByte((byte)length);
            output.Write(all, start, length);
        }
        output.WriteByte(0);
    }
}
