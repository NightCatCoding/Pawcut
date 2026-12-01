// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Media;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("喵捷鍵 Pawcut")]
[assembly: AssemblyProduct("Pawcut")]
[assembly: AssemblyVersion("1.1.0.0")]

static class Program
{
    [STAThread]
    static void Main()
    {
        bool firstInstance;
        using (new Mutex(true, "Pawcut.SingleInstance", out firstInstance))
        {
            if (!firstInstance) return;
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Ui.Error(e.Exception.Message); };
            Application.Run(new CatWindow());
        }
    }
}

class LayeredWindow : Form
{
    public LayeredWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.Manual;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x80;
            return cp;
        }
    }

    protected void Present(Bitmap frame)
    {
        Native.Present(Handle, frame);
    }
}

class CatWindow : LayeredWindow
{
    const int BubbleSlots = 4;
    static readonly int[] SizePercents = { 50, 70, 100, 130 };
    static readonly string[] SizeNames = { "小", "中", "大", "特大" };

    readonly Bitmap cat = LoadImage("cat.png");
    readonly Bitmap paws = LoadImage("paws.png");
    readonly Clock clock = new Clock(106, 222, 74);
    readonly Eye[] eyes = { new Eye(39, 70, 55, 29, 66.5f, 79f), new Eye(114, 71, 56, 28, 142f, 80f) };
    readonly System.Windows.Forms.Timer ticker = new System.Windows.Forms.Timer { Interval = 30 };
    readonly ToolTip hint = new ToolTip { ShowAlways = true, InitialDelay = 800 };
    readonly uint myProcessId = (uint)Process.GetCurrentProcess().Id;
    readonly float dpiScale;
    readonly ArcMenu arc;
    ContextMenuStrip listMenu;
    IntPtr lastOtherWindow;
    int sizePercent;
    int clockStyle;
    int lastSecond = -1;

    public CatWindow()
    {
        Text = "喵捷鍵";
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpiScale = g.DpiX / 96f;
        arc = new ArcMenu(dpiScale) { Owner = this };
        sizePercent = Settings.GetInt("Size", 70);
        clockStyle = Math.Max(0, Math.Min(ClockStyle.All.Length - 1, Settings.GetInt("ClockStyle", 0)));
        clock.Style = ClockStyle.All[clockStyle];
        Size = PixelSize();
        Location = StartLocation();
        hint.SetToolTip(this, "我是A羅喵！點一下打開選單，按住可以拖曳");
        ticker.Tick += delegate { Tick(); };
        Settings.RefreshAutoStart();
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
        if (e.Button != MouseButtons.Left) return;
        Point before = Location;
        Native.ReleaseCapture();
        Native.SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        if (Math.Abs(Left - before.X) + Math.Abs(Top - before.Y) <= 3)
        {
            ShowMenu();
            return;
        }
        SavePosition();
        FocusBack();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right) ShowMenu();
    }

    float Zoom
    {
        get { return sizePercent / 100f * dpiScale; }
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

        Point mouse = Cursor.Position;
        float zoom = Zoom;
        bool changed = DateTime.Now.Second != lastSecond;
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

    void ChangeSize(int percent)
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

    void FocusBack()
    {
        if (lastOtherWindow != IntPtr.Zero && Native.IsWindow(lastOtherWindow))
            Native.SetForegroundWindow(lastOtherWindow);
    }

    void ShowMenu()
    {
        List<Bubble> bubbles = new List<Bubble>();
        List<MenuEntry> more = new List<MenuEntry>();
        foreach (MenuEntry entry in MenuFile.Load())
        {
            if (!entry.IsSeparator && bubbles.Count < BubbleSlots)
            {
                string action = entry.Action;
                bubbles.Add(new Bubble(entry.Name, Hint(action), false, delegate { Run(action); }));
            }
            else if (!entry.IsSeparator || (more.Count > 0 && !more[more.Count - 1].IsSeparator))
            {
                more.Add(entry);
            }
        }
        bubbles.Add(new Bubble("更多…", "", true, delegate { ShowList(more); }));
        hint.Active = false;
        arc.Open(Bounds, bubbles);
    }

    void ShowList(List<MenuEntry> entries)
    {
        if (listMenu != null) listMenu.Dispose();
        listMenu = new ContextMenuStrip();

        foreach (MenuEntry entry in entries)
            listMenu.Items.Add(entry.IsSeparator ? (ToolStripItem)new ToolStripSeparator() : CommandItem(entry));
        if (listMenu.Items.Count > 0 && !(listMenu.Items[listMenu.Items.Count - 1] is ToolStripSeparator))
            listMenu.Items.Add(new ToolStripSeparator());

        listMenu.Items.Add("編輯選單…", null, delegate { MenuFile.Edit(); });
        listMenu.Items.Add(Choices("時鐘樣式", Array.ConvertAll(ClockStyle.All, s => s.Name), clockStyle, ChangeClockStyle));
        listMenu.Items.Add(Choices("大小", SizeNames, Array.IndexOf(SizePercents, sizePercent), i => ChangeSize(SizePercents[i])));

        ToolStripMenuItem autoStart = new ToolStripMenuItem("開機時自動啟動", null, delegate { Settings.AutoStart = !Settings.AutoStart; });
        autoStart.Checked = Settings.AutoStart;
        listMenu.Items.Add(autoStart);

        listMenu.Items.Add("關於喵捷鍵", null, delegate { Ui.About(); });
        listMenu.Items.Add("結束", null, delegate { Close(); });
        listMenu.Show(Cursor.Position);
    }

    static ToolStripMenuItem Choices(string title, string[] names, int selected, Action<int> choose)
    {
        ToolStripMenuItem menu = new ToolStripMenuItem(title);
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            ToolStripMenuItem option = new ToolStripMenuItem(names[i], null, delegate { choose(index); });
            option.Checked = i == selected;
            menu.DropDownItems.Add(option);
        }
        return menu;
    }

    void ChangeClockStyle(int index)
    {
        clockStyle = index;
        clock.Style = ClockStyle.All[index];
        Settings.SetInt("ClockStyle", index);
        Render();
    }

    ToolStripMenuItem CommandItem(MenuEntry entry)
    {
        string action = entry.Action;
        ToolStripMenuItem item = new ToolStripMenuItem(entry.Name.Replace("&", "&&"));
        item.ShortcutKeyDisplayString = Hint(action);
        item.Click += delegate { Run(action); };
        return item;
    }

    static string Hint(string action)
    {
        string options;
        if (Speech.Match(action, out options)) return Speech.Running ? "點我停止朗讀" : "選取後點我";
        if (Hotkey.Parse(action) != null) return action;
        ApiCall call = ApiCall.Parse(action);
        return (call != null ? call.NeedsText : Placeholder.In(action)) ? "選取後點我" : "";
    }

    void Run(string action)
    {
        string options;
        if (Speech.Match(action, out options))
        {
            if (Speech.Running) Speech.Stop();
            else WithSelection(delegate(string text) { Speech.Speak(options, text); });
            return;
        }
        ApiCall call = ApiCall.Parse(action);
        if (call != null)
        {
            if (call.NeedsText) WithSelection(call.Send);
            else call.Send(null);
            return;
        }
        if (Placeholder.In(action))
        {
            WithSelection(delegate(string text) { Launcher.Open(Placeholder.Fill(action, Uri.EscapeDataString(text))); });
            return;
        }

        List<Keys> keys = Hotkey.Parse(action);
        if (keys == null)
        {
            Launcher.Open(action);
            return;
        }
        Later(120, delegate
        {
            FocusBack();
            Later(80, delegate { Hotkey.Send(keys); });
        });
    }

    void WithSelection(Action<string> use)
    {
        Later(120, delegate
        {
            FocusBack();
            Later(80, delegate
            {
                string text = Selection.Copy();
                if (text == null) Ui.Error("沒有抓到選取的文字。\n\n請先在其他程式裡選取一段文字，再點這個功能。");
                else use(text);
            });
        });
    }

    static void Later(int milliseconds, Action action)
    {
        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = milliseconds };
        timer.Tick += delegate
        {
            timer.Dispose();
            action();
        };
        timer.Start();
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

class ArcMenu : LayeredWindow
{
    const float Stagger = 0.04f;
    static readonly Color Navy = Color.FromArgb(11, 35, 48);
    static readonly Color Cyan = Color.FromArgb(56, 200, 227);
    static readonly Brush ShadowBrush = new SolidBrush(Color.FromArgb(70, 0, 0, 0));
    static readonly Brush DarkFill = new SolidBrush(Color.FromArgb(240, Navy));
    static readonly Brush LightFill = new SolidBrush(Color.FromArgb(245, 255, 255, 255));
    static readonly Brush HotFill = new SolidBrush(Cyan);
    static readonly Brush NavyText = new SolidBrush(Navy);
    static readonly Brush WhiteText = new SolidBrush(Color.White);
    static readonly Brush CyanText = new SolidBrush(Cyan);
    static readonly Brush DimNavyText = new SolidBrush(Color.FromArgb(170, Navy));
    static readonly StringFormat Centered = new StringFormat
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        Trimming = StringTrimming.EllipsisCharacter,
        FormatFlags = StringFormatFlags.NoWrap
    };

    readonly float dpi;
    readonly Font nameFont;
    readonly Font shortcutFont;
    readonly Pen border;
    readonly System.Windows.Forms.Timer frameTimer = new System.Windows.Forms.Timer { Interval = 15 };
    readonly Stopwatch clock = new Stopwatch();
    List<Bubble> bubbles = new List<Bubble>();
    PointF origin;
    Action afterClose;
    bool closing;
    bool animate;
    int hover = -1;
    int pressed = -1;
    float lastTime;

    public ArcMenu(float dpiScale)
    {
        dpi = dpiScale;
        nameFont = new Font(Fonts.Ui, 14f * dpi, FontStyle.Bold, GraphicsUnit.Pixel);
        shortcutFont = new Font(Fonts.Ui, 11f * dpi, FontStyle.Regular, GraphicsUnit.Pixel);
        border = new Pen(Color.FromArgb(170, Cyan), 1.5f * dpi);
        Text = "喵捷鍵選單";
        frameTimer.Tick += delegate { Frame(); };
    }

    public void Open(Rectangle cat, List<Bubble> items)
    {
        animate = Native.AnimationsEnabled();
        bubbles = items;
        closing = false;
        afterClose = null;
        hover = -1;
        pressed = -1;
        Measure();
        Arrange(cat);
        clock.Restart();
        lastTime = 0f;
        Render();
        if (!Visible) Show();
        Activate();
        frameTimer.Start();
    }

    public void Dismiss(Action then)
    {
        if (!Visible || closing) return;
        closing = true;
        afterClose = then;
        pressed = -1;
        foreach (Bubble b in bubbles) b.Pop.Target = 0f;
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        Dismiss(null);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            Dismiss(null);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        pressed = closing ? -1 : HitTest(e.Location);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        int hit = HitTest(e.Location);
        bool picked = !closing && hit >= 0 && hit == pressed;
        pressed = -1;
        if (picked) Dismiss(bubbles[hit].Click);
    }

    void Measure()
    {
        using (Bitmap probe = new Bitmap(1, 1))
        using (Graphics g = Graphics.FromImage(probe))
        {
            foreach (Bubble b in bubbles)
            {
                float text = Math.Max(g.MeasureString(b.Label, nameFont).Width, g.MeasureString(b.Shortcut, shortcutFont).Width);
                b.Size = new SizeF(Clamp(text + 24f * dpi, 76f * dpi, 124f * dpi), 48f * dpi);
            }
        }
    }

    void Arrange(Rectangle cat)
    {
        Rectangle area = Screen.FromRectangle(cat).WorkingArea;
        area.Inflate((int)(-8 * dpi), (int)(-8 * dpi));
        RectangleF body = RectangleF.Inflate(cat, -cat.Width * 0.06f, -cat.Height * 0.06f);
        PointF center = new PointF(cat.Left + cat.Width / 2f, cat.Top + cat.Height / 2f);
        float[] tilts = center.X - area.Left > area.Right - center.X ? new[] { 0f, 45f, -45f } : new[] { 0f, -45f, 45f };

        bool up = true;
        bool placed = false;
        for (int pass = 0; pass < 6 && !placed; pass++)
        {
            up = pass < 3;
            Place(center, cat.Size, up, tilts[pass % 3]);
            placed = Fits(area, body);
        }
        if (!placed)
        {
            up = center.Y - area.Top >= area.Bottom - center.Y;
            Place(center, cat.Size, up, 0f);
        }

        RectangleF box = TargetRect(bubbles[0]);
        foreach (Bubble b in bubbles) box = RectangleF.Union(box, TargetRect(b));
        float dx = box.Left < area.Left ? area.Left - box.Left : (box.Right > area.Right ? area.Right - box.Right : 0f);
        float dy = box.Top < area.Top ? area.Top - box.Top : (box.Bottom > area.Bottom ? area.Bottom - box.Bottom : 0f);
        PointF head = new PointF(center.X, cat.Top + cat.Height * (up ? 0.3f : 0.7f));

        RectangleF reach = new RectangleF(head.X, head.Y, 1f, 1f);
        foreach (Bubble b in bubbles)
        {
            b.Target = new PointF(b.Target.X + dx, b.Target.Y + dy);
            PointF overshoot = new PointF(head.X + (b.Target.X - head.X) * 1.25f, head.Y + (b.Target.Y - head.Y) * 1.25f);
            RectangleF rect = TargetRect(b);
            rect.Inflate(rect.Width * 0.2f, rect.Height * 0.3f);
            reach = RectangleF.Union(reach, rect);
            rect.Offset(overshoot.X - b.Target.X, overshoot.Y - b.Target.Y);
            reach = RectangleF.Union(reach, rect);
        }
        Rectangle bounds = Rectangle.Ceiling(reach);
        bounds.Inflate((int)(8 * dpi), (int)(8 * dpi));
        Bounds = bounds;

        origin = new PointF(head.X - bounds.Left, head.Y - bounds.Top);
        foreach (Bubble b in bubbles) b.Target = new PointF(b.Target.X - bounds.Left, b.Target.Y - bounds.Top);
    }

    void Place(PointF center, Size cat, bool up, float tilt)
    {
        int n = bubbles.Count;
        float spread = Math.Min(tilt == 0f ? 160f : 100f, 40f * (n - 1));
        float grow = 1f;
        for (int attempt = 0; attempt < 15; attempt++)
        {
            float rx = (cat.Width / 2f + 100f * dpi) * grow;
            float ry = (cat.Height / 2f + 46f * dpi) * grow;
            for (int i = 0; i < n; i++)
            {
                double angle = (90 + tilt + spread / 2 - (n > 1 ? spread * i / (n - 1) : 0)) * Math.PI / 180;
                float y = ry * (float)Math.Sin(angle);
                bubbles[i].Target = new PointF(center.X + rx * (float)Math.Cos(angle), center.Y + (up ? -y : y));
            }
            if (!Overlapping()) return;
            grow *= 1.06f;
        }
    }

    bool Fits(Rectangle area, RectangleF body)
    {
        foreach (Bubble b in bubbles)
        {
            RectangleF r = TargetRect(b);
            if (r.Left < area.Left || r.Right > area.Right || r.Top < area.Top || r.Bottom > area.Bottom || r.IntersectsWith(body)) return false;
        }
        return true;
    }

    bool Overlapping()
    {
        for (int i = 1; i < bubbles.Count; i++)
        {
            RectangleF previous = TargetRect(bubbles[i - 1]);
            previous.Inflate(4f * dpi, 4f * dpi);
            if (previous.IntersectsWith(TargetRect(bubbles[i]))) return true;
        }
        return false;
    }

    void Frame()
    {
        float now = (float)clock.Elapsed.TotalSeconds;
        float dt = Math.Min(now - lastTime, 0.05f);
        lastTime = now;

        int hit = closing ? -1 : HitTest(PointToClient(Cursor.Position));
        bool dirty = hit != hover;
        if (dirty)
        {
            hover = hit;
            Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default;
        }

        bool allGone = true;
        for (int i = 0; i < bubbles.Count; i++)
        {
            Bubble b = bubbles[i];
            if (!closing && (!animate || now >= i * Stagger)) b.Pop.Target = 1f;
            b.Grow.Target = i == pressed ? 0.92f : (i == hover ? 1.12f : 1f);
            dirty |= closing ? b.Pop.Update(dt, 1600f, 80f, animate) : b.Pop.Update(dt, 576f, 24f, animate);
            dirty |= b.Grow.Update(dt, 576f, 24f, animate);
            allGone &= b.Pop.Value < 0.02f;
        }

        if (closing && allGone)
        {
            Finish();
            return;
        }
        if (dirty) Render();
    }

    void Finish()
    {
        frameTimer.Stop();
        Action next = afterClose;
        afterClose = null;
        if (next != null && Owner != null) Owner.Activate();
        Hide();
        if (next != null) next();
    }

    int HitTest(Point p)
    {
        for (int i = 0; i < bubbles.Count; i++)
            if (TargetRect(bubbles[i]).Contains(p)) return i;
        return -1;
    }

    void Render()
    {
        using (Bitmap frame = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(frame)) Draw(g);
            Present(frame);
        }
    }

    void Draw(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        for (int i = 0; i < bubbles.Count; i++) DrawBubble(g, bubbles[i], i == hover);
    }

    void DrawBubble(Graphics g, Bubble b, bool hot)
    {
        float pop = b.Pop.Value;
        if (pop < 0.02f) return;
        float scale = Math.Min(pop, 1.25f) * b.Grow.Value;
        float wobble = Clamp(b.Pop.Velocity * 0.012f + b.Grow.Velocity * 0.05f, -0.2f, 0.2f);

        GraphicsState state = g.Save();
        g.TranslateTransform(origin.X + (b.Target.X - origin.X) * pop, origin.Y + (b.Target.Y - origin.Y) * pop);
        g.ScaleTransform(scale * (1 - wobble), scale * (1 + wobble));

        RectangleF r = new RectangleF(-b.Size.Width / 2, -b.Size.Height / 2, b.Size.Width, b.Size.Height);
        using (GraphicsPath shadow = Capsule(r, 3f * dpi))
        using (GraphicsPath body = Capsule(r, 0f))
        {
            g.FillPath(ShadowBrush, shadow);
            g.FillPath(hot ? HotFill : (b.Secondary ? LightFill : DarkFill), body);
            g.DrawPath(border, body);
        }

        Brush nameBrush = hot || b.Secondary ? NavyText : WhiteText;
        RectangleF text = RectangleF.Inflate(r, -10f * dpi, 0f);
        if (b.Shortcut.Length == 0)
        {
            g.DrawString(b.Label, nameFont, nameBrush, text, Centered);
        }
        else
        {
            g.DrawString(b.Label, nameFont, nameBrush, new RectangleF(text.X, r.Y + 3f * dpi, text.Width, r.Height * 0.55f), Centered);
            g.DrawString(b.Shortcut, shortcutFont, hot ? DimNavyText : CyanText, new RectangleF(text.X, r.Y + r.Height * 0.52f, text.Width, r.Height * 0.4f), Centered);
        }
        g.Restore(state);
    }

    static GraphicsPath Capsule(RectangleF r, float offsetY)
    {
        float d = r.Height;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(r.Left, r.Top + offsetY, d, d, 90, 180);
        path.AddArc(r.Right - d, r.Top + offsetY, d, d, 270, 180);
        path.CloseFigure();
        return path;
    }

    static RectangleF TargetRect(Bubble b)
    {
        return new RectangleF(b.Target.X - b.Size.Width / 2, b.Target.Y - b.Size.Height / 2, b.Size.Width, b.Size.Height);
    }

    static float Clamp(float value, float min, float max)
    {
        return Math.Max(min, Math.Min(max, value));
    }
}

class Bubble
{
    public readonly string Label;
    public readonly string Shortcut;
    public readonly bool Secondary;
    public readonly Action Click;
    public readonly Spring Pop = new Spring(0f);
    public readonly Spring Grow = new Spring(1f);
    public SizeF Size;
    public PointF Target;

    public Bubble(string label, string shortcut, bool secondary, Action click)
    {
        Label = label;
        Shortcut = shortcut;
        Secondary = secondary;
        Click = click;
    }
}

class Spring
{
    public float Value;
    public float Velocity;
    public float Target;

    public Spring(float value)
    {
        Value = value;
        Target = value;
    }

    public bool Update(float dt, float stiffness, float damping, bool animate)
    {
        float before = Value;
        if (animate)
        {
            for (float left = dt; left > 0f; left -= 0.004f)
            {
                float step = Math.Min(left, 0.004f);
                Velocity += ((Target - Value) * stiffness - Velocity * damping) * step;
                Value += Velocity * step;
            }
        }
        if (!animate || (Math.Abs(Target - Value) < 0.0005f && Math.Abs(Velocity) < 0.005f))
        {
            Value = Target;
            Velocity = 0f;
        }
        return Value != before;
    }
}

class ClockStyle
{
    public static readonly ClockStyle[] All =
    {
        new ClockStyle("經典白", Color.FromArgb(250, 247, 240), Color.FromArgb(11, 35, 48), Color.FromArgb(11, 35, 48), Color.FromArgb(25, 165, 200), false),
        new ClockStyle("夜空藍", Color.FromArgb(24, 52, 68), Color.FromArgb(56, 200, 227), Color.FromArgb(240, 246, 248), Color.FromArgb(255, 184, 77), false),
        new ClockStyle("數字鐘", Color.FromArgb(250, 247, 240), Color.FromArgb(11, 35, 48), Color.FromArgb(11, 35, 48), Color.FromArgb(25, 165, 200), true),
    };

    public readonly string Name;
    public readonly Color Face;
    public readonly Color Ticks;
    public readonly Color Hands;
    public readonly Color Accent;
    public readonly bool Digital;

    ClockStyle(string name, Color face, Color ticks, Color hands, Color accent, bool digital)
    {
        Name = name;
        Face = face;
        Ticks = ticks;
        Hands = hands;
        Accent = accent;
        Digital = digital;
    }
}

class Clock
{
    const float Rim = 5f;
    static readonly Brush RimBrush = new SolidBrush(Color.FromArgb(11, 35, 48));
    static readonly ImageAttributes ShadowLook = Shadow(0.22f);
    static readonly StringFormat Centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

    public readonly PointF Center;
    public readonly float Radius;
    public ClockStyle Style = ClockStyle.All[0];
    readonly Font timeFont;
    readonly Font dateFont;

    public Clock(float centerX, float centerY, float radius)
    {
        Center = new PointF(centerX, centerY);
        Radius = radius;
        timeFont = new Font(Fonts.Digits, radius * 0.44f, FontStyle.Bold, GraphicsUnit.Pixel);
        dateFont = new Font(Fonts.Ui, radius * 0.17f, FontStyle.Bold, GraphicsUnit.Pixel);
    }

    public void Draw(Graphics g, DateTime now)
    {
        using (Brush face = new SolidBrush(Style.Face))
        {
            g.FillEllipse(RimBrush, Circle(Radius));
            g.FillEllipse(face, Circle(Radius - Rim));
        }
        if (Style.Digital) DrawDigits(g, now);
        else DrawHands(g, now);
    }

    public void DrawResting(Graphics g, Image layer)
    {
        using (GraphicsPath face = Shape(Radius - Rim))
        {
            g.SetClip(face);
            g.DrawImage(layer, new Rectangle(2, 3, layer.Width, layer.Height), 0, 0, layer.Width, layer.Height, GraphicsUnit.Pixel, ShadowLook);
            g.ResetClip();
        }
        g.DrawImage(layer, 0, 0, layer.Width, layer.Height);
    }

    void DrawHands(Graphics g, DateTime now)
    {
        using (Brush ticks = new SolidBrush(Style.Ticks))
        using (Brush hub = new SolidBrush(Style.Hands))
        using (Brush accent = new SolidBrush(Style.Accent))
        using (Pen major = RoundPen(Style.Ticks, 4.5f))
        using (Pen hour = RoundPen(Style.Hands, 6f))
        using (Pen minute = RoundPen(Style.Hands, 4.5f))
        using (Pen second = RoundPen(Style.Accent, 2f))
        {
            for (int h = 0; h < 12; h++)
            {
                if (h % 3 == 0) g.DrawLine(major, At(h * 30, 0.68f), At(h * 30, 0.80f));
                else g.FillEllipse(ticks, Dot(At(h * 30, 0.76f), 2.3f));
            }
            Hand(g, hour, (now.Hour % 12 + now.Minute / 60f) * 30, 0.42f, 0f);
            Hand(g, minute, (now.Minute + now.Second / 60f) * 6, 0.62f, 0f);
            Hand(g, second, now.Second * 6, 0.70f, 0.16f);
            g.FillEllipse(hub, Dot(Center, 5.5f));
            g.FillEllipse(accent, Dot(Center, 2.2f));
        }
    }

    void DrawDigits(Graphics g, DateTime now)
    {
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using (Brush ink = new SolidBrush(Style.Hands))
        using (Brush accent = new SolidBrush(Style.Accent))
        {
            g.DrawString(now.ToString("HH:mm"), timeFont, ink, new RectangleF(Center.X - Radius, Center.Y - Radius * 0.14f, Radius * 2, Radius * 0.5f), Centered);
            g.DrawString(now.ToString("M/d ddd"), dateFont, accent, new RectangleF(Center.X - Radius, Center.Y + Radius * 0.38f, Radius * 2, Radius * 0.26f), Centered);
        }
    }

    void Hand(Graphics g, Pen pen, float degrees, float length, float tail)
    {
        g.DrawLine(pen, At(degrees + 180, tail), At(degrees, length));
    }

    PointF At(float degrees, float fraction)
    {
        double angle = degrees * Math.PI / 180;
        return new PointF(Center.X + (float)Math.Sin(angle) * Radius * fraction, Center.Y - (float)Math.Cos(angle) * Radius * fraction);
    }

    RectangleF Circle(float radius)
    {
        return Dot(Center, radius);
    }

    GraphicsPath Shape(float radius)
    {
        GraphicsPath path = new GraphicsPath();
        path.AddEllipse(Circle(radius));
        return path;
    }

    static RectangleF Dot(PointF center, float radius)
    {
        return new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);
    }

    static Pen RoundPen(Color color, float width)
    {
        return new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
    }

    static ImageAttributes Shadow(float strength)
    {
        ImageAttributes attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix(new[]
        {
            new float[] { 0, 0, 0, 0, 0 },
            new float[] { 0, 0, 0, 0, 0 },
            new float[] { 0, 0, 0, 0, 0 },
            new float[] { 0, 0, 0, strength, 0 },
            new float[] { 0, 0, 0, 0, 1 },
        }));
        return attributes;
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

class Eye
{
    const float PupilRadius = 8f;
    const float ReachX = 13f;
    const float ReachUp = 7f;
    const float ReachDown = 8f;
    const float Ease = 0.3f;
    static readonly Brush IrisBrush = new SolidBrush(Color.FromArgb(56, 200, 227));
    static readonly Brush PupilBrush = new SolidBrush(Color.FromArgb(11, 35, 48));

    public readonly PointF Center;
    readonly RectangleF socket;
    PointF offset;

    public Eye(float x, float y, float width, float height, float centerX, float centerY)
    {
        socket = new RectangleF(x, y, width, height);
        Center = new PointF(centerX, centerY);
    }

    public bool LookAt(float dx, float dy, float nearDistance)
    {
        float distance = (float)Math.Sqrt(dx * dx + dy * dy);
        float k = distance < 1f ? 0f : Math.Min(1f, distance / nearDistance) / distance;
        float targetX = dx * k * ReachX;
        float targetY = dy * k * (dy < 0 ? ReachUp : ReachDown);
        float x = offset.X + (targetX - offset.X) * Ease;
        float y = offset.Y + (targetY - offset.Y) * Ease;
        if (Math.Abs(x - offset.X) < 0.01f && Math.Abs(y - offset.Y) < 0.01f) return false;
        offset = new PointF(x, y);
        return true;
    }

    public void Draw(Graphics g)
    {
        g.FillRectangle(IrisBrush, socket);
        g.FillEllipse(PupilBrush, Center.X + offset.X - PupilRadius, Center.Y + offset.Y - PupilRadius, PupilRadius * 2, PupilRadius * 2);
    }
}

class MenuEntry
{
    public readonly string Name;
    public readonly string Action;

    public MenuEntry(string name, string action)
    {
        Name = name;
        Action = action;
    }

    public bool IsSeparator
    {
        get { return Name == null; }
    }
}

static class MenuFile
{
    static readonly string FilePath = Path.Combine(Application.StartupPath, "選單.txt");

    static readonly string[] DefaultLines =
    {
        "# ============================================================",
        "#  喵捷鍵的選單",
        "#  改完按「存檔」，下次點A羅喵就會看到新選單，不用重開。",
        "# ============================================================",
        "#",
        "#  每一行的寫法：   選單上顯示的名字 = 要做的事",
        "#",
        "#  ★ 最前面的 4 個項目，會變成從A羅喵頭上彈出來的泡泡按鈕，",
        "#    請放最常用的，名字建議 2～4 個字。",
        "#    其他項目都會收在泡泡「更多…」裡面。",
        "#",
        "#  「要做的事」可以寫三種：",
        "#",
        "#   1. 快捷鍵：用 + 把按鍵連起來",
        "#        例如  Win+Shift+S    Ctrl+C    Alt+F4",
        "#        可用按鍵：Win  Ctrl  Alt  Shift  A~Z  0~9  F1~F12",
        "#                  Enter  Esc  Tab  Space  Up  Down  Left  Right",
        "#                  Home  End  PgUp  PgDn  Del  Backspace  PrtSc",
        "#                  Mute  VolumeUp  VolumeDown  PlayPause",
        "#                  以及符號  .  ,  ;  /  -  =  [  ]",
        "#",
        "#   2. 網址（用預設瀏覽器打開）",
        "#        例如  https://www.google.com",
        "#      指定用 Chrome 打開：在網址前面加 chrome 和一個空格",
        "#        例如  chrome https://www.youtube.com",
        "#",
        "#   3. 程式、檔案或資料夾",
        "#        例如  notepad",
        @"#              C:\Users\Public\Desktop",
        @"#              ""C:\Program Files\Google\Chrome\Application\chrome.exe""",
        "#        （路徑裡有空格時，請用英文雙引號 \" 把整個路徑包起來）",
        "#",
        "#   4. 處理「選取的文字」：先在任何程式裡選取一段文字，再點這個項目",
        "#        朗讀                          用 AivisSpeech 朗讀（請先打開 AivisSpeech）",
        "#        朗讀 Anneli                   指定聲音：寫 AivisSpeech 裡看到的名字",
        "#        朗讀 http://127.0.0.1:50021   改用 VOICEVOX 等相容的朗讀引擎",
        "#        https://www.google.com/search?q={選取}   網址裡的 {選取} 會換成選取的文字",
        "#        POST http://127.0.0.1:8000/api {\"text\": \"{選取}\"}   把文字送到本機 API",
        "#        GET http://127.0.0.1:8000/api?q={選取}",
        "#      朗讀時再點一次「朗讀」就會停止。",
        "#",
        "#  其他：",
        "#   - 單獨一行寫 ---  會變成「更多…」清單裡的分隔線",
        "#   - 開頭是 #  的行只是說明，不會出現在選單上",
        "#   - 想恢復成預設選單：刪掉這個檔案，再點一次A羅喵就會重新產生",
        "#",
        "# ============================================================",
        "",
        "截圖          = Win+Shift+S",
        "剪貼簿        = Win+V",
        "表情符號      = Win+.",
        "顯示桌面      = Win+D",
        "---",
        "全螢幕截圖（存到圖片）  = Win+PrtSc",
        "截取目前視窗（複製）    = Alt+PrtSc",
        "---",
        "檔案總管                = Win+E",
        "下載資料夾              = explorer shell:Downloads",
        "工作管理員              = Ctrl+Shift+Esc",
        "Windows 設定            = Win+I",
        "鎖定電腦                = rundll32.exe user32.dll,LockWorkStation",
        "---",
        "小算盤                  = calc",
        "記事本                  = notepad",
        "Google 搜尋             = https://www.google.com",
        "---",
        "搜尋選取的文字          = https://www.google.com/search?q={選取}",
        "翻譯選取的文字          = https://translate.google.com/?sl=auto&tl=zh-TW&text={選取}",
    };

    public static List<MenuEntry> Load()
    {
        List<MenuEntry> entries = new List<MenuEntry>();
        try
        {
            EnsureExists();
            foreach (string raw in ReadLines())
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                if (line.StartsWith("---"))
                {
                    entries.Add(new MenuEntry(null, null));
                    continue;
                }
                int split = line.IndexOfAny(new[] { '=', '＝' });
                if (split <= 0) continue;
                string name = line.Substring(0, split).Trim();
                string action = line.Substring(split + 1).Trim();
                if (name.Length > 0 && action.Length > 0) entries.Add(new MenuEntry(name, action));
            }
        }
        catch (Exception ex)
        {
            Ui.Error("讀取「選單.txt」時出了問題：\n" + ex.Message);
        }
        return entries;
    }

    public static void Edit()
    {
        EnsureExists();
        Process.Start("notepad.exe", "\"" + FilePath + "\"");
    }

    static void EnsureExists()
    {
        if (!File.Exists(FilePath)) File.WriteAllLines(FilePath, DefaultLines, new UTF8Encoding(true));
    }

    static string[] ReadLines()
    {
        byte[] bytes = File.ReadAllBytes(FilePath);
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            text = Encoding.Default.GetString(bytes);
        }
        return text.TrimStart('\uFEFF').Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
    }
}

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

static class Selection
{
    public static string Copy()
    {
        DataObject saved = Backup();
        uint before = Native.GetClipboardSequenceNumber();
        Hotkey.Send(new List<Keys> { Keys.ControlKey, Keys.C });
        for (int i = 0; i < 30 && Native.GetClipboardSequenceNumber() == before; i++) Thread.Sleep(20);
        string text = Native.GetClipboardSequenceNumber() == before ? null : ReadText();
        Restore(saved);
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    static string ReadText()
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                return Clipboard.ContainsText() ? Clipboard.GetText() : null;
            }
            catch (ExternalException)
            {
                Thread.Sleep(30);
            }
        }
        return null;
    }

    static DataObject Backup()
    {
        DataObject copy = new DataObject();
        try
        {
            IDataObject current = Clipboard.GetDataObject();
            if (current == null) return copy;
            foreach (string format in current.GetFormats(false))
            {
                try
                {
                    object data = current.GetData(format, false);
                    if (data != null) copy.SetData(format, false, data);
                }
                catch (Exception)
                {
                }
            }
        }
        catch (ExternalException)
        {
        }
        return copy;
    }

    static void Restore(DataObject saved)
    {
        try
        {
            if (saved.GetFormats(false).Length > 0) Clipboard.SetDataObject(saved, true, 10, 30);
            else Clipboard.Clear();
        }
        catch (ExternalException)
        {
        }
    }
}

static class Speech
{
    const string DefaultEngine = "http://127.0.0.1:10101";
    static int generation;
    static volatile bool running;
    static volatile SoundPlayer player;

    public static bool Running
    {
        get { return running; }
    }

    public static bool Match(string action, out string options)
    {
        return Verb.Is(action, "朗讀", out options) || Verb.Is(action, "speak", out options);
    }

    public static void Stop()
    {
        Interlocked.Increment(ref generation);
        running = false;
        SoundPlayer current = player;
        if (current != null) current.Stop();
    }

    public static void Speak(string options, string text)
    {
        string engine = DefaultEngine;
        string voice = "";
        foreach (string part in options.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.StartsWith("http", StringComparison.OrdinalIgnoreCase)) engine = part.TrimEnd('/');
            else voice = (voice + " " + part).Trim();
        }

        int ticket = Interlocked.Increment(ref generation);
        running = true;
        Http.InBackground(delegate
        {
            try
            {
                using (WebClient web = Http.Client(engine))
                {
                    string speaker = SpeakerId(web, engine, voice);
                    foreach (string sentence in Sentences(text))
                    {
                        if (!Current(ticket)) return;
                        string query = web.UploadString(engine + "/audio_query?speaker=" + speaker + "&text=" + Uri.EscapeDataString(sentence), "");
                        web.Headers[HttpRequestHeader.ContentType] = "application/json";
                        byte[] wav = web.UploadData(engine + "/synthesis?speaker=" + speaker, Encoding.UTF8.GetBytes(query));
                        if (!Current(ticket)) return;
                        using (SoundPlayer sound = new SoundPlayer(new MemoryStream(wav)))
                        {
                            player = sound;
                            sound.PlaySync();
                            player = null;
                        }
                    }
                }
            }
            finally
            {
                if (Current(ticket)) running = false;
            }
        }, "沒辦法朗讀。\n朗讀引擎：" + engine + "\n（預設是 AivisSpeech，請先把 AivisSpeech 打開）");
    }

    static bool Current(int ticket)
    {
        return Thread.VolatileRead(ref generation) == ticket;
    }

    static string SpeakerId(WebClient web, string engine, string voice)
    {
        int id;
        if (int.TryParse(voice, out id)) return voice;
        JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        foreach (Dictionary<string, object> speaker in (object[])json.DeserializeObject(web.DownloadString(engine + "/speakers")))
        {
            foreach (Dictionary<string, object> style in (object[])speaker["styles"])
            {
                string label = speaker["name"] + "/" + style["name"];
                if (voice.Length == 0 || label.IndexOf(voice, StringComparison.OrdinalIgnoreCase) >= 0) return Convert.ToString(style["id"]);
            }
        }
        throw new InvalidOperationException(voice.Length == 0 ? "朗讀引擎裡沒有任何聲音。" : "朗讀引擎裡找不到聲音「" + voice + "」。");
    }

    static IEnumerable<string> Sentences(string text)
    {
        StringBuilder chunk = new StringBuilder();
        foreach (char c in text)
        {
            chunk.Append(c);
            bool end = "。！？!?\n".IndexOf(c) >= 0;
            if ((end && chunk.Length >= 20) || chunk.Length >= 200)
            {
                string sentence = chunk.ToString().Trim();
                if (sentence.Length > 0) yield return sentence;
                chunk.Clear();
            }
        }
        string last = chunk.ToString().Trim();
        if (last.Length > 0) yield return last;
    }
}

class ApiCall
{
    readonly string method;
    readonly string url;
    readonly string body;

    ApiCall(string method, string url, string body)
    {
        this.method = method;
        this.url = url;
        this.body = body;
    }

    public static ApiCall Parse(string action)
    {
        string rest;
        string method = Verb.Is(action, "POST", out rest) ? "POST" : (Verb.Is(action, "GET", out rest) ? "GET" : null);
        if (method == null || rest.Length == 0) return null;
        int space = rest.IndexOf(' ');
        string url = space > 0 ? rest.Substring(0, space) : rest;
        string body = space > 0 ? rest.Substring(space + 1).Trim() : (method == "POST" ? "{選取}" : "");
        return new ApiCall(method, url, body);
    }

    public bool NeedsText
    {
        get { return Placeholder.In(url) || Placeholder.In(body); }
    }

    public void Send(string text)
    {
        string shape = Placeholder.Fill(body, "").Trim();
        bool json = shape.StartsWith("{") || shape.StartsWith("[");
        string target = text == null ? url : Placeholder.Fill(url, Uri.EscapeDataString(text));
        string content = text == null ? body : Placeholder.Fill(body, json ? Http.JsonText(text) : text);
        Http.InBackground(delegate
        {
            using (WebClient web = Http.Client(target))
            {
                if (method == "GET")
                {
                    web.DownloadData(target);
                    return;
                }
                web.Headers[HttpRequestHeader.ContentType] = json ? "application/json; charset=utf-8" : "text/plain; charset=utf-8";
                web.UploadData(target, "POST", Encoding.UTF8.GetBytes(content));
            }
        }, "沒辦法送出到 " + target);
    }
}

static class Http
{
    public static WebClient Client(string url)
    {
        WebClient web = new WebClient { Encoding = Encoding.UTF8 };
        Uri uri;
        if (Uri.TryCreate(url, UriKind.Absolute, out uri) && uri.IsLoopback) web.Proxy = null;
        return web;
    }

    public static void InBackground(Action work, string failure)
    {
        SynchronizationContext ui = SynchronizationContext.Current ?? new SynchronizationContext();
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                work();
            }
            catch (Exception ex)
            {
                ui.Post(delegate { Ui.Error(failure + "\n\n" + Describe(ex)); }, null);
            }
        });
    }

    public static string JsonText(string text)
    {
        string quoted = new JavaScriptSerializer().Serialize(text);
        return quoted.Substring(1, quoted.Length - 2);
    }

    static string Describe(Exception ex)
    {
        WebException web = ex as WebException;
        if (web == null) return ex.Message;
        HttpWebResponse response = web.Response as HttpWebResponse;
        if (response != null) return "對方回應錯誤：" + (int)response.StatusCode + " " + response.StatusDescription;
        return "連不上，請確認它已經開啟。（" + web.Status + "）";
    }
}

static class Launcher
{
    public static void Open(string action)
    {
        string s = Environment.ExpandEnvironmentVariables(action);
        string file = s;
        string arguments = "";
        if (s.StartsWith("\""))
        {
            int end = s.IndexOf('"', 1);
            if (end > 0)
            {
                file = s.Substring(1, end - 1);
                arguments = s.Substring(end + 1).Trim();
            }
        }
        else if (!File.Exists(s) && !Directory.Exists(s))
        {
            int space = s.IndexOf(' ');
            if (space > 0)
            {
                file = s.Substring(0, space);
                arguments = s.Substring(space + 1).Trim();
            }
        }

        try
        {
            Process process = Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = true });
            if (process != null) process.Dispose();
        }
        catch (Exception)
        {
            Ui.Error("沒辦法執行「" + action + "」。\n\n"
                + "如果它是快捷鍵：請檢查按鍵名稱有沒有拼錯（例如 Ctrl、Shift、Alt、Win）。\n"
                + "如果它是程式、檔案或網址：請確認路徑或網址正確。\n\n"
                + "點A羅喵 →「更多…」→「編輯選單…」就可以修改。");
        }
    }
}

static class Settings
{
    const string AppKey = @"Software\Pawcut";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "Pawcut";

    public static int GetInt(string name, int fallback)
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AppKey))
        {
            object value = key == null ? null : key.GetValue(name);
            return value is int ? (int)value : fallback;
        }
    }

    public static void SetInt(string name, int value)
    {
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AppKey))
            key.SetValue(name, value, RegistryValueKind.DWord);
    }

    public static bool AutoStart
    {
        get
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                return key != null && key.GetValue(RunName) != null;
        }
        set
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (value) key.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
                else key.DeleteValue(RunName, false);
            }
        }
    }

    public static void RefreshAutoStart()
    {
        if (AutoStart) AutoStart = true;
    }
}

static class Ui
{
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
            + "原始碼：資料夾裡的 src\\Pawcut.cs\n\n"
            + "本程式不提供任何擔保。",
            "關於喵捷鍵", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}

static class Native
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BLENDFUNCTION
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool ReleaseCapture();
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extraInfo);
    [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint mapType);
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(int action, int param, out bool value, int winIni);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hWnd, IntPtr hdcDst, IntPtr pptDst, ref Size psize, IntPtr hdcSrc, ref Point pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);

    public static bool AnimationsEnabled()
    {
        bool enabled;
        return !SystemParametersInfo(0x1042, 0, out enabled, 0) || enabled;
    }

    public static void Present(IntPtr hWnd, Bitmap frame)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memoryDc = CreateCompatibleDC(screenDc);
        IntPtr bitmap = frame.GetHbitmap(Color.FromArgb(0));
        IntPtr previous = SelectObject(memoryDc, bitmap);
        Size size = frame.Size;
        Point origin = Point.Empty;
        BLENDFUNCTION blend = new BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = 1 };
        UpdateLayeredWindow(hWnd, screenDc, IntPtr.Zero, ref size, memoryDc, ref origin, 0, ref blend, 2);
        SelectObject(memoryDc, previous);
        DeleteObject(bitmap);
        DeleteDC(memoryDc);
        ReleaseDC(IntPtr.Zero, screenDc);
    }
}
