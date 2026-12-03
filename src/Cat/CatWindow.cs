// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

class CatWindow : LayeredWindow
{
    readonly Bitmap cat = LoadImage("cat.png");
    readonly Bitmap paws = LoadImage("paws.png");
    readonly Clock clock = new Clock(106, 222, 74);
    readonly Eye[] eyes = { new Eye(39, 70, 55, 29, 66.5f, 79f), new Eye(114, 71, 56, 28, 142f, 80f) };
    readonly System.Windows.Forms.Timer ticker = new System.Windows.Forms.Timer { Interval = 30 };
    readonly ToolTip tip = new ToolTip { ShowAlways = true, InitialDelay = 800 };
    readonly uint myProcessId = (uint)Process.GetCurrentProcess().Id;
    readonly CatMenu menu;
    IntPtr lastOtherWindow;
    Action statusClick;
    DateTime statusEnds = DateTime.MaxValue;
    int sizePercent;
    int clockStyle;
    int lastSecond = -1;

    public CatWindow()
    {
        Text = "喵捷鍵";
        menu = new CatMenu(this);
        sizePercent = Settings.GetInt("Size", 70);
        clockStyle = Math.Max(0, Math.Min(ClockStyle.All.Length - 1, Settings.GetInt("ClockStyle", 0)));
        clock.Style = ClockStyle.All[clockStyle];
        Size = PixelSize();
        Location = StartLocation();
        tip.SetToolTip(this, "我是A羅喵！點一下打開選單，按住可以拖曳");
        ticker.Tick += delegate { Tick(); };
        Settings.RefreshAutoStart();
    }

    public bool Busy { get; private set; }

    public int SizePercent
    {
        get { return sizePercent; }
    }

    public int ClockStyleIndex
    {
        get { return clockStyle; }
    }

    public void ChangeSize(int percent)
    {
        int centerX = Left + Width / 2;
        int bottom = Top + Height;
        sizePercent = percent;
        Settings.SetInt("Size", percent);
        Size size = PixelSize();
        Location = KeepInside(new Point(centerX - size.Width / 2, bottom - size.Height), size, Screen.FromControl(this).WorkingArea);
        Render();
        SavePosition();
    }

    public void ChangeClockStyle(int index)
    {
        clockStyle = index;
        clock.Style = ClockStyle.All[index];
        Settings.SetInt("ClockStyle", index);
        Render();
    }

    public void FocusBack()
    {
        if (lastOtherWindow != IntPtr.Zero && Native.IsWindow(lastOtherWindow))
            Native.SetForegroundWindow(lastOtherWindow);
    }

    public void SetCapturing(bool on)
    {
        Busy = on;
        ScreenGrab.Exclude(Handle, on);
        if (!on) Native.BringToTop(Handle);
    }

    public void ShowStatus(string title, string note, Color color, Action onClick, int seconds)
    {
        statusClick = onClick;
        statusEnds = seconds > 0 ? DateTime.Now.AddSeconds(seconds) : DateTime.MaxValue;
        if (clock.StatusTitle != title || clock.StatusNote != note || clock.StatusColor != color)
        {
            clock.StatusTitle = title;
            clock.StatusNote = note;
            clock.StatusColor = color;
            Render();
        }
    }

    public void ClearStatus()
    {
        statusClick = null;
        statusEnds = DateTime.MaxValue;
        clock.StatusTitle = null;
        Render();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Render();
        ticker.Start();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Busy)
        {
            if (statusClick != null) statusClick();
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        Point before = Location;
        Native.ReleaseCapture();
        Native.SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        if (Math.Abs(Left - before.X) + Math.Abs(Top - before.Y) > 3)
        {
            SavePosition();
            FocusBack();
        }
        else if (statusClick != null)
        {
            Action click = statusClick;
            ClearStatus();
            click();
        }
        else
        {
            OpenMenu();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right && !Busy) OpenMenu();
    }

    void OpenMenu()
    {
        tip.Active = false;
        menu.Open();
    }

    float Zoom
    {
        get { return sizePercent / 100f * Ui.Scale; }
    }

    Size Canvas
    {
        get { return new Size(cat.Width, (int)Math.Ceiling(clock.Center.Y + clock.Radius + 2)); }
    }

    Size PixelSize()
    {
        return new Size((int)Math.Round(Canvas.Width * Zoom), (int)Math.Round(Canvas.Height * Zoom));
    }

    Point StartLocation()
    {
        Size size = PixelSize();
        int x = Settings.GetInt("X", int.MinValue / 2);
        int y = Settings.GetInt("Y", int.MinValue / 2);
        Point center = new Point(x + size.Width / 2, y + size.Height / 2);
        foreach (Screen screen in Screen.AllScreens)
            if (screen.Bounds.Contains(center)) return KeepInside(new Point(x, y), size, screen.WorkingArea);
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        return new Point(area.Right - size.Width - 60, area.Bottom - size.Height);
    }

    static Point KeepInside(Point location, Size size, Rectangle area)
    {
        return new Point(
            Math.Max(area.Left, Math.Min(location.X, area.Right - size.Width)),
            Math.Max(area.Top, Math.Min(location.Y, area.Bottom - size.Height)));
    }

    void SavePosition()
    {
        Settings.SetInt("X", Left);
        Settings.SetInt("Y", Top);
    }

    void Tick()
    {
        IntPtr foreground = Native.GetForegroundWindow();
        uint processId;
        Native.GetWindowThreadProcessId(foreground, out processId);
        if (foreground != IntPtr.Zero && processId != myProcessId) lastOtherWindow = foreground;

        DateTime now = DateTime.Now;
        if (now > statusEnds) ClearStatus();
        bool changed = now.Second != lastSecond;
        if (changed && !Native.IsTopmost(Handle)) Native.BringToTop(Handle);

        Point mouse = Cursor.Position;
        float zoom = Zoom;
        foreach (Eye eye in eyes)
            changed |= eye.LookAt(mouse.X - (Left + eye.Center.X * zoom), mouse.Y - (Top + eye.Center.Y * zoom), Width);
        if (changed) Render();
    }

    void Render()
    {
        Size size = PixelSize();
        Size canvas = Canvas;
        DateTime now = DateTime.Now;
        lastSecond = now.Second;
        using (Bitmap frame = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(frame))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.ScaleTransform(size.Width / (float)canvas.Width, size.Height / (float)canvas.Height);
                foreach (Eye eye in eyes) eye.Draw(g);
                g.DrawImage(cat, 0, 0, cat.Width, cat.Height);
                clock.Draw(g, now);
                clock.DrawResting(g, paws);
            }
            Present(frame);
        }
    }

    static Bitmap LoadImage(string name)
    {
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (Bitmap png = new Bitmap(stream))
        {
            Bitmap bitmap = new Bitmap(png.Width, png.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bitmap)) g.DrawImage(png, 0, 0, png.Width, png.Height);
            return bitmap;
        }
    }
}
