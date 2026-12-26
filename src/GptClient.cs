using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Obj = System.Collections.Generic.Dictionary<string, object>;

sealed partial class GptClient
{
    readonly string Model;
    readonly ApiProfile api;
    readonly bool offline;
    readonly CancellationTokenSource apiStop = new CancellationTokenSource();
    internal async Task<List<string>> Models()
    {
        var ids = new List<string>();
        if (useTencent)
            await AskTencent("", "", null, ids);
        else
            await AskCodex("", "", null, ids);
        return ids;
    }
    static void CollectModels(List<string> ids, object items, string key)
    {
        var rows = items as System.Collections.IList;
        if (rows == null)
            return;
        foreach (var row in rows)
        {
            var id = Read(row as Obj, key);
            if (ChatService.ValidModel(id) && !ids.Contains(id))
                ids.Add(id);
        }
    }
    readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 16777216 };
    readonly Encoding utf = new UTF8Encoding(false);
    readonly object gate = new object();
    Process active;
    bool closed;
    static string Exe()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                "OpenAI", "Codex", "bin");
        string best = null;
        if (Directory.Exists(root))
            foreach (var dir in Directory.GetDirectories(root))
            {
                string path = Path.Combine(dir, "codex.exe");
                if (File.Exists(path) &&
                    (best == null || File.GetLastWriteTimeUtc(path) > File.GetLastWriteTimeUtc(best)))
                    best = path;
            }
        if (best == null)
            throw new FileNotFoundException("请先安装 Codex 桌面版");
        return best;
    }
    void Send(StreamWriter pipe, int id, string method, object args)
    {
        var rpc = new Obj { { "method", method }, { "params", args } };
        if (id > 0)
            rpc["id"] = id;
        pipe.WriteLine(json.Serialize(rpc));
    }
    static object Get(Obj d, string key)
    {
        object v;
        return d != null && d.TryGetValue(key, out v) ? v : null;
    }
    static string Read(Obj d, string key)
    {
        return Get(d, key) as string ?? "";
    }
    static void Fail(string message)
    {
        var m = message.ToLowerInvariant();
        if (m.Contains("limit") || m.Contains("quota"))
            throw new Exception("Codex 额度受限");
        if (m.Contains("login") || m.Contains("auth") || m.Contains("sign in"))
            throw new Exception("请登录 ChatGPT 版 Codex");
        if (m.Contains("model"))
            throw new Exception("当前账号无法使用该模型");
        throw new Exception("Codex 暂时不可用");
    }
    public void Cancel()
    {
        apiStop.Cancel();
        lock (gate)
        {
            closed = true;
            if (active != null)
                try
                {
                    active.Kill();
                }
                catch
                {
                }
        }
    }
    public async Task<string> Ask(string message, string instructions, string[] pictures = null)
    {
        if (offline)
            throw new Exception("请右键桌宠 → 更多 → 对话服务，设置自定义 API 或选择已登录的服务。");
        if (api != null)
            return await CompatibleApi.Send(api, message, instructions, pictures, apiStop.Token);
        if (useTencent)
            return await AskTencent(message, instructions, pictures);
        return await AskCodex(message, instructions, pictures, null);
    }
    async Task<string> AskCodex(string message, string instructions, string[] pictures, List<string> models)
    {
        var dir = Path.Combine(Path.GetTempPath(), "LetterBuddyGPT-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var s = new ProcessStartInfo(Exe(), "app-server") {
            WorkingDirectory = dir,       UseShellExecute = false,       CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = utf
        };
        foreach (string key in new[] { "OPENAI_API_KEY", "CODEX_API_KEY", "OPENAI_BASE_URL" })
            s.EnvironmentVariables.Remove(key);
        var dest = new Uri("https://chatgpt.com/");
        var proxy = System.Net.WebRequest.GetSystemWebProxy().GetProxy(dest);
        if (proxy != null && proxy.IsLoopback && proxy.Scheme == "http" &&
            !s.EnvironmentVariables.ContainsKey("HTTPS_PROXY"))
            s.EnvironmentVariables["HTTPS_PROXY"] = proxy.AbsoluteUri;
        using (var p = new Process { StartInfo = s })
        {
            try
            {
                lock (gate)
                {
                    if (closed)
                        throw new OperationCanceledException();
                    p.Start();
                    active = p;
                }
                p.BeginErrorReadLine();
                var pipe = new StreamWriter(p.StandardInput.BaseStream, utf) { AutoFlush = true };
                Send(pipe, 1, "initialize",
                     new { clientInfo = new { name = "letter_buddy", version = "1.0.0" },
                           capabilities = new { experimentalApi = true } });
                var deadline = Task.Delay(models == null ? 110000 : 20000);
                string tid = "", reply = "";
                while (true)
                {
                    var next = p.StandardOutput.ReadLineAsync();
                    if (await Task.WhenAny(deadline, next) != next)
                        throw new TimeoutException("等候回复超时");
                    string line = await next;
                    if (line == null)
                        throw new IOException("Codex 连接断开");
                    Obj a = json.Deserialize<Obj>(line);
                    var v = Get(a, "params") as Obj;
                    var method = Read(a, "method");
                    if (Get(a, "error") != null)
                        Fail(Read(Get(a, "error") as Obj, "message"));
                    if (method == "" && Get(a, "id") != null)
                    {
                        var result = Get(a, "result") as Obj;
                        switch (Convert.ToInt32(a["id"]))
                        {
                        case 1:
                            Send(pipe, 0, "initialized", new {});
                            Send(pipe, 2, "account/read", new { refreshToken = false });
                            break;
                        case 2:
                            if (Read(Get(result, "account") as Obj, "type") != "chatgpt")
                                throw new Exception("请用 ChatGPT 登录 Codex");
                            if (models != null)
                            {
                                Send(pipe, 5, "model/list", new { limit = 100, includeHidden = false });
                                break;
                            }
                            Send(pipe, 3, "thread/start",
                                 new { model = Model, ephemeral = true, environments = new object[0],
                                       isolatedDynamicTools = true, dynamicTools = new object[0],
                                       sandbox = "read-only", approvalPolicy = "never",
                                       baseInstructions =
                                           "You are a conversational assistant. Respond with plain text to " +
                                           "the latest user message in the supplied conversation. Never use " +
                                           "tools, access files, or perform actions.",
                                       developerInstructions = instructions });
                            break;
                        case 3:
                            tid = Read(Get(result, "thread") as Obj, "id");
                            if (tid == "" || Read(result, "model") != Model)
                                throw new Exception("GPT 模型不可用");
                            var inputs = new List<object> { new { type = "text", text = message,
                                                                  text_elements = new object[0] } };
                            if (pictures != null)
                                foreach (string pic in pictures)
                                    inputs.Add(new { type = "image", url = pic });
                            Send(pipe, 4, "turn/start", new { threadId = tid, input = inputs });
                            break;
                        case 5:
                            CollectModels(models, Get(result, "data"), "model");
                            var cursor = Read(result, "nextCursor");
                            if (cursor == "" || models.Count >= 500)
                                return "";
                            Send(pipe, 5, "model/list",
                                 new { limit = 100, includeHidden = false, cursor = cursor });
                            break;
                        }
                    }
                    else if (Get(a, "id") != null)
                        throw new Exception("不允许调用外部工具");
                    else if (method == "error" && !object.Equals(Get(v, "willRetry"), true))
                        Fail(Read(Get(v, "error") as Obj, "message"));
                    else if (tid != "" && Read(v, "threadId") == tid)
                    {
                        var item = Get(v, "item") as Obj;
                        if (method == "item/completed" && Read(item, "type") == "agentMessage")
                            reply = Read(item, "text");
                        if (method == "turn/completed")
                        {
                            var turn = Get(v, "turn") as Obj;
                            if (Read(turn, "status") != "completed" || string.IsNullOrWhiteSpace(reply))
                                Fail(Read(Get(turn, "error") as Obj, "message"));
                            return reply.Trim();
                        }
                    }
                }
            }
            finally
            {
                lock (gate)
                {
                    active = null;
                }
                try
                {
                    p.StandardInput.Close();
                    if (!p.WaitForExit(900))
                        p.Kill();
                }
                catch
                {
                }
                try
                {
                    Directory.Delete(dir, false);
                }
                catch
                {
                }
            }
        }
    }
}
