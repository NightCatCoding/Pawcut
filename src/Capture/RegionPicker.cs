// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Drawing;
using System.Windows.Forms;

class RegionPicker : Form
{
    readonly Bitmap screen;
    readonly Bitmap dimmed;
    readonly string hint;
    readonly Action<Rectangle> picked;
    readonly Font font;
    Point start;
    Rectangle selection;
    bool dragging;

    RegionPicker(string hint, Action<Rectangle> picked)
    {
        this.hint = hint;
        this.picked = picked;
        Rectangle all = SystemInformation.VirtualScreen;
        screen = ScreenGrab.Shot(all, false);
        dimmed = new Bitmap(screen);
        using (Graphics g = Graphics.FromImage(dimmed))
        using (Brush shade = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
            g.FillRectangle(shade, 0, 0, all.Width, all.Height);
        font = new Font(Fonts.Ui, 16f * Ui.Scale, FontStyle.Bold, GraphicsUnit.Pixel);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Bounds = all;
        Cursor = Cursors.Cross;
        DoubleBuffered = true;
        KeyPreview = true;
    }

    public static void Pick(string hint, Action<Rectangle> picked)
    {
        RegionPicker picker = new RegionPicker(hint, picked);
        picker.Show();
        picker.Activate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.DrawImage(dimmed, 0, 0, dimmed.Width, dimmed.Height);
        if (selection.Width > 0 && selection.Height > 0)
        {
            g.DrawImage(screen, selection, selection, GraphicsUnit.Pixel);
            using (Pen pen = new Pen(Ui.Cyan, 2f)) g.DrawRectangle(pen, selection);
            Label(g, selection.Width + " × " + selection.Height, new Point(selection.Left, Math.Max(0, selection.Top - font.Height - 16)));
        }
        else if (!dragging)
        {
            Rectangle primary = Screen.PrimaryScreen.Bounds;
            Size size = TextRenderer.MeasureText(hint, font);
            Label(g, hint, new Point(primary.Left - Left + (primary.Width - size.Width) / 2, primary.Top - Top + 48));
        }
    }

    void Label(Graphics g, string text, Point at)
    {
        Size size = TextRenderer.MeasureText(text, font);
        Rectangle box = new Rectangle(at.X, at.Y, size.Width + 24, size.Height + 12);
        using (Brush back = new SolidBrush(Color.FromArgb(225, Ui.Navy))) g.FillRectangle(back, box);
        TextRenderer.DrawText(g, text, font, box, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            Close();
            return;
        }
        dragging = true;
        start = e.Location;
        selection = Rectangle.Empty;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!dragging) return;
        Rectangle old = selection;
        selection = Rectangle.FromLTRB(Math.Min(start.X, e.X), Math.Min(start.Y, e.Y), Math.Max(start.X, e.X), Math.Max(start.Y, e.Y));
        Invalidate(Rectangle.Inflate(Rectangle.Union(old, selection), 8, font.Height + 40));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!dragging) return;
        dragging = false;
        Rectangle chosen = selection.Width < 8 || selection.Height < 8
            ? Screen.FromPoint(PointToScreen(e.Location)).Bounds
            : new Rectangle(selection.X + Left, selection.Y + Top, selection.Width, selection.Height);
        Close();
        picked(chosen);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        screen.Dispose();
        dimmed.Dispose();
        font.Dispose();
    }
}
