// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Diagnostics;
using System.IO;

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
