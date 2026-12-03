// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.Win32;

static class ScreenGrab
{
    static readonly bool CanExclude = WindowsBuild() >= 19041;

    public static Bitmap Shot(Rectangle region, bool withCursor)
    {
        Bitmap shot = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppRgb);
        Into(shot, region.Location, withCursor);
        return shot;
    }

    public static void Into(Bitmap target, Point origin, bool withCursor)
    {
        using (Graphics g = Graphics.FromImage(target))
        {
            IntPtr screen = Native.GetDC(IntPtr.Zero);
            IntPtr hdc = g.GetHdc();
            try
            {
                Native.BitBlt(hdc, 0, 0, target.Width, target.Height, screen, origin.X, origin.Y, 0x00CC0020 | 0x40000000);
            }
            finally
            {
                g.ReleaseHdc(hdc);
                Native.ReleaseDC(IntPtr.Zero, screen);
            }
            if (withCursor) DrawCursor(g, origin);
        }
    }

    public static void Exclude(IntPtr window, bool excluded)
    {
        if (CanExclude) Native.SetWindowDisplayAffinity(window, excluded ? 0x11u : 0u);
    }

    static void DrawCursor(Graphics g, Point origin)
    {
        Native.CURSORINFO info = new Native.CURSORINFO { cbSize = Marshal.SizeOf(typeof(Native.CURSORINFO)) };
        if (!Native.GetCursorInfo(ref info) || (info.flags & 1) == 0) return;
        Native.ICONINFO icon;
        if (!Native.GetIconInfo(info.hCursor, out icon)) return;
        if (icon.hbmMask != IntPtr.Zero) Native.DeleteObject(icon.hbmMask);
        if (icon.hbmColor != IntPtr.Zero) Native.DeleteObject(icon.hbmColor);
        IntPtr hdc = g.GetHdc();
        try
        {
            Native.DrawIconEx(hdc, info.ptScreenPos.X - origin.X - icon.xHotspot, info.ptScreenPos.Y - origin.Y - icon.yHotspot, info.hCursor, 0, 0, 0, IntPtr.Zero, 3);
        }
        finally
        {
            g.ReleaseHdc(hdc);
        }
    }

    static int WindowsBuild()
    {
        using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
        {
            int build;
            return key != null && int.TryParse(Convert.ToString(key.GetValue("CurrentBuildNumber")), out build) ? build : 0;
        }
    }
}
