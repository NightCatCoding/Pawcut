// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System.Windows.Forms;
using Microsoft.Win32;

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
