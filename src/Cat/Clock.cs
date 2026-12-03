// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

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
    static readonly Brush RimBrush = new SolidBrush(Ui.Navy);
    static readonly ImageAttributes ShadowLook = Shadow(0.22f);
    static readonly StringFormat Centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

    public readonly PointF Center;
    public readonly float Radius;
    public ClockStyle Style = ClockStyle.All[0];
    public string StatusTitle;
    public string StatusNote;
    public Color StatusColor;
    readonly Font timeFont;
    readonly Font dateFont;
    readonly Font bannerFont;

    public Clock(float centerX, float centerY, float radius)
    {
        Center = new PointF(centerX, centerY);
        Radius = radius;
        timeFont = new Font(Fonts.Digits, radius * 0.44f, FontStyle.Bold, GraphicsUnit.Pixel);
        dateFont = new Font(Fonts.Ui, radius * 0.17f, FontStyle.Bold, GraphicsUnit.Pixel);
        bannerFont = new Font(Fonts.Ui, radius * 0.30f, FontStyle.Bold, GraphicsUnit.Pixel);
    }

    public void Draw(Graphics g, DateTime now)
    {
        using (Brush face = new SolidBrush(Style.Face))
        {
            g.FillEllipse(RimBrush, Circle(Radius));
            g.FillEllipse(face, Circle(Radius - Rim));
        }
        if (StatusTitle != null) DrawStatus(g);
        else if (Style.Digital) DrawDigits(g, now);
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

    void DrawStatus(Graphics g)
    {
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using (Brush title = new SolidBrush(StatusColor))
        using (Brush ink = new SolidBrush(Style.Hands))
        {
            g.DrawString(StatusTitle, bannerFont, title, new RectangleF(Center.X - Radius, Center.Y - Radius * 0.14f, Radius * 2, Radius * 0.5f), Centered);
            g.DrawString(StatusNote, dateFont, ink, new RectangleF(Center.X - Radius, Center.Y + Radius * 0.38f, Radius * 2, Radius * 0.26f), Centered);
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
