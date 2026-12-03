// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

class ApiCall
{
    readonly string method;
    readonly string url;
    readonly string body;

    ApiCall(string method, string url, string body)
    {
        this.method = method;
        this.url = url;
        this.body = body;
    }

    public static ApiCall Parse(string action)
    {
        string rest;
        string method = Verb.Is(action, "POST", out rest) ? "POST" : (Verb.Is(action, "GET", out rest) ? "GET" : null);
        if (method == null || rest.Length == 0) return null;
        int space = rest.IndexOf(' ');
        string url = space > 0 ? rest.Substring(0, space) : rest;
        string body = space > 0 ? rest.Substring(space + 1).Trim() : (method == "POST" ? "{選取}" : "");
        return new ApiCall(method, url, body);
    }

    public bool NeedsText
    {
        get { return Placeholder.In(url) || Placeholder.In(body); }
    }

    public void Send(string text)
    {
        string shape = Placeholder.Fill(body, "").Trim();
        bool json = shape.StartsWith("{") || shape.StartsWith("[");
        string target = text == null ? url : Placeholder.Fill(url, Uri.EscapeDataString(text));
        string content = text == null ? body : Placeholder.Fill(body, json ? Http.JsonText(text) : text);
        Background.Run(delegate
        {
            using (WebClient web = Http.Client(target))
            {
                if (method == "GET")
                {
                    web.DownloadData(target);
                    return;
                }
                web.Headers[HttpRequestHeader.ContentType] = json ? "application/json; charset=utf-8" : "text/plain; charset=utf-8";
                web.UploadData(target, "POST", Encoding.UTF8.GetBytes(content));
            }
        }, "沒辦法送出到 " + target, null);
    }
}

static class Http
{
    public static WebClient Client(string url)
    {
        WebClient web = new WebClient { Encoding = Encoding.UTF8 };
        Uri uri;
        if (Uri.TryCreate(url, UriKind.Absolute, out uri) && uri.IsLoopback) web.Proxy = null;
        return web;
    }

    public static string JsonText(string text)
    {
        string quoted = new JavaScriptSerializer().Serialize(text);
        return quoted.Substring(1, quoted.Length - 2);
    }
}
