using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;

class VirtualEfbServer {
    static TcpListener server;
    static string rootDir;
    static bool running = true;
    static int port = 8088;

    static readonly Dictionary<string, string> MimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
        { ".html", "text/html; charset=utf-8" },
        { ".htm", "text/html; charset=utf-8" },
        { ".css", "text/css; charset=utf-8" },
        { ".js", "application/javascript; charset=utf-8" },
        { ".json", "application/json; charset=utf-8" },
        { ".webmanifest", "application/manifest+json; charset=utf-8" },
        { ".png", "image/png" },
        { ".jpg", "image/jpeg" },
        { ".jpeg", "image/jpeg" },
        { ".svg", "image/svg+xml" },
        { ".ico", "image/x-icon" },
        { ".pdf", "application/pdf" },
        { ".apk", "application/vnd.android.package-archive" }
    };

    static string GetLocalIp() {
        try {
            using (Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0)) {
                socket.Connect("8.8.8.8", 65530);
                IPEndPoint ep = socket.LocalEndPoint as IPEndPoint;
                if (ep != null) return ep.Address.ToString();
            }
        } catch {}
        return "127.0.0.1";
    }

    static void Main(string[] args) {
        Console.Title = "Virtual EFB Companion Server";
        rootDir = AppDomain.CurrentDomain.BaseDirectory;
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;

        if (args.Length > 0) int.TryParse(args[0], out port);
        if (port <= 0) port = 8088;

        string localIp = GetLocalIp();

        try {
            server = new TcpListener(IPAddress.Any, port);
            server.Start();
        } catch (SocketException ex) {
            bool alreadyRunning = false;
            try {
                using (var wc = new WebClient()) {
                    string info = wc.DownloadString("http://127.0.0.1:" + port + "/api/info");
                    if (info.Contains("VirtualEFB")) alreadyRunning = true;
                }
            } catch {}

            if (alreadyRunning) {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("Virtual EFB Companion Server is already running on Port " + port + ".");
                Console.ResetColor();
                Console.WriteLine("Opening http://localhost:" + port + "/ in your browser...");
                try { Process.Start("http://localhost:" + port + "/"); } catch {}
                Thread.Sleep(1500);
                return;
            }

            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Could not start server on Port " + port + ": " + ex.Message);
            Console.ResetColor();
            Console.WriteLine("Press any key to exit...");
            try { Console.ReadKey(); } catch {}
            return;
        }

        string desktopUrl = "http://localhost:" + port + "/";
        string tabletUrl = "http://" + localIp + ":" + port + "/";

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("=================================================================");
        Console.WriteLine("           VIRTUAL EFB - PC & TABLET COMPANION SERVER            ");
        Console.WriteLine("=================================================================");
        Console.ResetColor();
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("  Server Status        : ACTIVE (Port " + port + ")");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("  YOUR PC IP FOR TABLET: " + localIp);
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("  TABLET BROWSER URL   : " + tabletUrl);
        if (File.Exists(Path.Combine(rootDir, "EFB.apk"))) {
            Console.WriteLine("  TABLET APK DOWNLOAD  : " + tabletUrl + "EFB.apk");
        }
        Console.WriteLine("  PC DESKTOP BROWSER   : " + desktopUrl);
        Console.ResetColor();
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("=================================================================");
        Console.WriteLine("  Opening " + desktopUrl + " in your browser...");
        Console.WriteLine("  (Keep this window open while flying to sync checklists)");
        Console.WriteLine("  Press 'Q' or close this window to stop the server.");
        Console.WriteLine("=================================================================");
        Console.ResetColor();

        try {
            Process.Start(desktopUrl);
        } catch {}

        SyncChecklistFolder();
        ThreadPool.QueueUserWorkItem(ListenLoop);

        while (running) {
            try {
                if (Console.KeyAvailable) {
                    var k = Console.ReadKey(true);
                    if (k.Key == ConsoleKey.Q) break;
                }
            } catch {}
            Thread.Sleep(250);
        }

        try { server.Stop(); } catch {}
    }

    static void ListenLoop(object state) {
        while (running) {
            try {
                TcpClient client = server.AcceptTcpClient();
                ThreadPool.QueueUserWorkItem(HandleClient, client);
            } catch {
                if (!running) break;
            }
        }
    }

    static void HandleClient(object state) {
        using (TcpClient client = (TcpClient)state) {
            try {
                client.ReceiveTimeout = 10000;
                client.SendTimeout = 10000;
                using (NetworkStream stream = client.GetStream()) {
                    byte[] buffer = new byte[65536];
                    int bytesRead = stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead <= 0) return;

                    string headerText = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                    int headerEnd = headerText.IndexOf("\r\n\r\n");
                    if (headerEnd < 0) return;

                    string firstLine = headerText.Substring(0, headerText.IndexOf("\r\n"));
                    string[] parts = firstLine.Split(' ');
                    if (parts.Length < 2) return;

                    string method = parts[0].ToUpperInvariant();
                    string rawUrl = parts[1];

                    int qIdx = rawUrl.IndexOf('?');
                    string pathPart = qIdx >= 0 ? rawUrl.Substring(0, qIdx) : rawUrl;
                    string queryPart = qIdx >= 0 ? rawUrl.Substring(qIdx + 1) : "";

                    string rawPath = pathPart.TrimStart('/');
                    string path = Uri.UnescapeDataString(rawPath);

                    // Read POST body if present
                    string body = "";
                    int contentLength = 0;
                    var mLen = Regex.Match(headerText, @"Content-Length:\s*(\d+)", RegexOptions.IgnoreCase);
                    if (mLen.Success) int.TryParse(mLen.Groups[1].Value, out contentLength);

                    int bodyStart = headerEnd + 4;
                    int bodyBytesAlreadyRead = bytesRead - bodyStart;
                    using (var ms = new MemoryStream()) {
                        if (bodyBytesAlreadyRead > 0) {
                            ms.Write(buffer, bodyStart, Math.Min(bodyBytesAlreadyRead, contentLength));
                        }
                        while (ms.Length < contentLength) {
                            int r = stream.Read(buffer, 0, (int)Math.Min((long)buffer.Length, contentLength - ms.Length));
                            if (r <= 0) break;
                            ms.Write(buffer, 0, r);
                        }
                        body = Encoding.UTF8.GetString(ms.ToArray());
                    }

                    // CORS pre-flight
                    if (method == "OPTIONS") {
                        SendResponse(stream, 204, "No Content", "text/plain", new byte[0]);
                        return;
                    }

                    // API: info
                    if (method == "GET" && path == "api/info") {
                        byte[] b = Encoding.UTF8.GetBytes("{\"ok\":true,\"app\":\"VirtualEFB\",\"ip\":\"" + GetLocalIp() + "\",\"port\":" + port + "}");
                        SendResponse(stream, 200, "OK", "application/json; charset=utf-8", b);
                        return;
                    }

                    // API: atis proxy
                    if (method == "GET" && path == "api/atis") {
                        var mIcao = Regex.Match(queryPart, @"icao=([^&]+)");
                        string icao = mIcao.Success ? Uri.UnescapeDataString(mIcao.Groups[1].Value) : "";
                        icao = Regex.Replace(icao, "[^A-Za-z0-9]", "").ToUpper();
                        try {
                            using (var wc = new WebClient()) {
                                wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
                                string html = wc.DownloadString("https://atis.guru/atis/" + icao);
                                byte[] b = Encoding.UTF8.GetBytes(html);
                                SendResponse(stream, 200, "OK", "text/html; charset=utf-8", b);
                            }
                        } catch {
                            SendResponse(stream, 502, "Bad Gateway", "text/plain", Encoding.UTF8.GetBytes("502 Failed to fetch ATIS"));
                        }
                        return;
                    }

                    // API: state (two-way sync between Tablet App & PC Web Version)
                    if (method == "GET" && path == "api/state") {
                        try {
                            string stateJson = ReadOrSeedStateJson();
                            byte[] b = Encoding.UTF8.GetBytes(stateJson);
                            SendResponse(stream, 200, "OK", "application/json; charset=utf-8", b);
                        } catch {
                            SendResponse(stream, 500, "Internal Server Error", "text/plain", new byte[0]);
                        }
                        return;
                    }

                    // API: sync-defaults
                    if (method == "POST" && path == "api/sync-defaults") {
                        try {
                            string respJson = SaveStateJson(body);
                            byte[] ok = Encoding.UTF8.GetBytes(respJson);
                            SendResponse(stream, 200, "OK", "application/json; charset=utf-8", ok);
                        } catch {
                            SendResponse(stream, 500, "Internal Server Error", "text/plain", new byte[0]);
                        }
                        return;
                    }

                    // API: app-file (GET / POST / delete) for HTML-file app content sync
                    if (method == "GET" && path == "api/app-file") {
                        var mId = Regex.Match(queryPart, @"(?:^|&)id=([^&]+)");
                        string id = mId.Success ? Regex.Replace(Uri.UnescapeDataString(mId.Groups[1].Value), "[^A-Za-z0-9_-]", "") : "";
                        if (string.IsNullOrEmpty(id)) {
                            SendResponse(stream, 400, "Bad Request", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":false}"));
                            return;
                        }
                        string fPath = Path.Combine(Path.Combine(Path.Combine(rootDir, "data"), "app-files"), id + ".json");
                        if (File.Exists(fPath)) {
                            SendResponse(stream, 200, "OK", "application/json; charset=utf-8", File.ReadAllBytes(fPath));
                        } else {
                            SendResponse(stream, 404, "Not Found", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":false}"));
                        }
                        return;
                    }

                    if (method == "POST" && path == "api/app-file") {
                        try {
                            var mId = Regex.Match(body, @"""id""\s*:\s*""((?:\\.|[^""\\])*)""");
                            string id = mId.Success ? Regex.Replace(JsonUnescape(mId.Groups[1].Value), "[^A-Za-z0-9_-]", "") : "";
                            if (!string.IsNullOrEmpty(id) && body.Contains("\"html\"")) {
                                string afDir = Path.Combine(Path.Combine(rootDir, "data"), "app-files");
                                if (!Directory.Exists(afDir)) Directory.CreateDirectory(afDir);
                                File.WriteAllText(Path.Combine(afDir, id + ".json"), body.Trim(), new UTF8Encoding(false));
                                SendResponse(stream, 200, "OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":true}"));
                            } else {
                                SendResponse(stream, 400, "Bad Request", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":false}"));
                            }
                        } catch {
                            SendResponse(stream, 500, "Internal Server Error", "text/plain", new byte[0]);
                        }
                        return;
                    }

                    if (method == "POST" && path == "api/delete-app-file") {
                        try {
                            var mId = Regex.Match(body, @"""id""\s*:\s*""((?:\\.|[^""\\])*)""");
                            string id = mId.Success ? Regex.Replace(JsonUnescape(mId.Groups[1].Value), "[^A-Za-z0-9_-]", "") : "";
                            if (!string.IsNullOrEmpty(id)) {
                                string fPath = Path.Combine(Path.Combine(Path.Combine(rootDir, "data"), "app-files"), id + ".json");
                                if (File.Exists(fPath)) try { File.Delete(fPath); } catch {}
                            }
                            SendResponse(stream, 200, "OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":true}"));
                        } catch {
                            SendResponse(stream, 500, "Internal Server Error", "text/plain", new byte[0]);
                        }
                        return;
                    }

                    // API: save-checklist
                    if (method == "POST" && path == "api/save-checklist") {
                        try {
                            var matchAc = Regex.Match(body, @"""aircraft""\s*:\s*""((?:\\.|[^""\\])*)""");
                            var matchTitle = Regex.Match(body, @"""title""\s*:\s*""((?:\\.|[^""\\])*)""");
                            var matchB64 = Regex.Match(body, @"""base64""\s*:\s*""((?:\\.|[^""\\])*)""");
                            var matchId = Regex.Match(body, @"""id""\s*:\s*""((?:\\.|[^""\\])*)""");

                            string savedRel = "";
                            if (matchAc.Success && matchTitle.Success && matchB64.Success) {
                                string ac = JsonUnescape(matchAc.Groups[1].Value).Trim();
                                if (string.IsNullOrEmpty(ac)) ac = "OTHER";
                                string title = JsonUnescape(matchTitle.Groups[1].Value).Trim();
                                if (string.IsNullOrEmpty(title)) title = "Checklist";
                                string b64 = JsonUnescape(matchB64.Groups[1].Value);
                                string id = matchId.Success ? JsonUnescape(matchId.Groups[1].Value) : ("chk_" + DateTime.UtcNow.Ticks);

                                string safeName = Regex.Replace(ac + "-" + title, @"[^A-Za-z0-9._-]+", "-").Trim('-');
                                if (string.IsNullOrEmpty(safeName)) safeName = "checklist-" + DateTime.UtcNow.Ticks;
                                safeName += ".pdf";
                                savedRel = "../checklists/" + safeName;

                                string chkDir = Path.Combine(rootDir, "checklists");
                                lock (checklistLock) {
                                    if (!Directory.Exists(chkDir)) Directory.CreateDirectory(chkDir);
                                    string destPath = Path.Combine(chkDir, safeName);
                                    byte[] pdfBytes = Convert.FromBase64String(b64);
                                    File.WriteAllBytes(destPath, pdfBytes);

                                    string idxPath = Path.Combine(chkDir, "index.json");
                                    string existingRaw = File.Exists(idxPath) ? File.ReadAllText(idxPath, Encoding.UTF8) : "[]";
                                    var updated = new List<string>();
                                    foreach (Match obj in Regex.Matches(existingRaw, @"\{[^{}]*\}")) {
                                        string blk = obj.Value;
                                        var mId = Regex.Match(blk, @"""id""\s*:\s*""((?:\\.|[^""\\])*)""");
                                        var mFile = Regex.Match(blk, @"""file""\s*:\s*""((?:\\.|[^""\\])*)""");
                                        string existingId = mId.Success ? JsonUnescape(mId.Groups[1].Value) : "";
                                        string existingFile = mFile.Success ? JsonUnescape(mFile.Groups[1].Value) : "";
                                        if (existingId.Equals(id, StringComparison.OrdinalIgnoreCase) || existingFile.Equals(savedRel, StringComparison.OrdinalIgnoreCase)) {
                                            continue;
                                        }
                                        updated.Add(blk);
                                    }
                                    updated.Add("{\"id\":\"" + JsonEscape(id) + "\",\"aircraft\":\"" + JsonEscape(ac) + "\",\"title\":\"" + JsonEscape(title) + "\",\"file\":\"" + JsonEscape(savedRel) + "\",\"size\":" + pdfBytes.Length + "}");
                                    string newJson = "[\r\n  " + string.Join(",\r\n  ", updated.ToArray()) + "\r\n]";
                                    File.WriteAllText(idxPath, newJson, new UTF8Encoding(false));
                                }
                                SyncChecklistFolder();
                            }
                            string resp = string.IsNullOrEmpty(savedRel)
                                ? "{\"ok\":false,\"error\":\"missing fields\"}"
                                : "{\"ok\":true,\"file\":\"" + JsonEscape(savedRel) + "\"}";
                            byte[] ok = Encoding.UTF8.GetBytes(resp);
                            SendResponse(stream, string.IsNullOrEmpty(savedRel) ? 400 : 200, string.IsNullOrEmpty(savedRel) ? "Bad Request" : "OK", "application/json; charset=utf-8", ok);
                        } catch {
                            SendResponse(stream, 500, "Internal Server Error", "text/plain", new byte[0]);
                        }
                        return;
                    }

                    // API: delete-checklist
                    if (method == "POST" && path == "api/delete-checklist") {
                        try {
                            var matchId = Regex.Match(body, @"""id""\s*:\s*""((?:\\.|[^""\\])*)""");
                            if (matchId.Success) {
                                string id = JsonUnescape(matchId.Groups[1].Value);
                                string chkDir = Path.Combine(rootDir, "checklists");
                                string chkFullDir = Path.GetFullPath(chkDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                                string idxPath = Path.Combine(chkDir, "index.json");
                                lock (checklistLock) {
                                    if (File.Exists(idxPath)) {
                                        string raw = File.ReadAllText(idxPath, Encoding.UTF8);
                                        var remaining = new List<string>();
                                        foreach (Match obj in Regex.Matches(raw, @"\{[^{}]*\}")) {
                                            string blk = obj.Value;
                                            var mId = Regex.Match(blk, @"""id""\s*:\s*""((?:\\.|[^""\\])*)""");
                                            string blkId = mId.Success ? JsonUnescape(mId.Groups[1].Value) : "";
                                            if (blkId.Equals(id, StringComparison.OrdinalIgnoreCase)) {
                                                var mFile = Regex.Match(blk, @"""file""\s*:\s*""((?:\\.|[^""\\])*)""");
                                                if (mFile.Success) {
                                                    string fileVal = JsonUnescape(mFile.Groups[1].Value);
                                                    string rel = Regex.Replace(fileVal, @"^(?:\.\./checklists/|/?checklists/)", "", RegexOptions.IgnoreCase).TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                                                    if (!string.IsNullOrEmpty(rel)) {
                                                        string target = Path.GetFullPath(Path.Combine(chkDir, rel));
                                                        if (target.StartsWith(chkFullDir, StringComparison.OrdinalIgnoreCase) && File.Exists(target)) {
                                                            try { File.Delete(target); } catch {}
                                                        }
                                                    }
                                                }
                                                continue;
                                            }
                                            remaining.Add(blk);
                                        }
                                        string newJson = remaining.Count == 0 ? "[]" : "[\r\n  " + string.Join(",\r\n  ", remaining.ToArray()) + "\r\n]";
                                        File.WriteAllText(idxPath, newJson, new UTF8Encoding(false));
                                    }
                                }
                                SyncChecklistFolder();
                            }
                            byte[] ok = Encoding.UTF8.GetBytes("{\"ok\":true}");
                            SendResponse(stream, 200, "OK", "application/json; charset=utf-8", ok);
                        } catch {
                            SendResponse(stream, 500, "Internal Server Error", "text/plain", new byte[0]);
                        }
                        return;
                    }

                    // Static file serving
                    if (string.IsNullOrEmpty(path)) path = "index.html";
                    if (path.Equals("checklists/index.json", StringComparison.OrdinalIgnoreCase)) {
                        SyncChecklistFolder();
                    }
                    string fullPath = Path.GetFullPath(Path.Combine(rootDir, path));

                    if (!fullPath.StartsWith(rootDir, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath)) {
                        byte[] notFound = Encoding.UTF8.GetBytes("404 Not Found");
                        SendResponse(stream, 404, "Not Found", "text/plain", notFound);
                        return;
                    }

                    string ext = Path.GetExtension(fullPath);
                    string mime;
                    if (!MimeTypes.TryGetValue(ext, out mime)) mime = "application/octet-stream";

                    byte[] fileBytes = File.ReadAllBytes(fullPath);
                    SendResponse(stream, 200, "OK", mime, fileBytes);
                }
            } catch {}
        }
    }

    static void SendResponse(NetworkStream stream, int statusCode, string statusText, string contentType, byte[] bodyBytes) {
        try {
            string headers = "HTTP/1.1 " + statusCode + " " + statusText + "\r\n" +
                             "Content-Type: " + contentType + "\r\n" +
                             "Content-Length: " + bodyBytes.Length + "\r\n" +
                             "Connection: close\r\n" +
                             "Access-Control-Allow-Origin: *\r\n" +
                             "Access-Control-Allow-Methods: GET, POST, OPTIONS\r\n" +
                             "Access-Control-Allow-Headers: Content-Type\r\n" +
                             "Cache-Control: no-cache\r\n\r\n";
            byte[] headerBytes = Encoding.ASCII.GetBytes(headers);
            stream.Write(headerBytes, 0, headerBytes.Length);
            if (bodyBytes.Length > 0) {
                stream.Write(bodyBytes, 0, bodyBytes.Length);
            }
            stream.Flush();
        } catch {}
    }

    static readonly object stateLock = new object();

    static string ReadOrSeedStateJson() {
        lock (stateLock) {
            string dataDir = Path.Combine(rootDir, "data");
            if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);
            string statePath = Path.Combine(dataDir, "state.json");
            if (File.Exists(statePath)) {
                string raw = File.ReadAllText(statePath, Encoding.UTF8).Trim();
                if (raw.StartsWith("{") && raw.Contains("\"apps\"")) return raw;
            }
            string appJsPath = Path.Combine(rootDir, "js", "app.js");
            string js = File.Exists(appJsPath) ? File.ReadAllText(appJsPath, Encoding.UTF8) : "";
            string stamp = "0";
            var mStamp = Regex.Match(js, @"const DEFAULT_STAMP = (\d+);");
            if (mStamp.Success) stamp = mStamp.Groups[1].Value;
            string appsRaw = "[]";
            var mApps = Regex.Match(js, @"(?s)const DEFAULT_APPS = (\[.*?\]);");
            if (mApps.Success) appsRaw = mApps.Groups[1].Value;
            string setRaw = "{}";
            var mSet = Regex.Match(js, @"const DEFAULT_SETTINGS = (\{.*?\});");
            if (mSet.Success) setRaw = mSet.Groups[1].Value;
            string seeded = "{\"stamp\":" + stamp + ",\"apps\":" + appsRaw + ",\"settings\":" + setRaw + "}";
            File.WriteAllText(statePath, seeded, new UTF8Encoding(false));
            return seeded;
        }
    }

    static string SaveStateJson(string body) {
        lock (stateLock) {
            if (string.IsNullOrEmpty(body) || !body.TrimStart().StartsWith("{") || !body.Contains("\"apps\"")) {
                return "{\"ok\":false,\"error\":\"invalid payload\"}";
            }
            string currentRaw = ReadOrSeedStateJson();
            long currentStamp = 0;
            var mCur = Regex.Match(currentRaw, @"""stamp""\s*:\s*(\d+)");
            if (mCur.Success) long.TryParse(mCur.Groups[1].Value, out currentStamp);

            long incomingStamp = 0;
            var mIn = Regex.Match(body, @"""stamp""\s*:\s*(\d+)");
            if (mIn.Success) long.TryParse(mIn.Groups[1].Value, out incomingStamp);
            bool force = Regex.IsMatch(body, @"""force""\s*:\s*true");

            if (!force && incomingStamp < currentStamp) {
                return "{\"ok\":true,\"ignored\":true,\"stamp\":" + currentStamp + "}";
            }

            string dataDir = Path.Combine(rootDir, "data");
            if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);
            string statePath = Path.Combine(dataDir, "state.json");
            File.WriteAllText(statePath, body.Trim(), new UTF8Encoding(false));
            return "{\"ok\":true,\"stamp\":" + incomingStamp + "}";
        }
    }

    static readonly object checklistLock = new object();

    static string JsonEscape(string s) {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
    }

    static string JsonUnescape(string s) {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\\"", "\"").Replace("\\\\", "\\");
    }

    static void SyncChecklistFolder() {
        lock (checklistLock) {
            try {
                string chkDir = Path.Combine(rootDir, "checklists");
                if (!Directory.Exists(chkDir)) Directory.CreateDirectory(chkDir);
                string chkFullDir = Path.GetFullPath(chkDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                string idxPath = Path.Combine(chkDir, "index.json");

                var diskFiles = new Dictionary<string, KeyValuePair<string, long>>(StringComparer.OrdinalIgnoreCase);
                foreach (string f in Directory.GetFiles(chkDir, "*.pdf", SearchOption.AllDirectories)) {
                    string full = Path.GetFullPath(f);
                    if (!full.StartsWith(chkFullDir, StringComparison.OrdinalIgnoreCase)) continue;
                    string rel = full.Substring(chkFullDir.Length).Replace('\\', '/');
                    long size = 0;
                    try { size = new FileInfo(full).Length; } catch {}
                    diskFiles[rel] = new KeyValuePair<string, long>(rel, size);
                }

                var entries = new List<string>();
                var seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                string existingRaw = File.Exists(idxPath) ? File.ReadAllText(idxPath, Encoding.UTF8) : "[]";
                foreach (Match obj in Regex.Matches(existingRaw, @"\{[^{}]*\}")) {
                    string block = obj.Value;
                    var mId = Regex.Match(block, @"""id""\s*:\s*""((?:\\.|[^""\\])*)""");
                    var mAc = Regex.Match(block, @"""aircraft""\s*:\s*""((?:\\.|[^""\\])*)""");
                    var mTitle = Regex.Match(block, @"""title""\s*:\s*""((?:\\.|[^""\\])*)""");
                    var mFile = Regex.Match(block, @"""file""\s*:\s*""((?:\\.|[^""\\])*)""");
                    if (!mFile.Success) continue;

                    string fileVal = JsonUnescape(mFile.Groups[1].Value);
                    string relKey = Regex.Replace(fileVal, @"^(?:\.\./checklists/|/?checklists/)", "", RegexOptions.IgnoreCase).TrimStart('/').Replace('\\', '/');
                    if (!diskFiles.ContainsKey(relKey) || seenFiles.Contains(relKey)) continue;

                    var info = diskFiles[relKey];
                    seenFiles.Add(info.Key);
                    string id = mId.Success ? JsonUnescape(mId.Groups[1].Value) : ("pdf_" + Regex.Replace(info.Key.ToLower(), @"[^a-z0-9]+", "_").Trim('_'));
                    string ac = mAc.Success ? JsonUnescape(mAc.Groups[1].Value) : "OTHER";
                    string title = mTitle.Success ? JsonUnescape(mTitle.Groups[1].Value) : Path.GetFileNameWithoutExtension(info.Key);

                    entries.Add("{\"id\":\"" + JsonEscape(id) + "\",\"aircraft\":\"" + JsonEscape(ac) + "\",\"title\":\"" + JsonEscape(title) + "\",\"file\":\"../checklists/" + JsonEscape(info.Key) + "\",\"size\":" + info.Value + "}");
                }

                var sortedDisk = new List<KeyValuePair<string, long>>(diskFiles.Values);
                sortedDisk.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Key, b.Key));
                foreach (var kv in sortedDisk) {
                    string relPath = kv.Key;
                    if (seenFiles.Contains(relPath)) continue;
                    seenFiles.Add(relPath);
                    string fileName = Path.GetFileName(relPath);
                    string baseName = Path.GetFileNameWithoutExtension(fileName);
                    string id = "pdf_" + Regex.Replace(relPath.ToLower(), @"[^a-z0-9]+", "_").Trim('_');
                    string ac = "OTHER";
                    int slashIdx = relPath.IndexOf('/');
                    if (slashIdx > 0) {
                        ac = relPath.Substring(0, slashIdx).ToUpper();
                    } else {
                        var mAc = Regex.Match(baseName, @"^([A-Za-z0-9]+(?:-\d+)?)\b");
                        if (mAc.Success) ac = mAc.Groups[1].Value.ToUpper();
                    }
                    string title = Regex.Replace(baseName, @"[-_]+", " ");
                    title = Regex.Replace(title, @"\s+", " ").Trim();
                    if (string.IsNullOrEmpty(title)) title = baseName;

                    entries.Add("{\"id\":\"" + JsonEscape(id) + "\",\"aircraft\":\"" + JsonEscape(ac) + "\",\"title\":\"" + JsonEscape(title) + "\",\"file\":\"../checklists/" + JsonEscape(relPath) + "\",\"size\":" + kv.Value + "}");
                }

                string newJson = entries.Count == 0 ? "[]" : "[\r\n  " + string.Join(",\r\n  ", entries.ToArray()) + "\r\n]";
                if (!File.Exists(idxPath) || existingRaw.Trim() != newJson.Trim()) {
                    File.WriteAllText(idxPath, newJson, new UTF8Encoding(false));
                }
            } catch {}
        }
    }
}

