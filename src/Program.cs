// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("喵捷鍵 Pawcut")]
[assembly: AssemblyProduct("Pawcut")]
[assembly: AssemblyVersion("1.3.0.0")]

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
