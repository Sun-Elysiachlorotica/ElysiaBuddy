using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

sealed class WatchOptions
{
    internal static readonly int[] Seconds = { 15, 30, 60, 120, 300, 600 };
    internal static string Label(int seconds)
    {
        return seconds < 60 ? seconds + " 秒" : seconds / 60 + " 分钟";
    }
    internal int Interval = 120;
    internal bool ReadAloud = true;
    readonly string file;
    internal WatchOptions(string path)
    {
        file = path;
        if (file == null)
            return;
        try
        {
            if (!File.Exists(file))
                return;
            var lines = File.ReadAllLines(file);
            int n;
            bool read;
            if (lines.Length != 2 || !int.TryParse(lines[0], out n) || Array.IndexOf(Seconds, n) < 0 ||
                !bool.TryParse(lines[1], out read))
                return;
            Interval = n;
            ReadAloud = read;
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    internal void Save(int seconds, bool read)
    {
        if (Array.IndexOf(Seconds, seconds) < 0)
            throw new ArgumentOutOfRangeException("seconds");
        if (file != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllLines(temp, new[] { seconds.ToString(), read.ToString() });
                if (File.Exists(file))
                    File.Replace(temp, file, null);
                else
                    File.Move(temp, file);
            }
            finally
            {
                if (File.Exists(temp))
                    File.Delete(temp);
            }
        }
        Interval = seconds;
        ReadAloud = read;
    }
}

partial class Buddy
{
    WatchOptions watchOptions;
    string WatchIdle
    {
        get {
            return (trail == null ? "看屏中 · " : "连续看屏 · ") + WatchOptions.Label(watchOptions.Interval);
        }
    }
    void SetWatchOptions(int seconds, bool read)
    {
        bool changed = seconds != watchOptions.Interval;
        try
        {
            watchOptions.Save(seconds, read);
        }
        catch (Exception)
        {
            MessageBox.Show("未能保存看屏设置，已保留原设置。", "爱莉 · 看屏设置");
            return;
        }
        if (!read)
            Clips.StopComment(CommentAudioStatus);
        if (watchCard == null || !changed)
            return;
        var now = clock.Elapsed.TotalSeconds;
        if (watchAnchor >= 0)
        {
            watchNext = watchAnchor + seconds;
            watchHideAt = Math.Min(watchHideAt, watchNext);
        }
        if (watchRequest == null && !Chatting && now >= watchHideAt && now >= watchRetryAt)
            UpdateWatch(WatchIdle);
    }
    void AddWatchOptions(MenuItem more)
    {
        var menu = Choice(more, "看屏设置");
        Toggle(menu, "自动朗读点评", () => watchOptions.ReadAloud,
               v => SetWatchOptions(watchOptions.Interval, v));
        foreach (int value in WatchOptions.Seconds)
        {
            int seconds = value;
            var it = Choice(menu, WatchOptions.Label(seconds),
                            () => SetWatchOptions(seconds, watchOptions.ReadAloud),
                            seconds == WatchOptions.Seconds[0]);
            it.IsCheckable = true;
            menu.SubmenuOpened += delegate
            {
                it.IsChecked = watchOptions.Interval == seconds;
            };
        }
    }
}
