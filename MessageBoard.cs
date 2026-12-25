using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MCLauncher
{
    internal sealed class BoardMessage
    {
        public string Title = "";
        public string Body = "";
        public string Author = "";
        public string Created = "";
        public string Url = "";
        public string State = "open";
        public int Comments = 0;
    }

    // 留言板：走仓库的 Issues（公开可读；发布时在浏览器里提交）
    internal static class MessageBoard
    {
        public const string IssuesUrl = "https://github.com/Longzhishengmc/huicl-launcher/issues";
        const string IssuesApi = "https://api.github.com/repos/Longzhishengmc/huicl-launcher/issues?state=all&per_page=30&sort=created&direction=desc";

        public static async Task<List<BoardMessage>> FetchAsync()
        {
            var list = new List<BoardMessage>();
            string json = await Net.GetStringAsync(IssuesApi).ConfigureAwait(false);
            foreach (object o in Engine.A(Engine.ParseJson(json)))
            {
                var d = Engine.D(o);
                if (d == null) continue;
                if (d.ContainsKey("pull_request")) continue; // 跳过 PR
                var u = Engine.D(d.ContainsKey("user") ? d["user"] : null);
                string created = Engine.S(d, "created_at") ?? "";
                if (created.Length >= 10) created = created.Substring(0, 10);
                int comments = 0;
                if (d.ContainsKey("comments")) int.TryParse(Convert.ToString(d["comments"]), out comments);
                list.Add(new BoardMessage
                {
                    Title = Engine.S(d, "title") ?? "(无标题)",
                    Body = Engine.S(d, "body") ?? "",
                    Author = u != null ? (Engine.S(u, "login") ?? "") : "",
                    Created = created,
                    Url = Engine.S(d, "html_url") ?? "",
                    State = Engine.S(d, "state") ?? "open",
                    Comments = comments
                });
            }
            return list;
        }

        public static string NewIssueUrl(string nick, string text)
        {
            string title = text.Length > 24 ? text.Substring(0, 24).Replace("\r", " ").Replace("\n", " ") : text.Replace("\r", " ").Replace("\n", " ");
            title = "留言：" + title;
            string from = string.IsNullOrEmpty(nick) ? "一位玩家" : nick;
            string body = text + "\r\n\r\n—— " + from + " · HUICL 启动器 v" + Updater.CurrentVersion;
            return IssuesUrl + "/new?title=" + Uri.EscapeDataString(title) + "&body=" + Uri.EscapeDataString(body);
        }
    }
}
