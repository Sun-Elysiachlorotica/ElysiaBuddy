using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

// A profile is encrypted as a unit, including its destination. Never pass keys on the command line.
sealed class ApiProfile
{
    public string Endpoint { get; set; }
    public string Model { get; set; }
    public string Key { get; set; }
    public string Scope { get; set; }
    public string Host()
    {
        return new Uri(Endpoint).Authority;
    }
    public static string Normalize(string url)
    {
        Uri uri;
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri) || uri.Host == "" || uri.UserInfo != "" ||
            uri.Query != "" || uri.Fragment != "" || url.Contains("\\"))
            throw new Exception("请填写不含账号、查询参数或片段的 API 地址。");
        bool local = uri.Host == "localhost" || uri.Host == "127.0.0.1" || uri.Host == "[::1]";
        if (uri.Scheme != "https" && !(local && uri.Scheme == "http"))
            throw new Exception("远程地址必须使用 HTTPS。仅本机地址可使用 HTTP。");
        var root = uri.AbsoluteUri.TrimEnd('/');
        return root.EndsWith("/chat/completions", StringComparison.Ordinal) ? root : root + "/chat/completions";
    }
    public static ApiProfile Create(string url, string model, string key, ApiProfile prior)
    {
        var endpoint = Normalize(url);
        model = model.Trim();
        key = key.Trim();
        bool same = prior != null && prior.Endpoint == endpoint;
        if (!ChatService.ValidModel(model))
            throw new Exception("请填写服务商给出的模型 ID，例如 gpt-4.1-mini。");
        if (key == "" && same)
            key = prior.Key;
        if (key == "" && !new Uri(endpoint).IsLoopback)
            throw new Exception("请输入 API Key，变更地址后需重新填写。");
        foreach (char c in key)
            if (c < 33 || c > 126)
                throw new Exception("密钥应为一行，不含空格或 Bearer 前缀。");
        return new ApiProfile { Endpoint = endpoint, Model = model, Key = key,
                                Scope = same ? prior.Scope : Guid.NewGuid().ToString("N") };
    }
    public void Save(string file)
    {
        var bytes = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(this));
        var ciphertext = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
        AtomicWrite(file, ciphertext);
    }
    internal static void AtomicWrite(string file, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        var tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(tmp, bytes);
            if (File.Exists(file))
                File.Replace(tmp, file, null);
            else
                File.Move(tmp, file);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }
    public static ApiProfile Load(string file)
    {
        try
        {
            if (!File.Exists(file))
                return null;
            var data = ProtectedData.Unprotect(File.ReadAllBytes(file), null, DataProtectionScope.CurrentUser);
            var p = new JavaScriptSerializer().Deserialize<ApiProfile>(Encoding.UTF8.GetString(data));
            Guid guid;
            if (!Guid.TryParseExact(p.Scope, "N", out guid) || Normalize(p.Endpoint) != p.Endpoint)
                return null;
            return Create(p.Endpoint, p.Model, p.Key, p);
        }
        catch
        {
            return null;
        }
    }
}

static class CompatibleApi
{
    static readonly HttpClient remote = MakeClient(false), local = MakeClient(true);
    static HttpClient MakeClient(bool loopback)
    {
        var handler =
            new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, UseProxy = !loopback };
        return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(100),
                                         MaxResponseContentBufferSize = 2 * 1024 * 1024 };
    }
    internal static string Body(ApiProfile profile, string text, string role, string[] images)
    {
        var json = new JavaScriptSerializer { MaxJsonLength = 16777216 };
        object content = text;
        if (images != null && images.Length > 0)
        {
            var parts = new List<object> { new { type = "text", text = text } };
            foreach (var image in images)
            {
                if (!image.StartsWith("data:image/jpeg;base64,", StringComparison.Ordinal))
                    throw new Exception("只支持本机 JPEG 画面。");
                parts.Add(new { type = "image_url", image_url = new { url = image } });
            }
            content = parts;
        }
        return json.Serialize(new { model = profile.Model, stream = false,
                                    messages = new object[] { new { role = "system", content = role },
                                                              new { role = "user", content = content } } });
    }
    static string ResponseText(string raw)
    {
        try
        {
            var data =
                new JavaScriptSerializer { RecursionLimit = 40 }.Deserialize<Dictionary<string, object>>(raw);
            var choice = (IDictionary)((IList)data["choices"])[0];
            var message = (IDictionary)choice["message"];
            string text = message["content"] as string;
            if (!string.IsNullOrWhiteSpace(text))
                return text.Trim();
        }
        catch (Exception)
        {
        }
        throw new Exception("未读到 choices[0].message.content，请检查是否兼容 Chat Completions。");
    }
    public static async Task<string> Send(ApiProfile profile, string text, string role, string[] images,
                                          CancellationToken token)
    {
        var uri = new Uri(profile.Endpoint);
        using (var req = new HttpRequestMessage(HttpMethod.Post, uri))
        {
            if (profile.Key != "")
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", profile.Key);
            req.Content =
                new StringContent(Body(profile, text, role, images), Encoding.UTF8, "application/json");
            try
            {
                using (var resp =
                           await(uri.IsLoopback ? local : remote).SendAsync(req, token).ConfigureAwait(false))
                {
                    int code = (int)resp.StatusCode;
                    if (code == 401 || code == 403)
                        throw new Exception("API 拒绝请求，请检查密钥和模型权限。");
                    if (code == 429)
                        throw new Exception("API 限流或额度不足，请稍后重试。");
                    if (code == 404)
                        throw new Exception("找不到 API 路径或模型，请核对地址和模型 ID。");
                    if (!resp.IsSuccessStatusCode)
                        throw new Exception("API 返回 HTTP " + code + "，请核对地址、模型和输入类型。");
                    return ResponseText(await resp.Content.ReadAsStringAsync().ConfigureAwait(false));
                }
            }
            catch (TaskCanceledException)
            {
                token.ThrowIfCancellationRequested();
                throw new TimeoutException("API 请求超时。");
            }
            catch (HttpRequestException)
            {
                throw new Exception("无法连接 API，请检查网络、证书和地址。");
            }
        }
    }
}

static partial class ChatService
{
    static string ConfigPath(string name)
    {
        return Path.Combine(DataDir, name);
    }
    internal static string ProfileFile
    {
        get {
            return ConfigPath("api-profile.dat");
        }
    }
    internal static ApiProfile Api;
    internal static bool Offline;
    internal static string Scope
    {
        get {
            return Offline ? "offline" : Api != null ? "api-" + Api.Scope : Tencent ? "workbuddy" : "codex";
        }
    }
    static void InitProvider()
    {
        var file = ConfigPath("provider.txt");
        if (File.Exists(file))
        {
            Offline = true;
            try
            {
                var name = File.ReadAllText(file);
                if (name == "api")
                    Api = ApiProfile.Load(ProfileFile);
                Tencent = name == "workbuddy";
                Offline = Api == null && !Tencent && name != "codex";
            }
            catch
            {
                Offline = true;
            }
        }
        else
        {
            Offline = true;
        }
    }
    internal static void SetProvider(string name, ApiProfile profile)
    {
        if (name == "api" && profile == null)
            throw new ArgumentNullException("profile");
        ApiProfile.AtomicWrite(ConfigPath("provider.txt"), Encoding.ASCII.GetBytes(name));
        Offline = name == "offline";
        Tencent = name == "workbuddy";
        Api = name == "api" ? profile : null;
    }
}
