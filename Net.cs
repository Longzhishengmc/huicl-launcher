using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MCLauncher
{
    internal sealed class HttpText
    {
        public int Status;
        public string Text;
    }

    // 极简 HTTP 客户端：强制 IPv4（本机 IPv6 不通），HTTPS、重定向、chunked 都自己处理。
    internal static class Net
    {
        static Net()
        {
            int w;
            try { ThreadPool.GetMinThreads(out w, out w); ThreadPool.SetMinThreads(128, 128); } catch { }
        }

        public static Task<string> GetStringAsync(string url)
        {
            return Task.Run(() =>
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    Fetch("GET", url, null, null, null, ms);
                    return Encoding.UTF8.GetString(ms.ToArray());
                }
            });
        }

        public static Task DownloadAsync(string url, string destPath)
        {
            return Task.Run(() =>
            {
                using (FileStream fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536))
                {
                    Fetch("GET", url, null, null, null, fs);
                }
            });
        }

        public static Task<HttpText> SendAsync(string method, string url, string contentType, string body, string bearer)
        {
            return Task.Run(() =>
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] bodyBytes = body != null ? Encoding.UTF8.GetBytes(body) : null;
                    int status = Fetch(method, url, contentType, bodyBytes, bearer, ms);
                    return new HttpText { Status = status, Text = Encoding.UTF8.GetString(ms.ToArray()) };
                }
            });
        }

        public static Task<HttpText> SendBytesAsync(string method, string url, string contentType, byte[] body, string bearer)
        {
            return Task.Run(() =>
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    int status = Fetch(method, url, contentType, body, bearer, ms);
                    return new HttpText { Status = status, Text = Encoding.UTF8.GetString(ms.ToArray()) };
                }
            });
        }

        public static Task<byte[]> GetBytesAsync(string url)
        {
            return Task.Run(() =>
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    Fetch("GET", url, null, null, null, ms);
                    return ms.ToArray();
                }
            });
        }

        private static IPAddress PickIPv4(string host)
        {
            IPAddress ip;
            if (IPAddress.TryParse(host, out ip)) return ip;
            IPAddress[] addrs = Dns.GetHostAddresses(host);
            foreach (IPAddress a in addrs)
                if (a.AddressFamily == AddressFamily.InterNetwork) return a;
            throw new Exception("找不到 IPv4 地址：" + host);
        }

        private static int Fetch(string method, string url, string contentType, byte[] body, string bearer, Stream output)
        {
            string current = url;
            string m = string.IsNullOrEmpty(method) ? "GET" : method;
            byte[] b = body;
            string ct = contentType;
            string auth = bearer;

            for (int redirects = 0; redirects < 6; redirects++)
            {
                Uri uri = new Uri(current);
                bool https = uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase);
                string host = uri.Host;
                int port = uri.Port;

                IPAddress addr = PickIPv4(host);
                using (TcpClient tcp = new TcpClient(AddressFamily.InterNetwork))
                {
                    IAsyncResult ar = tcp.BeginConnect(addr, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(20000)) throw new TimeoutException("连接超时 " + host);
                    tcp.EndConnect(ar);
                    tcp.ReceiveTimeout = 120000;
                    tcp.SendTimeout = 60000;

                    Stream s = tcp.GetStream();
                    SslStream ssl = null;
                    try
                    {
                        if (https)
                        {
                            ssl = new SslStream(s, false, delegate(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors errors)
                            {
                                return errors == SslPolicyErrors.None;
                            });
                            ssl.AuthenticateAsClient(host, null, SslProtocols.Tls12, false);
                            s = ssl;
                        }

                        StringBuilder head = new StringBuilder();
                        head.Append(m).Append(' ').Append(uri.PathAndQuery).Append(" HTTP/1.1\r\n");
                        head.Append("Host: ").Append(host).Append("\r\n");
                        head.Append("User-Agent: MCL/1.0\r\n");
                        head.Append("Accept: */*\r\n");
                        if (!string.IsNullOrEmpty(auth)) head.Append("Authorization: Bearer ").Append(auth).Append("\r\n");
                        if (b != null)
                        {
                            head.Append("Content-Type: ").Append(string.IsNullOrEmpty(ct) ? "application/octet-stream" : ct).Append("\r\n");
                            head.Append("Content-Length: ").Append(b.Length).Append("\r\n");
                        }
                        head.Append("Connection: close\r\n\r\n");

                        byte[] hb = Encoding.ASCII.GetBytes(head.ToString());
                        s.Write(hb, 0, hb.Length);
                        if (b != null && b.Length > 0) s.Write(b, 0, b.Length);
                        s.Flush();

                        BufReader r = new BufReader(s);
                        string statusLine = r.ReadLine();
                        string[] sp = statusLine.Split(' ');
                        if (sp.Length < 2) throw new Exception("响应格式不对：" + statusLine);
                        int code = int.Parse(sp[1]);

                        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        string line;
                        while (!string.IsNullOrEmpty(line = r.ReadLine()))
                        {
                            int ci = line.IndexOf(':');
                            if (ci > 0) headers[line.Substring(0, ci).Trim()] = line.Substring(ci + 1).Trim();
                        }

                        if (code == 301 || code == 302 || code == 303 || code == 307 || code == 308)
                        {
                            string loc;
                            if (!headers.TryGetValue("Location", out loc)) throw new Exception("重定向缺少 Location");
                            Uri next = new Uri(uri, loc);
                            if (!string.Equals(next.Host, uri.Host, StringComparison.OrdinalIgnoreCase)) auth = null;
                            if (m != "GET") { m = "GET"; b = null; ct = null; }
                            current = next.AbsoluteUri;
                            continue;
                        }

                        string te;
                        if (headers.TryGetValue("Transfer-Encoding", out te) && te.IndexOf("chunked", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            ReadChunked(r, output);
                        }
                        else
                        {
                            string cl;
                            if (headers.TryGetValue("Content-Length", out cl))
                            {
                                long left = long.Parse(cl);
                                byte[] buf = new byte[65536];
                                while (left > 0)
                                {
                                    int want = (int)Math.Min(buf.Length, left);
                                    int n = r.Read(buf, 0, want);
                                    if (n <= 0) throw new IOException("连接提前断开");
                                    output.Write(buf, 0, n);
                                    left -= n;
                                }
                            }
                            else
                            {
                                byte[] buf = new byte[65536];
                                int n;
                                while ((n = r.Read(buf, 0, buf.Length)) > 0) output.Write(buf, 0, n);
                            }
                        }
                        output.Flush();
                        return code;
                    }
                    finally
                    {
                        if (ssl != null) { try { ssl.Dispose(); } catch { } }
                    }
                }
            }
            throw new Exception("重定向次数过多：" + url);
        }

        private static void ReadChunked(BufReader r, Stream output)
        {
            byte[] buf = new byte[65536];
            while (true)
            {
                string sizeLine = r.ReadLine();
                int semi = sizeLine.IndexOf(';');
                if (semi >= 0) sizeLine = sizeLine.Substring(0, semi);
                sizeLine = sizeLine.Trim();
                if (sizeLine.Length == 0) continue;

                long size = Convert.ToInt64(sizeLine, 16);
                if (size == 0)
                {
                    string t;
                    while (!string.IsNullOrEmpty(t = r.ReadLine())) { }
                    return;
                }

                long left = size;
                while (left > 0)
                {
                    int want = (int)Math.Min(buf.Length, left);
                    int n = r.Read(buf, 0, want);
                    if (n <= 0) throw new IOException("chunked 读取中断");
                    output.Write(buf, 0, n);
                    left -= n;
                }
                r.ReadLine();
            }
        }

        private sealed class BufReader
        {
            private readonly Stream s;
            private readonly byte[] buf = new byte[16384];
            private int pos, len;

            public BufReader(Stream stream) { s = stream; }

            private int ReadByte()
            {
                if (pos >= len)
                {
                    len = s.Read(buf, 0, buf.Length);
                    pos = 0;
                    if (len <= 0) return -1;
                }
                return buf[pos++];
            }

            public string ReadLine()
            {
                StringBuilder sb = new StringBuilder();
                while (true)
                {
                    int b = ReadByte();
                    if (b < 0) break;
                    if (b == '\n') break;
                    if (b != '\r') sb.Append((char)b);
                }
                return sb.ToString();
            }

            public int Read(byte[] dest, int off, int count)
            {
                if (count <= 0) return 0;
                if (pos >= len)
                {
                    if (count >= buf.Length) return s.Read(dest, off, count);
                    len = s.Read(buf, 0, buf.Length);
                    pos = 0;
                    if (len <= 0) return 0;
                }
                int n = Math.Min(count, len - pos);
                Buffer.BlockCopy(buf, pos, dest, off, n);
                pos += n;
                return n;
            }
        }
    }
}
