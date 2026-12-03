// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System.Drawing;
using System.Windows.Forms;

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
