// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Windows.Forms;

class CatMenu
{
    const int BubbleSlots = 4;
    static readonly int[] SizePercents = { 50, 70, 100, 130 };
    static readonly string[] SizeNames = { "小", "中", "大", "特大" };

    readonly CatWindow cat;
    readonly ArcMenu arc;
    ContextMenuStrip list;

    public CatMenu(CatWindow cat)
    {
        this.cat = cat;
        arc = new ArcMenu(Ui.Scale) { Owner = cat };
    }

    public void Open()
    {
        List<Bubble> bubbles = new List<Bubble>();
        List<MenuEntry> more = new List<MenuEntry>();
        foreach (MenuEntry entry in MenuFile.Load())
        {
            if (!entry.IsSeparator && bubbles.Count < BubbleSlots)
            {
                string action = entry.Action;
                bubbles.Add(new Bubble(entry.Name, Actions.Hint(action), false, delegate { Actions.Run(cat, action); }));
            }
            else if (!entry.IsSeparator || (more.Count > 0 && !more[more.Count - 1].IsSeparator))
            {
                more.Add(entry);
            }
        }
        bubbles.Add(new Bubble("更多…", "", true, delegate { ShowList(more); }));
        arc.Open(cat.Bounds, bubbles);
    }

    void ShowList(List<MenuEntry> entries)
    {
        if (list != null) list.Dispose();
        list = new ContextMenuStrip();

        foreach (MenuEntry entry in entries)
            list.Items.Add(entry.IsSeparator ? (ToolStripItem)new ToolStripSeparator() : CommandItem(entry));
        if (list.Items.Count > 0 && !(list.Items[list.Items.Count - 1] is ToolStripSeparator))
            list.Items.Add(new ToolStripSeparator());

        list.Items.Add("編輯選單…", null, delegate { MenuFile.Edit(); });
        list.Items.Add("打開截圖資料夾", null, delegate { CaptureSession.OpenFolder(); });
        list.Items.Add(Choices("時鐘樣式", Array.ConvertAll(ClockStyle.All, s => s.Name), cat.ClockStyleIndex, cat.ChangeClockStyle));
        list.Items.Add(Choices("大小", SizeNames, Array.IndexOf(SizePercents, cat.SizePercent), i => cat.ChangeSize(SizePercents[i])));

        ToolStripMenuItem autoStart = new ToolStripMenuItem("開機時自動啟動", null, delegate { Settings.AutoStart = !Settings.AutoStart; });
        autoStart.Checked = Settings.AutoStart;
        list.Items.Add(autoStart);

        list.Items.Add("關於喵捷鍵", null, delegate { Ui.About(); });
        list.Items.Add("結束", null, delegate { cat.Close(); });
        list.Show(Cursor.Position);
    }

    ToolStripMenuItem CommandItem(MenuEntry entry)
    {
        string action = entry.Action;
        ToolStripMenuItem item = new ToolStripMenuItem(entry.Name.Replace("&", "&&"));
        item.ShortcutKeyDisplayString = Actions.Hint(action);
        item.Click += delegate { Actions.Run(cat, action); };
        return item;
    }

    static ToolStripMenuItem Choices(string title, string[] names, int selected, Action<int> choose)
    {
        ToolStripMenuItem menu = new ToolStripMenuItem(title);
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            ToolStripMenuItem option = new ToolStripMenuItem(names[i], null, delegate { choose(index); });
            option.Checked = i == selected;
            menu.DropDownItems.Add(option);
        }
        return menu;
    }
}
