// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

static class Speech
{
    const string DefaultEngine = "http://127.0.0.1:10101";
    static int generation;
    static volatile bool running;
    static volatile SoundPlayer player;

    public static bool Running
    {
        get { return running; }
    }

    public static bool Match(string action, out string options)
    {
        return Verb.Is(action, "朗讀", out options) || Verb.Is(action, "speak", out options);
    }

    public static void Stop()
    {
        Interlocked.Increment(ref generation);
        running = false;
        SoundPlayer current = player;
        if (current != null) current.Stop();
    }

    public static void Speak(string options, string text)
    {
        string engine = DefaultEngine;
        string voice = "";
        foreach (string part in options.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.StartsWith("http", StringComparison.OrdinalIgnoreCase)) engine = part.TrimEnd('/');
            else voice = (voice + " " + part).Trim();
        }

        int ticket = Interlocked.Increment(ref generation);
        running = true;
        Background.Run(delegate
        {
            try
            {
                using (WebClient web = Http.Client(engine))
                {
                    string speaker = SpeakerId(web, engine, voice);
                    foreach (string sentence in Sentences(text))
                    {
                        if (!Current(ticket)) return;
                        string query = web.UploadString(engine + "/audio_query?speaker=" + speaker + "&text=" + Uri.EscapeDataString(sentence), "");
                        web.Headers[HttpRequestHeader.ContentType] = "application/json";
                        byte[] wav = web.UploadData(engine + "/synthesis?speaker=" + speaker, Encoding.UTF8.GetBytes(query));
                        if (!Current(ticket)) return;
                        using (SoundPlayer sound = new SoundPlayer(new MemoryStream(wav)))
                        {
                            player = sound;
                            sound.PlaySync();
                            player = null;
                        }
                    }
                }
            }
            finally
            {
                if (Current(ticket)) running = false;
            }
        }, "沒辦法朗讀。\n朗讀引擎：" + engine + "\n（預設是 AivisSpeech，請先把 AivisSpeech 打開）", null);
    }

    static bool Current(int ticket)
    {
        return Thread.VolatileRead(ref generation) == ticket;
    }

    static string SpeakerId(WebClient web, string engine, string voice)
    {
        int id;
        if (int.TryParse(voice, out id)) return voice;
        JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        foreach (Dictionary<string, object> speaker in (object[])json.DeserializeObject(web.DownloadString(engine + "/speakers")))
        {
            foreach (Dictionary<string, object> style in (object[])speaker["styles"])
            {
                string label = speaker["name"] + "/" + style["name"];
                if (voice.Length == 0 || label.IndexOf(voice, StringComparison.OrdinalIgnoreCase) >= 0) return Convert.ToString(style["id"]);
            }
        }
        throw new InvalidOperationException(voice.Length == 0 ? "朗讀引擎裡沒有任何聲音。" : "朗讀引擎裡找不到聲音「" + voice + "」。");
    }

    static IEnumerable<string> Sentences(string text)
    {
        StringBuilder chunk = new StringBuilder();
        foreach (char c in text)
        {
            chunk.Append(c);
            bool end = "。！？!?\n".IndexOf(c) >= 0;
            if ((end && chunk.Length >= 20) || chunk.Length >= 200)
            {
                string sentence = chunk.ToString().Trim();
                if (sentence.Length > 0) yield return sentence;
                chunk.Clear();
            }
        }
        string last = chunk.ToString().Trim();
        if (last.Length > 0) yield return last;
    }
}
