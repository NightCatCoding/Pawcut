// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;

class MenuEntry
{
    public readonly string Name;
    public readonly string Action;

    public MenuEntry(string name, string action)
    {
        Name = name;
        Action = action;
    }

    public bool IsSeparator
    {
        get { return Name == null; }
    }
}

static class MenuFile
{
    static readonly string FilePath = Path.Combine(Application.StartupPath, "選單.txt");

    static readonly string[] DefaultLines =
    {
        "# ============================================================",
        "#  喵捷鍵的選單",
        "#  改完按「存檔」，下次點A羅喵就會看到新選單，不用重開。",
        "# ============================================================",
        "#",
        "#  每一行的寫法：   選單上顯示的名字 = 要做的事",
        "#",
        "#  ★ 最前面的 4 個項目，會變成從A羅喵頭上彈出來的泡泡按鈕，",
        "#    請放最常用的，名字建議 2～4 個字。",
        "#    其他項目都會收在泡泡「更多…」裡面。",
        "#",
        "#  「要做的事」可以寫三種：",
        "#",
        "#   1. 快捷鍵：用 + 把按鍵連起來",
        "#        例如  Win+Shift+S    Ctrl+C    Alt+F4",
        "#        可用按鍵：Win  Ctrl  Alt  Shift  A~Z  0~9  F1~F12",
        "#                  Enter  Esc  Tab  Space  Up  Down  Left  Right",
        "#                  Home  End  PgUp  PgDn  Del  Backspace  PrtSc",
        "#                  Mute  VolumeUp  VolumeDown  PlayPause",
        "#                  以及符號  .  ,  ;  /  -  =  [  ]",
        "#",
        "#   2. 網址（用預設瀏覽器打開）",
        "#        例如  https://www.google.com",
        "#      指定用 Chrome 打開：在網址前面加 chrome 和一個空格",
        "#        例如  chrome https://www.youtube.com",
        "#",
        "#   3. 程式、檔案或資料夾",
        "#        例如  notepad",
        @"#              C:\Users\Public\Desktop",
        @"#              ""C:\Program Files\Google\Chrome\Application\chrome.exe""",
        "#        （路徑裡有空格時，請用英文雙引號 \" 把整個路徑包起來）",
        "#",
        "#   4. 處理「選取的文字」：先在任何程式裡選取一段文字，再點這個項目",
        "#        朗讀                          用 AivisSpeech 朗讀（請先打開 AivisSpeech）",
        "#        朗讀 Anneli                   指定聲音：寫 AivisSpeech 裡看到的名字",
        "#        朗讀 http://127.0.0.1:50021   改用 VOICEVOX 等相容的朗讀引擎",
        "#        https://www.google.com/search?q={選取}   網址裡的 {選取} 會換成選取的文字",
        "#        POST http://127.0.0.1:8000/api {\"text\": \"{選取}\"}   把文字送到本機 API",
        "#        GET http://127.0.0.1:8000/api?q={選取}",
        "#      朗讀時再點一次「朗讀」就會停止。",
        "#",
        "#   5. 擷取畫面（檔案會存到「圖片\\喵捷鍵」資料夾）",
        "#        長截圖        框選可以捲動的內容，自動往下捲並拼成一張長圖（按 Esc 可提早停止）",
        "#        錄影          框選範圍錄成 MP4（不含聲音），點一下貓咪就停止",
        "#        錄影 gif      改存成 GIF 動畫（最長 60 秒）",
        "#",
        "#  其他：",
        "#   - 單獨一行寫 ---  會變成「更多…」清單裡的分隔線",
        "#   - 開頭是 #  的行只是說明，不會出現在選單上",
        "#   - 想恢復成預設選單：刪掉這個檔案，再點一次A羅喵就會重新產生",
        "#",
        "# ============================================================",
        "",
        "截圖          = Win+Shift+S",
        "剪貼簿        = Win+V",
        "表情符號      = Win+.",
        "顯示桌面      = Win+D",
        "---",
        "全螢幕截圖（存到圖片）  = Win+PrtSc",
        "截取目前視窗（複製）    = Alt+PrtSc",
        "長截圖（可捲動）        = 長截圖",
        "錄影（MP4）             = 錄影",
        "錄成 GIF 動畫           = 錄影 gif",
        "---",
        "檔案總管                = Win+E",
        "下載資料夾              = explorer shell:Downloads",
        "工作管理員              = Ctrl+Shift+Esc",
        "Windows 設定            = Win+I",
        "鎖定電腦                = rundll32.exe user32.dll,LockWorkStation",
        "---",
        "小算盤                  = calc",
        "記事本                  = notepad",
        "Google 搜尋             = https://www.google.com",
        "---",
        "搜尋選取的文字          = https://www.google.com/search?q={選取}",
        "翻譯選取的文字          = https://translate.google.com/?sl=auto&tl=zh-TW&text={選取}",
    };

    public static List<MenuEntry> Load()
    {
        List<MenuEntry> entries = new List<MenuEntry>();
        try
        {
            EnsureExists();
            foreach (string raw in ReadLines())
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                if (line.StartsWith("---"))
                {
                    entries.Add(new MenuEntry(null, null));
                    continue;
                }
                int split = line.IndexOfAny(new[] { '=', '＝' });
                if (split <= 0) continue;
                string name = line.Substring(0, split).Trim();
                string action = line.Substring(split + 1).Trim();
                if (name.Length > 0 && action.Length > 0) entries.Add(new MenuEntry(name, action));
            }
        }
        catch (Exception ex)
        {
            Ui.Error("讀取「選單.txt」時出了問題：\n" + ex.Message);
        }
        return entries;
    }

    public static void Edit()
    {
        EnsureExists();
        Process.Start("notepad.exe", "\"" + FilePath + "\"");
    }

    static void EnsureExists()
    {
        if (!File.Exists(FilePath)) File.WriteAllLines(FilePath, DefaultLines, new UTF8Encoding(true));
    }

    static string[] ReadLines()
    {
        byte[] bytes = File.ReadAllBytes(FilePath);
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            text = Encoding.Default.GetString(bytes);
        }
        return text.TrimStart('\uFEFF').Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
    }
}
