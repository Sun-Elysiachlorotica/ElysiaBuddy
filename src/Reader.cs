using System;
using System.Speech.Synthesis;
using System.Windows;

static partial class Clips
{
    static SpeechSynthesizer voice;
    static Action<string> notice;
    public static bool AutoRead = true, ActionOnly;
    public static bool Speaking
    {
        get {
            return voice != null || player != null || Recording;
        }
    }
    public static bool Configured()
    {
        return true;
    }
    public static void StopComment(Action<string> display)
    {
        if (notice == display)
            Stop();
    }
    public static void StopChatReading(Action<string> comment)
    {
        if (notice != null && notice != comment)
            Stop();
    }
    static void CancelSpeech()
    {
        var old = voice;
        voice = null;
        if (old != null)
        {
            try
            {
                old.SpeakAsyncCancelAll();
                old.Dispose();
            }
            catch
            {
            }
        }
        var reset = notice;
        notice = null;
        if (reset != null)
            reset(ChatService.Title);
    }
    public static void SpeakIfEnabled(string text, Action<string> info)
    {
        if (AutoRead)
            ReadReply(text, info);
    }
    public static void ReadReply(string text, Action<string> info)
    {
        if (Muted || Recording || string.IsNullOrWhiteSpace(text))
            return;
        Stop();
        try
        {
            var speech = new SpeechSynthesizer();
            voice = speech;
            notice = info;
            foreach (var item in speech.GetInstalledVoices())
            {
                if (item.Enabled && item.VoiceInfo.Culture.Name == "zh-CN")
                {
                    speech.SelectVoice(item.VoiceInfo.Name);
                    break;
                }
            }
            var ui = Application.Current.Dispatcher;
            speech.SpeakCompleted += (s, e) =>
                ui.BeginInvoke(new Action(() =>
                                          {
                                              if (voice != speech)
                                                  return;
                                              Stop();
                                              if (e.Error != null)
                                                  info("朗读失败，请检查系统语音");
                                          }));
            info("小笺正在说话…");
            speech.SpeakAsync(text);
        }
        catch
        {
            Stop();
            info("朗读失败，请检查系统语音");
        }
    }
}
