using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace MCLauncher
{
    internal sealed class SkinInfo
    {
        public string Url;
        public string Variant;
        public byte[] Data;
    }

    // 皮肤接口：读取当前皮肤、上传新皮肤、恢复默认
    internal static class SkinService
    {
        private const string ProfileUrl = "https://api.minecraftservices.com/minecraft/profile";
        private const string SkinUrl = "https://api.minecraftservices.com/minecraft/profile/skins";

        public static async Task<SkinInfo> GetCurrentSkinAsync(string accessToken)
        {
            HttpText r = await Net.SendAsync("GET", ProfileUrl, null, null, accessToken).ConfigureAwait(false);
            if (r.Status == 401) throw new Exception("登录已失效，请重新登录。");
            if (r.Status != 200) throw new Exception("获取皮肤失败（HTTP " + r.Status + "）");

            var j = Engine.D(Engine.ParseJson(r.Text));
            object[] skins = j != null && j.ContainsKey("skins") ? Engine.A(j["skins"]) : new object[0];
            if (skins.Length == 0) return null;

            var first = Engine.D(skins[0]);
            SkinInfo info = new SkinInfo
            {
                Url = Engine.S(first, "url"),
                Variant = Engine.S(first, "variant") ?? "CLASSIC"
            };
            if (!string.IsNullOrEmpty(info.Url))
                info.Data = await Net.GetBytesAsync(info.Url).ConfigureAwait(false);
            return info;
        }

        public static async Task UploadSkinAsync(string accessToken, byte[] png, bool slim)
        {
            string boundary = "----MCL" + Guid.NewGuid().ToString("N");
            byte[] body;
            using (MemoryStream ms = new MemoryStream())
            {
                WriteField(ms, boundary, "variant", slim ? "slim" : "classic");
                WriteFile(ms, boundary, "file", "skin.png", "image/png", png);
                byte[] tail = Encoding.ASCII.GetBytes("--" + boundary + "--\r\n");
                ms.Write(tail, 0, tail.Length);
                body = ms.ToArray();
            }

            HttpText r = await Net.SendBytesAsync("PUT", SkinUrl,
                "multipart/form-data; boundary=" + boundary, body, accessToken).ConfigureAwait(false);
            if (r.Status != 200 && r.Status != 202 && r.Status != 204)
                throw new Exception("上传皮肤失败（HTTP " + r.Status + "）：" + Short(r.Text));
        }

        public static async Task ResetSkinAsync(string accessToken)
        {
            HttpText r = await Net.SendAsync("DELETE", SkinUrl + "/active", null, null, accessToken).ConfigureAwait(false);
            if (r.Status != 200 && r.Status != 202 && r.Status != 204)
                throw new Exception("恢复默认皮肤失败（HTTP " + r.Status + "）");
        }

        private static void WriteField(Stream s, string boundary, string name, string value)
        {
            string t = "--" + boundary + "\r\n" +
                       "Content-Disposition: form-data; name=\"" + name + "\"\r\n\r\n" +
                       value + "\r\n";
            byte[] b = Encoding.UTF8.GetBytes(t);
            s.Write(b, 0, b.Length);
        }

        private static void WriteFile(Stream s, string boundary, string name, string filename, string ctype, byte[] data)
        {
            string t = "--" + boundary + "\r\n" +
                       "Content-Disposition: form-data; name=\"" + name + "\"; filename=\"" + filename + "\"\r\n" +
                       "Content-Type: " + ctype + "\r\n\r\n";
            byte[] b = Encoding.UTF8.GetBytes(t);
            s.Write(b, 0, b.Length);
            s.Write(data, 0, data.Length);
            byte[] crlf = Encoding.ASCII.GetBytes("\r\n");
            s.Write(crlf, 0, crlf.Length);
        }

        private static string Short(string s)
        {
            if (s == null) return "";
            return s.Length > 160 ? s.Substring(0, 160) : s;
        }
    }
}
