// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

class CaptureFrame : LayeredWindow
{
    static readonly Brush Clear = new SolidBrush(Color.FromArgb(0, 0, 0, 0));
    static readonly StringFormat Centered = new StringFormat
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap
    };

    readonly Rectangle region;
    readonly Font font = new Font(Fonts.Ui, 14f * Ui.Scale, FontStyle.Bold, GraphicsUnit.Pixel);
    string status;
    bool live;
    Action click;
    Rectangle chip;

    public CaptureFrame(Rectangle region)
    {
        this.region = region;
        Text = "喵捷鍵擷取範圍";
    }

    public void SetStatus(string text, bool recording, Action onClick)
    {
        click = onClick;
        if (text == status && recording == live) return;
        status = text;
        live = recording;
        Render();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x08000000;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation
    {
        get { return true; }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ScreenGrab.Exclude(Handle, true);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = click != null && chip.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (click != null && chip.Contains(e.Location)) click();
    }

    void Render()
    {
        Rectangle bounds;
        using (Bitmap frame = Draw(out bounds))
        {
            Bounds = bounds;
            Present(frame);
        }
    }

    Bitmap Draw(out Rectangle bounds)
    {
        float scale = Ui.Scale;
        int halo = Math.Max(1, (int)Math.Round(scale));
        int band = halo * 2 + Math.Max(2, (int)Math.Round(3 * scale));
        int gap = (int)Math.Round(10 * scale);
        int pad = (int)Math.Round(16 * scale);
        int dot = (int)Math.Round(10 * scale);
        int lead = live ? dot + pad / 2 : 0;
        Size text;
        using (Bitmap probe = new Bitmap(1, 1))
        using (Graphics g = Graphics.FromImage(probe))
            text = Size.Ceiling(g.MeasureString(status, font));
        Size pill = new Size(pad * 2 + lead + text.Width, text.Height + (int)Math.Round(14 * scale));

        Rectangle outline = Rectangle.Intersect(Rectangle.Inflate(region, band, band), SystemInformation.VirtualScreen);
        Rectangle screen = Screen.FromRectangle(region).Bounds;
        int x = Math.Max(screen.Left + gap, Math.Min(region.Left + (region.Width - pill.Width) / 2, screen.Right - pill.Width - gap));
        int y = outline.Top - gap - pill.Height;
        if (y < screen.Top) y = outline.Bottom + gap;
        if (y + pill.Height > screen.Bottom) y = outline.Top + band + gap;
        bounds = Rectangle.Union(outline, new Rectangle(x, y, pill.Width, pill.Height));
        Rectangle border = new Rectangle(outline.X - bounds.X, outline.Y - bounds.Y, outline.Width, outline.Height);
        chip = new Rectangle(x - bounds.X, y - bounds.Y, pill.Width, pill.Height);

        Bitmap frame = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(frame))
        {
            using (Brush dark = new SolidBrush(Color.FromArgb(200, Ui.Navy))) g.FillRectangle(dark, border);
            using (Brush cyan = new SolidBrush(Ui.Cyan)) g.FillRectangle(cyan, Rectangle.Inflate(border, -halo, -halo));
            g.CompositingMode = CompositingMode.SourceCopy;
            g.FillRectangle(Clear, Rectangle.Inflate(border, -band, -band));
            g.CompositingMode = CompositingMode.SourceOver;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (GraphicsPath path = Pill(chip))
            using (Brush fill = new SolidBrush(Color.FromArgb(235, Ui.Navy)))
                g.FillPath(fill, path);
            if (live)
                using (Brush red = new SolidBrush(Ui.Red))
                    g.FillEllipse(red, chip.X + pad, chip.Y + (chip.Height - dot) / 2f, dot, dot);
            g.DrawString(status, font, Brushes.White, new RectangleF(chip.X + pad + lead, chip.Y, text.Width, chip.Height), Centered);
        }
        return frame;
    }

    static GraphicsPath Pill(Rectangle r)
    {
        GraphicsPath path = new GraphicsPath();
        path.AddArc(r.X, r.Y, r.Height, r.Height, 90, 180);
        path.AddArc(r.Right - r.Height, r.Y, r.Height, r.Height, 270, 180);
        path.CloseFigure();
        return path;
    }
}
