// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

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
