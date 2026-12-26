using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Media;
using System.Diagnostics;

static partial class Clips
{
    static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ElysiaBuddy.Open", "clips");
    static readonly string[] Types = { "问候", "欢呼", "飞吻", "摸头", "回复" };
    static readonly Dictionary<string, int> Index = new Dictionary<string, int>();
    static MediaPlayer player;
    public static bool Recording, Muted;
    public static void Prepare()
    {
        try
        {
            foreach (var which in Types)
                Directory.CreateDirectory(Path.Combine(Root, which));
        }
        catch
        {
        }
    }
    public static void Folder()
    {
        Prepare();
        if (Directory.Exists(Root))
            Process.Start("explorer.exe", "\"" + Root + "\"");
    }
    public static void Stop()
    {
        CancelSpeech();
        var p = player;
        player = null;
        paused = false;
        if (p != null)
        {
            try
            {
                p.Close();
            }
            catch
            {
            }
        }
        ReleaseFile();
    }
    public static void Play(string which)
    {
        if (Recording || Muted || ActionOnly)
            return;
        try
        {
            var choices = Directory.GetFiles(Path.Combine(Root, which))
                              .Where(f => new[] { ".wav", ".mp3", ".m4a", ".wma" }.Contains(
                                         Path.GetExtension(f).ToLowerInvariant()))
                              .OrderBy(f => f)
                              .ToArray();
            if (choices.Length == 0)
                return;
            int next;
            Index.TryGetValue(which, out next);
            Index[which] = (next + 1) % choices.Length;
            Stop();
            var p = new MediaPlayer();
            player = p;
            p.Volume = .7;
            p.MediaEnded += delegate
            {
                if (player == p)
                    Stop();
            };
            p.MediaFailed += delegate
            {
                if (player == p)
                    Stop();
            };
            p.Open(new Uri(choices[next % choices.Length]));
            p.Play();
        }
        catch
        {
            Stop();
        }
    }
    public static void Pause()
    {
        if (voice != null)
        {
            if (paused)
                voice.Resume();
            else
                voice.Pause();
            paused = !paused;
            return;
        }
        if (player == null)
            return;
        if (paused)
            player.Play();
        else
            player.Pause();
        paused = !paused;
    }
    public static bool paused;
}
