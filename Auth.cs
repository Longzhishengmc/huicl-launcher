using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace MCLauncher
{
    internal sealed class DeviceCodeInfo
    {
        public string UserCode;
        public string DeviceCode;
        public string VerificationUri = "https://www.microsoft.com/link";
        public int ExpiresIn = 900;
        public int Interval = 5;
        public string Message;
    }

    internal sealed class AuthResult
    {
        public string Name;
        public string Uuid;
        public string AccessToken;
        public string RefreshToken;
        public string Xuid;
        public long SavedTicks;

        public bool NeedsRefresh
        {
            get
            {
                if (SavedTicks <= 0) return true;
                DateTime saved = new DateTime(SavedTicks, DateTimeKind.Utc);
                return (DateTime.UtcNow - saved).TotalHours >= 20;
            }
        }
    }

    // 微软设备码登录：Microsoft OAuth -> Xbox Live -> XSTS -> Minecraft 登录 -> 读取档案
    internal static class MsAuth
    {
        private const string ClientId = "c36a9fb6-4f2a-41ff-90bd-ae7cc92031eb";
        private const string DeviceCodeUrl = "https://login.microsoftonline.com/consumers/oauth2/v2.0/devicecode";
        private const string TokenUrl = "https://login.microsoftonline.com/consumers/oauth2/v2.0/token";

        public static async Task<DeviceCodeInfo> StartDeviceCodeAsync()
        {
            string body = "client_id=" + ClientId + "&scope=" + Uri.EscapeDataString("XboxLive.signin offline_access");
            HttpText r = await Net.SendAsync("POST", DeviceCodeUrl, "application/x-www-form-urlencoded", body, null).ConfigureAwait(false);
            var j = Engine.D(Engine.ParseJson(r.Text));
            if (r.Status != 200 || j == null)
                throw new Exception("获取登录代码失败（HTTP " + r.Status + "）：" + Short(r.Text));

            var dc = new DeviceCodeInfo
            {
                UserCode = Engine.S(j, "user_code"),
                DeviceCode = Engine.S(j, "device_code"),
                VerificationUri = Engine.S(j, "verification_uri") ?? "https://www.microsoft.com/link",
                ExpiresIn = (int)Engine.L(j, "expires_in"),
                Interval = (int)Engine.L(j, "interval"),
                Message = Engine.S(j, "message")
            };
            if (string.IsNullOrEmpty(dc.UserCode) || string.IsNullOrEmpty(dc.DeviceCode))
                throw new Exception("登录代码返回异常");
            if (dc.Interval <= 0) dc.Interval = 5;
            if (dc.ExpiresIn <= 0) dc.ExpiresIn = 900;
            return dc;
        }

        public static async Task<AuthResult> WaitForLoginAsync(DeviceCodeInfo dc, CancellationToken ct)
        {
            int interval = dc.Interval;
            DateTime deadline = DateTime.UtcNow.AddSeconds(dc.ExpiresIn);

            while (DateTime.UtcNow < deadline)
            {
                await Task.Delay(interval * 1000, ct).ConfigureAwait(false);

                string body = "grant_type=urn:ietf:params:oauth:grant-type:device_code" +
                              "&client_id=" + ClientId +
                              "&device_code=" + Uri.EscapeDataString(dc.DeviceCode);
                HttpText r = await Net.SendAsync("POST", TokenUrl, "application/x-www-form-urlencoded", body, null).ConfigureAwait(false);
                var j = Engine.D(Engine.ParseJson(r.Text));
                string err = Engine.S(j, "error");

                if (err == null)
                {
                    string access = Engine.S(j, "access_token");
                    string refresh = Engine.S(j, "refresh_token");
                    if (string.IsNullOrEmpty(access)) throw new Exception("登录返回里没有 access_token");
                    return await CompleteLoginAsync(access, refresh).ConfigureAwait(false);
                }
                if (err == "authorization_pending") continue;
                if (err == "slow_down") { interval += 5; continue; }
                if (err == "authorization_declined") throw new Exception("你在微软网页上拒绝了登录。");
                if (err == "expired_token") throw new Exception("登录代码过期了，请重新发起登录。");

                string desc = Engine.S(j, "error_description") ?? err;
                throw new Exception("登录失败：" + desc.Split('\n')[0]);
            }
            throw new Exception("登录超时，请重新发起登录。");
        }

        public static async Task<AuthResult> RefreshAsync(AuthResult old)
        {
            if (old == null || string.IsNullOrEmpty(old.RefreshToken))
                throw new Exception("没有可用的刷新令牌，请重新用微软账号登录。");

            string body = "grant_type=refresh_token&client_id=" + ClientId +
                          "&refresh_token=" + Uri.EscapeDataString(old.RefreshToken) +
                          "&scope=" + Uri.EscapeDataString("XboxLive.signin offline_access");
            HttpText r = await Net.SendAsync("POST", TokenUrl, "application/x-www-form-urlencoded", body, null).ConfigureAwait(false);
            var j = Engine.D(Engine.ParseJson(r.Text));
            string err = Engine.S(j, "error");
            if (err != null)
            {
                string desc = Engine.S(j, "error_description") ?? err;
                throw new Exception("刷新登录失败：" + desc.Split('\n')[0]);
            }
            string access = Engine.S(j, "access_token");
            string refresh = Engine.S(j, "refresh_token") ?? old.RefreshToken;
            if (string.IsNullOrEmpty(access)) throw new Exception("刷新登录没有返回 access_token");
            return await CompleteLoginAsync(access, refresh).ConfigureAwait(false);
        }

        private static async Task<AuthResult> CompleteLoginAsync(string accessToken, string refreshToken)
        {
            // Xbox Live
            string xblBody = "{\"Properties\":{\"AuthMethod\":\"RPS\",\"SiteName\":\"user.auth.xboxlive.com\",\"RpsTicket\":\"d=" +
                             JsonEsc(accessToken) + "\"},\"RelyingParty\":\"http://auth.xboxlive.com\",\"TokenType\":\"JWT\"}";
            HttpText xblR = await Net.SendAsync("POST", "https://user.auth.xboxlive.com/user/authenticate", "application/json", xblBody, null).ConfigureAwait(false);
            var xbl = Engine.D(Engine.ParseJson(xblR.Text));
            string xblToken = xbl != null ? Engine.S(xbl, "Token") : null;
            if (string.IsNullOrEmpty(xblToken)) throw new Exception("Xbox Live 验证失败（HTTP " + xblR.Status + "）");
            string uhs = GetXuiField(xbl, "uhs");

            // XSTS
            string xstsBody = "{\"Properties\":{\"SandboxId\":\"RETAIL\",\"UserTokens\":[\"" + JsonEsc(xblToken) +
                              "\"]},\"RelyingParty\":\"rp://api.minecraftservices.com/\",\"TokenType\":\"JWT\"}";
            HttpText xstsR = await Net.SendAsync("POST", "https://xsts.auth.xboxlive.com/xsts/authorize", "application/json", xstsBody, null).ConfigureAwait(false);
            var xsts = Engine.D(Engine.ParseJson(xstsR.Text));
            string xstsToken = xsts != null ? Engine.S(xsts, "Token") : null;
            if (string.IsNullOrEmpty(xstsToken))
            {
                string xerr = xsts != null ? Engine.S(xsts, "XErr") : null;
                if (xerr == "2148916233") throw new Exception("这个微软账号还没有 Xbox 档案，请先到 xbox.com 登录一次创建档案。");
                if (xerr == "2148916238") throw new Exception("儿童账号需要家长同意后才能登录。");
                if (xerr == "2148916235") throw new Exception("Xbox Live 在你所在地区不可用。");
                throw new Exception("XSTS 验证失败（HTTP " + xstsR.Status + "，" + (xerr ?? "未知") + "）");
            }
            string xuid = GetXuiField(xsts, "xid");
            if (string.IsNullOrEmpty(uhs)) uhs = GetXuiField(xsts, "uhs");

            // Minecraft 登录
            string mcBody = "{\"identityToken\":\"XBL3.0 x=" + JsonEsc(uhs) + ";" + JsonEsc(xstsToken) + "\"}";
            HttpText mcR = await Net.SendAsync("POST", "https://api.minecraftservices.com/authentication/login_with_xbox", "application/json", mcBody, null).ConfigureAwait(false);
            var mc = Engine.D(Engine.ParseJson(mcR.Text));
            string mcToken = mc != null ? Engine.S(mc, "access_token") : null;
            if (string.IsNullOrEmpty(mcToken)) throw new Exception("Minecraft 登录失败（HTTP " + mcR.Status + "）");

            // 档案
            HttpText profR = await Net.SendAsync("GET", "https://api.minecraftservices.com/minecraft/profile", null, null, mcToken).ConfigureAwait(false);
            if (profR.Status == 404)
                throw new Exception("这个微软账号没有 Minecraft Java 版档案（没买游戏，或还没创建档案）。");
            var prof = Engine.D(Engine.ParseJson(profR.Text));
            string name = prof != null ? Engine.S(prof, "name") : null;
            string id = prof != null ? Engine.S(prof, "id") : null;
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(id))
                throw new Exception("读取 Minecraft 档案失败（HTTP " + profR.Status + "）");

            return new AuthResult
            {
                Name = name,
                Uuid = Dashed(id),
                AccessToken = mcToken,
                RefreshToken = refreshToken,
                Xuid = xuid,
                SavedTicks = DateTime.UtcNow.Ticks
            };
        }

        private static string GetXuiField(Dictionary<string, object> j, string field)
        {
            if (j == null) return null;
            var dc = Engine.D(j, "DisplayClaims");
            if (dc == null) return null;
            object xuiObj;
            if (!dc.TryGetValue("xui", out xuiObj)) return null;
            object[] arr = Engine.A(xuiObj);
            if (arr.Length == 0) return null;
            var first = Engine.D(arr[0]);
            return first != null ? Engine.S(first, field) : null;
        }

        private static string Dashed(string id32)
        {
            if (id32.Length == 32)
                return id32.Substring(0, 8) + "-" + id32.Substring(8, 4) + "-" + id32.Substring(12, 4) + "-" +
                       id32.Substring(16, 4) + "-" + id32.Substring(20, 12);
            return id32;
        }

        private static string JsonEsc(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static string Short(string s)
        {
            if (s == null) return "";
            return s.Length > 200 ? s.Substring(0, 200) : s;
        }
    }

    internal static class AccountStore
    {
        public static string PathFor(string gameDir)
        {
            return Path.Combine(gameDir, "mcl_account.json");
        }

        public static AuthResult Load(string gameDir)
        {
            try
            {
                string p = PathFor(gameDir);
                if (!File.Exists(p)) return null;
                var j = Engine.D(Engine.ParseJson(File.ReadAllText(p)));
                if (j == null) return null;
                string name = Engine.S(j, "name");
                if (string.IsNullOrEmpty(name)) return null;
                return new AuthResult
                {
                    Name = name,
                    Uuid = Engine.S(j, "uuid") ?? "",
                    AccessToken = Engine.S(j, "accessToken") ?? "",
                    RefreshToken = Engine.S(j, "refreshToken") ?? "",
                    Xuid = Engine.S(j, "xuid") ?? "",
                    SavedTicks = Engine.L(j, "savedTicks")
                };
            }
            catch { return null; }
        }

        public static void Save(string gameDir, AuthResult a)
        {
            try
            {
                Directory.CreateDirectory(gameDir);
                var d = new Dictionary<string, object>();
                d["name"] = a.Name;
                d["uuid"] = a.Uuid;
                d["accessToken"] = a.AccessToken;
                d["refreshToken"] = a.RefreshToken;
                d["xuid"] = a.Xuid;
                d["savedTicks"] = a.SavedTicks;
                File.WriteAllText(PathFor(gameDir), Engine.Js.Serialize(d));
            }
            catch { }
        }

        public static void Clear(string gameDir)
        {
            try
            {
                string p = PathFor(gameDir);
                if (File.Exists(p)) File.Delete(p);
            }
            catch { }
        }
    }
}
