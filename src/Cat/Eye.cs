// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Drawing;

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
