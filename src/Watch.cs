using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using D = System.Drawing;
using Forms = System.Windows.Forms;

partial class Buddy
{
    WatchCard watchCard;
    bool pickingWatch;
    GptClient watchRequest;
    readonly DispatcherTimer watchTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    D.Rectangle watchArea, watchDesktop;
    byte[] watchSignature;
    string watchLast;
    double watchNext, watchHideAt, watchRetryAt;
    int watchEpoch;
    double watchAnchor = -1;
    void ScheduleWatch(double from)
    {
        watchAnchor = from;
        watchNext = from + watchOptions.Interval;
    }

    async void ToggleWatch(bool continuous)
    {
        if (watchCard != null)
        {
            StopWatch();
            return;
        }
        if (ChatService.Offline)
        {
            OpenApi();
            return;
        }
        if (pickingWatch || testing)
            return;
        if (!IsVisible)
            Home();
        if (talk != null && talk.WatchInUse)
        {
            MessageBox.Show(this, "请等听写或本次对话结束后再开启。", "小笺 · 主动看屏");
            return;
        }
        pickingWatch = true;
        var old = Opacity;
        var letter = talk != null && talk.IsVisible ? talk : null;
        D.Rectangle area = D.Rectangle.Empty;
        try
        {
            Opacity = 0;
            if (letter != null)
                letter.Opacity = 0;
            await Task.Delay(300);
            if (!IsVisible)
                return;
            var dpi = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
            area = Talk.PickForWatch(dpi, WatchOptions.Label(watchOptions.Interval), continuous);
        }
        catch (Exception)
        {
            Opacity = old;
            if (IsVisible)
                MessageBox.Show(this, "暂时无法选取画面，请稍后重新开启。", "小笺 · 主动看屏");
        }
        finally
        {
            Opacity = old;
            if (letter != null)
                letter.Opacity = 1;
            pickingWatch = false;
        }
        if (area.IsEmpty || !IsVisible)
            return;
        if (area.Width < 64 || area.Height < 48)
        {
            MessageBox.Show(this, "选区太小啦，请重新框选稍大一些的画面。", "小笺 · 主动看屏");
            return;
        }
        try
        {
            BeginWatch(area, continuous);
        }
        catch
        {
            StopWatch();
            MessageBox.Show(this, "主动看屏未能启动，请重新选择。", "小笺 · 主动看屏");
        }
    }
    void BeginWatch(D.Rectangle area, bool continuous = false)
    {
        watchEpoch++;
        watchArea = area;
        watchDesktop = Forms.SystemInformation.VirtualScreen;
        watchSignature = null;
        watchLast = null;
        watchRetryAt = 0;
        watchHideAt = 0;
        trail = continuous ? new WatchTrail() : null;
        nextLocal = 0;
        watchAnchor = -1;
        watchNext = clock.Elapsed.TotalSeconds + (continuous ? 7 : 4);
        watchCard = new WatchCard(this, StopWatch, continuous);
        watchCard.Closed += WatchCardClosed;
        UpdateWatch(Chatting ? "收起信箱后开始" : WatchIdle);
        watchCard.Show();
        SystemEvents.DisplaySettingsChanged += WatchDisplayChanged;
        SystemEvents.SessionSwitch += WatchSessionChanged;
        SystemEvents.PowerModeChanged += WatchPowerChanged;
        watchTimer.Tick += WatchTick;
        watchTimer.Start();
    }
    void WatchDisplayChanged(object s, EventArgs e)
    {
        RequestWatchStop();
    }
    void WatchSessionChanged(object s, SessionSwitchEventArgs e)
    {
        RequestWatchStop();
    }
    void WatchPowerChanged(object s, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend)
            RequestWatchStop();
    }
    void RequestWatchStop()
    {
        if (!Dispatcher.HasShutdownStarted)
            Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(StopWatch));
    }
    void WatchCardClosed(object sender, EventArgs e)
    {
        if (sender == watchCard)
            StopWatch(true);
    }
    void StopWatch()
    {
        StopWatch(false);
    }
    void StopWatch(bool alreadyClosed)
    {
        if (watchCard == null)
            return;
        var card = watchCard;
        watchCard = null;
        watchTimer.Stop();
        watchTimer.Tick -= WatchTick;
        SystemEvents.DisplaySettingsChanged -= WatchDisplayChanged;
        SystemEvents.SessionSwitch -= WatchSessionChanged;
        SystemEvents.PowerModeChanged -= WatchPowerChanged;
        CancelWatchRequest();
        if (trail != null)
        {
            trail.Clear(true);
            trail = null;
            if (talk != null)
                talk.ClearActivity();
        }
        watchSignature = null;
        watchLast = null;
        watchArea = D.Rectangle.Empty;
        card.Closed -= WatchCardClosed;
        if (!alreadyClosed)
            card.Close();
    }
    void CancelWatchRequest()
    {
        watchEpoch++;
        var request = watchRequest;
        watchRequest = null;
        if (request != null)
            request.Cancel();
        Clips.StopComment(CommentAudioStatus);
    }
    void PauseForChat()
    {
        if (watchCard == null)
            return;
        if (trail != null)
            trail.Clear(false);
        CancelWatchRequest();
        watchHideAt = 0;
        UpdateWatch("聊天中 · 已暂停");
    }
    void UpdateWatch(string status, string note = null)
    {
        if (watchCard == null)
            return;
        if (watchCard.Update(status, note))
            PlaceWatch();
    }
    void PlaceWatch()
    {
        if (watchCard != null && IsVisible)
            watchCard.Position(AreaAtPet(), new Rect(Left, Top, Width, Height));
    }
    static D.Rectangle WatchMask(Window w)
    {
        var a = w.PointToScreen(new Point(0, 0));
        var b = w.PointToScreen(new Point(w.ActualWidth, w.ActualHeight));
        return D.Rectangle.FromLTRB((int)Math.Floor(a.X) - 3, (int)Math.Floor(a.Y) - 3,
                                    (int)Math.Ceiling(b.X) + 3, (int)Math.Ceiling(b.Y) + 3);
    }
    bool Chatting
    {
        get {
            return talk != null && talk.WatchBlocked;
        }
    }
    bool MenuShowing
    {
        get {
            return choosingModel || ContextMenu.IsOpen || (tray != null && tray.ContextMenu.IsOpen);
        }
    }
    bool ValidTurn(int epoch, GptClient client)
    {
        return watchCard != null && watchEpoch == epoch && watchRequest == client && IsVisible &&
               watchCard.IsVisible && watchDesktop == Forms.SystemInformation.VirtualScreen;
    }
    bool CanComment(Func<bool> pause)
    {
        return !Chatting && !Clips.Speaking && !IsMouseCaptured && !MenuShowing && !pause();
    }
    void CommentAudioStatus(string status)
    {
        if (watchCard == null || watchLast == null || watchHideAt <= clock.Elapsed.TotalSeconds)
            return;
        if (status.Contains("失败"))
            UpdateWatch("朗读失败", watchLast);
        else if (status.Contains("正在说话"))
            UpdateWatch("正在朗读", watchLast);
        else if (status.Contains("正在合成"))
            UpdateWatch("正在准备语音", watchLast);
        else
            UpdateWatch("小笺 · 看屏中", watchLast);
    }
    void WatchTick(object sender, EventArgs e)
    {
        if (testing)
            return;
        if (trail != null)
            Observe(WatchFrame.SequenceCapture, WatchComment.Ask, WatchGuard.Pause);
        else
            Observe(WatchFrame.Capture, WatchComment.Ask, WatchGuard.Pause);
    }
    async void Observe(Func<D.Rectangle, D.Rectangle[], byte[], WatchFrame> capture,
                       Func<GptClient, WatchFrame, string, Task<string>> describe, Func<bool> pause)
    {
        try
        {
            await Sample(capture, describe, pause);
        }
        catch
        {
            StopWatch();
        }
    }
    async Task Sample(Func<D.Rectangle, D.Rectangle[], byte[], WatchFrame> capture,
                      Func<GptClient, WatchFrame, string, Task<string>> describe, Func<bool> pause)
    {
        if (watchCard == null)
            return;
        if (!IsVisible || !watchCard.IsVisible || watchDesktop != Forms.SystemInformation.VirtualScreen)
        {
            StopWatch();
            return;
        }
        double now = clock.Elapsed.TotalSeconds;
        if (trail != null)
        {
            trail.Expire(now);
            if (now - lastCommentAt > 180)
                watchLast = null;
        }
        if (Chatting)
        {
            if (trail != null)
                trail.Clear(false);
            if (watchRequest != null)
                CancelWatchRequest();
            watchHideAt = 0;
            UpdateWatch("收起信箱后继续");
            return;
        }
        if (pause())
        {
            if (trail != null)
            {
                trail.Clear(true);
                watchLast = null;
                watchSignature = null;
            }
            if (watchRequest != null || watchHideAt > 0)
                CancelWatchRequest();
            watchHideAt = 0;
            UpdateWatch("看屏已暂停");
            return;
        }
        if (watchRequest != null)
            return;
        if (watchHideAt > now && trail == null)
            return;
        if (watchHideAt <= now)
            watchHideAt = 0;
        if (now < watchRetryAt)
            return;
        if (trail == null)
        {
            if (now < watchNext || !CanComment(pause))
            {
                UpdateWatch(WatchIdle);
                return;
            }
        }
        else
        {
            if (watchHideAt == 0)
                UpdateWatch(WatchIdle);
            if (now < nextLocal || MenuShowing || IsMouseCaptured)
                return;
            nextLocal = now + 3;
        }
        var client = new GptClient();
        watchRequest = client;
        var epoch = watchEpoch;
        try
        {
            var rect = watchArea;
            var masks = new[] { WatchMask(this), WatchMask(watchCard) };
            var previous = trail == null ? watchSignature : null;
            var shot = await Task.Run(() => capture(rect, masks, previous));
            if (!ValidTurn(epoch, client))
                return;
            if (trail != null)
            {
                if (pause())
                {
                    trail.Clear(true);
                    watchLast = null;
                    watchSignature = null;
                    return;
                }
                if (shot == null || Chatting || MenuShowing || IsMouseCaptured)
                {
                    trail.Clear(false);
                    return;
                }
                trail.Push(shot, now);
                if (now < watchNext || watchHideAt > now || Clips.Speaking)
                    return;
                shot.Batch = trail.Take(watchSignature, now);
                if (shot.Batch == null)
                    return;
            }
            else
            {
                watchNext = clock.Elapsed.TotalSeconds + 6;
                if (shot == null || !CanComment(pause))
                    return;
            }
            var last = watchLast;
            ScheduleWatch(clock.Elapsed.TotalSeconds);
            UpdateWatch("正在看…");

            var reply = await Task.Run(() => describe(client, shot, last));
            if (!ValidTurn(epoch, client))
                return;
            if (trail != null)
            {
                if (pause())
                {
                    trail.Clear(true);
                    watchLast = null;
                    watchSignature = null;
                    return;
                }
                trail.Remember(shot.Batch);
            }
            watchSignature = shot.Signature;
            if (reply == null || !CanComment(pause))
            {
                UpdateWatch(WatchIdle);
                return;
            }
            watchLast = reply;
            lastCommentAt = clock.Elapsed.TotalSeconds;
            var time = clock.Elapsed.TotalSeconds;
            ScheduleWatch(time);
            watchHideAt = Math.Min(time + 16, watchNext);
            UpdateWatch("小笺 · 看屏中", reply);
            if (watchOptions.ReadAloud && !Clips.Muted)
            {
                if (Clips.Configured())
                    Clips.ReadReply(reply, CommentAudioStatus);
                else
                    UpdateWatch("缺少朗读音源", reply);
            }
        }
        catch (Exception ex)
        {
            if (!ValidTurn(epoch, client))
                return;
            if (ex is WorkBuddyLoginException)
            {
                StopWatch();
                if (!testing)
                    MessageBox.Show(this, ex.Message, "主动看屏已停止");
                return;
            }
            var time = clock.Elapsed.TotalSeconds;
            watchRetryAt = time + 12;
            ScheduleWatch(time);
            string why =
                ex.GetType() == typeof(Exception) || ex is TimeoutException ? ex.Message : "检查网络或屏幕权限";
            UpdateWatch("看屏暂不可用", why.TrimEnd('。') + "。稍后按设定间隔重试。");
        }
        finally
        {
            if (watchRequest == client)
                watchRequest = null;
        }
    }
}
