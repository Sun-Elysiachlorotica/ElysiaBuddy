using System;
using System.Speech.Synthesis;
using System.Windows;

static partial class Clips
{
    static SpeechSynthesizer voice;
    public static bool SystemVoice;
    public static bool Configured(){return HasReference() || SystemVoice;}
    static void CancelSystem()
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
    }
    static void ReadSystem(string text, Action<string> info)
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
            info("爱莉正在说话…");
            speech.SpeakAsync(text);
        }
        catch
        {
            Stop();
            info("朗读失败，请检查系统语音");
        }
    }
}
