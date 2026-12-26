using System;
using System.Globalization;
using System.Speech.Recognition;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
sealed partial class Talk
{
    SpeechRecognitionEngine listener;
    Border mic;
    readonly DispatcherTimer limit = new DispatcherTimer { Interval = TimeSpan.FromSeconds(45) };
    static string idle
    {
        get {
            return ChatService.Title;
        }
    }
    void MicUI(DockPanel composer)
    {
        mic = Pill("说话", "#9B315C", "#FCE4ED", Listen);
        mic.VerticalAlignment = VerticalAlignment.Center;
        mic.Padding = new Thickness(8, 8, 8, 8);
        mic.Margin = new Thickness(0, 0, 5, 0);

        DockPanel.SetDock(mic, Dock.Right);
        composer.Children.Add(mic);
        limit.Tick += delegate
        {
            StopInput(true);
        };
        IsVisibleChanged += delegate
        {
            if (!IsVisible)
            {
                StopInput(false);
                StopOutput();
            }
        };
    }
    void ResetMic()
    {
        Clips.Recording = false;
        limit.Stop();
        mic.Background = Paint("#FCE4ED");
        ((TextBlock)mic.Child).Text = "说话";
        ((TextBlock)mic.Child).Foreground = Paint("#9B315C");
        mic.IsEnabled = true;
    }
    void StopInput(bool finish)
    {
        var r = listener;
        if (r == null)
            return;
        limit.Stop();
        if (finish)
        {
            try
            {
                mic.IsEnabled = false;
                status.Text = "正在转写…";
                r.RecognizeAsyncStop();
                return;
            }
            catch
            {
            }
        }
        listener = null;
        try
        {
            r.RecognizeAsyncCancel();
            r.Dispose();
        }
        catch
        {
        }
        ResetMic();
        status.Text = idle;
    }
    void InsertWords(string t)
    {
        int room = input.MaxLength - input.Text.Length;
        if (room < 1)
            return;
        input.CaretIndex = input.Text.Length;
        input.SelectedText = t.Substring(0, Math.Min(room, t.Length));
        input.CaretIndex = input.Text.Length;
    }
    void Listen()
    {
        if (listener != null)
        {
            StopInput(true);
            return;
        }
        if (busy || decoding)
            return;
        if (input.Text.Length >= input.MaxLength)
        {
            status.Text = "输入已达上限";
            return;
        }
        StopOutput();
        try
        {
            var r = new SpeechRecognitionEngine(new CultureInfo("zh-CN"));
            listener = r;
            Clips.Recording = true;
            r.LoadGrammar(new DictationGrammar());
            int count = 0;
            r.SpeechRecognized += (s, e) =>
            {
                string t = e.Result.Text;
                Dispatcher.BeginInvoke(new Action(() =>
                                                  {
                                                      if (listener != r || string.IsNullOrWhiteSpace(t))
                                                          return;
                                                      InsertWords(t);
                                                      count++;
                                                      if (input.Text.Length == input.MaxLength)
                                                          StopInput(true);
                                                  }));
            };
            r.RecognizeCompleted += (s, e) =>
            {
                bool error = e.Error != null;
                Dispatcher.BeginInvoke(new Action(() =>
                                                  {
                                                      if (listener != r)
                                                          return;
                                                      listener = null;
                                                      ResetMic();
                                                      r.Dispose();
                                                      FocusInput();
                                                      status.Text = error        ? "语音识别失败"
                                                                    : count == 0 ? "没听清，请再说一次"
                                                                                 : "已转写，请核对后寄出";
                                                  }));
            };
            r.SetInputToDefaultAudioDevice();
            r.RecognizeAsync(RecognizeMode.Multiple);
            ((TextBlock)mic.Child).Text = "结束";
            mic.Background = Paint("#B33665");
            ((TextBlock)mic.Child).Foreground = Paint("#FFFFFF");
            status.Text = "正在听 · 点结束停止";
            limit.Start();
        }
        catch
        {
            StopInput(false);
            status.Text = "麦克风不可用";
            MessageBox.Show(this, "请检查默认麦克风、Windows 麦克风权限和中文语音识别组件。", "语音输入");
        }
    }
    void StopOutput()
    {
        Clips.Stop();
    }
}
