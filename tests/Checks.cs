using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;

// No desktop capture or live credentials. All HTTP requests terminate on loopback.
class Checks
{
    static void Check(bool ok, string label)
    {
        if (!ok)
            throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }
    static void Reject(Action action, string label)
    {
        try
        {
            action();
        }
        catch
        {
            Check(true, label);
            return;
        }
        throw new Exception(label);
    }
    static void LocalHttp(int code)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            string url = "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port + "/v1";
            var profile = ApiProfile.Create(url, "test-model", "dummy-local-value", null);
            var server = Task.Run(
                () =>
                {
                    using (var c = listener.AcceptTcpClient()) using (var stream = c.GetStream())
                    {
                        stream.ReadTimeout = 5000;
                        string headers = "";
                        while (!headers.EndsWith("\r\n\r\n") && headers.Length < 16000)
                        {
                            int b = stream.ReadByte();
                            if (b < 0)
                                throw new EndOfStreamException();
                            headers += (char)b;
                        }
                        int len = 0;
                        foreach (var line in headers.Split('\n'))
                            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                                len = int.Parse(line.Substring(15));
                        if (headers.IndexOf("100-continue", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            byte[] ack = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
                            stream.Write(ack, 0, ack.Length);
                        }
                        var data = new byte[len];
                        for (int n = 0; n < len;)
                        {
                            int count = stream.Read(data, n, len - n);
                            if (count == 0)
                                throw new EndOfStreamException();
                            n += count;
                        }
                        string body = Encoding.UTF8.GetString(data);
                        var bytes = Encoding.UTF8.GetBytes(
                            code == 200 ? "{\"choices\":[{\"message\":{\"content\":\"你好\"}}]}"
                                        : "dummy-local-value");
                        string redirect = code == 302 ? "Location: " + url + "/redirected\r\n" : "";
                        var head = Encoding.ASCII.GetBytes(
                            "HTTP/1.1 " + code + " Test\r\n" + redirect +
                            "Content-Type: application/json\r\nConnection: close\r\nContent-Length: " +
                            bytes.Length + "\r\n\r\n");
                        stream.Write(head, 0, head.Length);
                        stream.Write(bytes, 0, bytes.Length);
                        return headers.StartsWith("POST /v1/chat/completions ") &&
                               headers.Contains("Bearer dummy-local-value") && body.Contains("test-model") &&
                               body.Contains("image_url") && body.Contains("测试");
                    }
                });
            using (var stop = new CancellationTokenSource(8000))
            {
                string result;
                try
                {
                    result =
                        CompatibleApi
                            .Send(profile, "测试", "role", new[] { "data:image/jpeg;base64,AQID" }, stop.Token)
                            .GetAwaiter()
                            .GetResult();
                }
                catch (Exception ex)
                {
                    result = ex.Message;
                }
                Check(server.Wait(9000) && server.Result, "request " + code);
                Check(code == 200 ? result == "你好"
                                  : !result.Contains("dummy-local-value") &&
                                        result.Contains(code == 401 ? "拒绝" : "302"),
                      "response " + code);
            }
        }
        finally
        {
            listener.Stop();
        }
    }
    static void Save(BitmapSource bitmap, string file)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = File.Create(file)) enc.Save(stream);
    }
    static void Preview()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        for (int i = 0; i < 3; i++)
            Save(Mascot.Load(i), "pose" + i + ".png");
        var pet = (Window)Activator.CreateInstance(
            typeof(Buddy), BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { true }, null);
        pet.Opacity = 0;
        var api = new ApiWindow(new Rect(0, 0, 1200, 800)) { Opacity = 0, ShowActivated = false };
        var chat = new Talk(() =>
                            {},
                            () =>
                            {},
                            true) { Opacity = 0, ShowActivated = false };
        foreach (var w in new Window[] { api, chat })
        {
            w.Show();
            w.UpdateLayout();
            var img =
                new RenderTargetBitmap((int)w.Width * 2, (int)w.Height * 2, 192, 192, PixelFormats.Pbgra32);
            img.Render((Visual)w.Content);
            Save(img, w == api ? "api.png" : "chat.png");
        }
        api.Close();
        chat.Shutdown();
        pet.Close();
        app.Shutdown();
    }
    [STAThread]
    static int Main(string[] args)
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ElysiaBuddyTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            ChatService.DataDir = tmp;
            ChatService.SetProvider("offline", null);
            var a = ApiProfile.Create("https://example.org/v1/", "alpha", "test-only-value", null);
            Check(a.Endpoint == "https://example.org/v1/chat/completions", "base URL");
            var b = ApiProfile.Create(a.Endpoint, "beta", "", a);
            Check(a.Key == b.Key && a.Scope == b.Scope, "same endpoint retains key");
            Reject(() => ApiProfile.Create("https://another.example/v1", "beta", "", a),
                   "no key reuse on endpoint change");
            Reject(() => ApiProfile.Normalize("http://example.org"), "remote plaintext rejected");
            Reject(() => ApiProfile.Normalize("https://example.org/?key=example"), "query rejected");
            Check(ApiProfile.Create("http://localhost:11434/v1", "local:1", "", a).Key == "",
                  "local key optional");
            var file = Path.Combine(tmp, "api.dat");
            a.Save(file);
            Check(!File.ReadAllText(file).Contains(a.Key) && ApiProfile.Load(file).Key == a.Key,
                  "DPAPI round trip");
            LocalHttp(200);
            LocalHttp(401);
            LocalHttp(302);
            var prefs = new WatchOptions(Path.Combine(tmp, "settings.txt"));
            prefs.Save(30, false);
            Check(!new WatchOptions(Path.Combine(tmp, "settings.txt")).ReadAloud, "watch preferences");
            Check(WatchComment.Clean("验证码 123456", null) == null, "watch filtering");
            if (args.Length > 0 && args[0] == "preview")
                Preview();
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 1;
        }
        finally
        {
            foreach (var file in Directory.GetFiles(tmp))
                File.Delete(file);
            Directory.Delete(tmp);
        }
    }
}
