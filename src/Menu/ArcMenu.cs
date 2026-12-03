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
using System.Windows.Forms;

class ArcMenu : LayeredWindow
{
    const float Stagger = 0.04f;
    static readonly Brush ShadowBrush = new SolidBrush(Color.FromArgb(70, 0, 0, 0));
    static readonly Brush DarkFill = new SolidBrush(Color.FromArgb(240, Ui.Navy));
    static readonly Brush LightFill = new SolidBrush(Color.FromArgb(245, 255, 255, 255));
    static readonly Brush HotFill = new SolidBrush(Ui.Cyan);
    static readonly Brush NavyText = new SolidBrush(Ui.Navy);
    static readonly Brush WhiteText = new SolidBrush(Color.White);
    static readonly Brush CyanText = new SolidBrush(Ui.Cyan);
    static readonly Brush DimNavyText = new SolidBrush(Color.FromArgb(170, Ui.Navy));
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
        border = new Pen(Color.FromArgb(170, Ui.Cyan), 1.5f * dpi);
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
