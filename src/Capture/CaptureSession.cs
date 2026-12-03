// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class CaptureSession
{
    public static void OpenFolder()
    {
        Process.Start("explorer.exe", "\"" + Folder() + "\"");
    }

    public static void StartScrollShot(CatWindow cat)
    {
        RegionPicker.Pick("拖曳框選要往下捲的內容（例如網頁內文），放開後會自動捲動　｜　Esc 取消", delegate(Rectangle region)
        {
            CaptureFrame frame = new CaptureFrame(region);
            frame.SetStatus("長截圖中…　按 Esc 停止", false, null);
            frame.Show();
            cat.SetCapturing(true);
            cat.ShowStatus("長截圖中", "按 Esc 停止", Ui.Red, null, 0);
            Bitmap shot = null;
            string note = null;
            Background.Run(delegate { shot = ScrollShot.Capture(region, out note); }, "長截圖失敗。", delegate
            {
                frame.Close();
                cat.SetCapturing(false);
                if (shot == null)
                {
                    cat.ClearStatus();
                    return;
                }
                string path = NewFile("長截圖", ".png");
                shot.Save(path, ImageFormat.Png);
                try
                {
                    Clipboard.SetImage(shot);
                }
                catch (ExternalException)
                {
                }
                shot.Dispose();
                Finished(cat, path, "已複製，點我打開");
                if (note != null) Ui.Error(note);
            });
        });
    }

    public static void StartRecording(CatWindow cat, bool gif)
    {
        string what = gif ? "錄成 GIF" : "錄影";
        RegionPicker.Pick("拖曳框選要" + what + "的範圍　｜　點一下＝整個螢幕　｜　Esc 取消", delegate(Rectangle region)
        {
            if (!gif) region = new Rectangle(region.X, region.Y, Math.Max(2, region.Width & ~1), Math.Max(2, region.Height & ~1));
            string path = NewFile("錄影", gif ? ".gif" : ".mp4");
            Recorder recorder = new Recorder(region, gif, path);
            CaptureFrame frame = new CaptureFrame(region);
            System.Windows.Forms.Timer ticker = new System.Windows.Forms.Timer { Interval = 250 };
            Action update = delegate
            {
                if (recorder.Stopping)
                {
                    frame.SetStatus("儲存中…", false, null);
                    cat.ShowStatus("儲存中", "請稍候", Ui.Red, null, 0);
                    return;
                }
                string time = Minutes(recorder.Elapsed);
                string label = gif ? "錄 GIF  " + time + " / " + Minutes(Recorder.GifLimit) : "錄影中  " + time;
                frame.SetStatus(label + "　■ 停止", true, recorder.Stop);
                cat.ShowStatus("● " + time, "點我停止", Ui.Red, recorder.Stop, 0);
            };
            ticker.Tick += delegate { update(); };
            cat.SetCapturing(true);
            update();
            frame.Show();
            ticker.Start();
            Background.Run(recorder.Run, what + "失敗。", delegate
            {
                ticker.Dispose();
                frame.Close();
                cat.SetCapturing(false);
                if (recorder.Saved)
                {
                    Finished(cat, path, "點我打開");
                }
                else
                {
                    Discard(path);
                    cat.ClearStatus();
                }
            });
        });
    }

    static void Finished(CatWindow cat, string path, string note)
    {
        cat.ShowStatus("已存檔", note, Ui.Green, delegate { Process.Start("explorer.exe", "/select,\"" + path + "\""); }, 15);
    }

    static string Minutes(TimeSpan time)
    {
        return time.ToString(@"mm\:ss");
    }

    static string Folder()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "喵捷鍵");
        Directory.CreateDirectory(folder);
        return folder;
    }

    static string NewFile(string kind, string extension)
    {
        return Path.Combine(Folder(), kind + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + extension);
    }

    static void Discard(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
