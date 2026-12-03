// Pawcut (喵捷鍵)
// Copyright (C) 2026 Pawcut contributors
// SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Net;
using System.Threading;

static class Background
{
    public static void Run(Action work, string failure, Action done)
    {
        SynchronizationContext ui = SynchronizationContext.Current ?? new SynchronizationContext();
        ThreadPool.QueueUserWorkItem(delegate
        {
            string error = null;
            try
            {
                work();
            }
            catch (Exception ex)
            {
                error = failure + "\n\n" + Describe(ex);
            }
            ui.Post(delegate
            {
                if (done != null) done();
                if (error != null) Ui.Error(error);
            }, null);
        });
    }

    static string Describe(Exception ex)
    {
        WebException web = ex as WebException;
        if (web == null) return ex.Message;
        HttpWebResponse response = web.Response as HttpWebResponse;
        if (response != null) return "對方回應錯誤：" + (int)response.StatusCode + " " + response.StatusDescription;
        return "連不上，請確認它已經開啟。（" + web.Status + "）";
    }
}
