// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;

class Recorder
{
    public static readonly TimeSpan GifLimit = TimeSpan.FromSeconds(60);
    static readonly TimeSpan Mp4Limit = TimeSpan.FromMinutes(30);

    readonly Rectangle region;
    readonly bool gif;
    readonly string path;
    readonly Stopwatch clock = new Stopwatch();
    volatile bool stopping;

    public Recorder(Rectangle region, bool gif, string path)
    {
        this.region = region;
        this.gif = gif;
        this.path = path;
    }

    public bool Saved { get; private set; }

    public TimeSpan Elapsed
    {
        get { return clock.Elapsed; }
    }

    public bool Stopping
    {
        get { return stopping; }
    }

    public void Stop()
    {
        stopping = true;
    }

    public void Run()
    {
        Thread.Sleep(300);
        int fps = gif ? 10 : 15;
        TimeSpan limit = gif ? GifLimit : Mp4Limit;
        using (IFrameWriter writer = gif ? (IFrameWriter)new GifWriter(path, region.Size) : new Mp4Writer(path, region.Size, fps))
        using (Bitmap frame = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppRgb))
        {
            long step = TimeSpan.TicksPerSecond / fps;
            long next = 0;
            clock.Start();
            do
            {
                ScreenGrab.Into(frame, region.Location, true);
                writer.Write(frame, clock.Elapsed);
                next += step;
                long wait = next - clock.Elapsed.Ticks;
                if (wait > 0) Thread.Sleep(TimeSpan.FromTicks(wait));
                else next = clock.Elapsed.Ticks;
            }
            while (!stopping && clock.Elapsed < limit);
            stopping = true;
            writer.Finish(clock.Elapsed);
            Saved = true;
        }
    }
}

interface IFrameWriter : IDisposable
{
    void Write(Bitmap frame, TimeSpan time);
    void Finish(TimeSpan end);
}
