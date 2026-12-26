using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Automation;

// Keep help beside the controls, without introducing a permanent help panel.
static class Hints
{
    public const int Delay = 850;
    public static void Set(FrameworkElement target, string help)
    {
        Set(target, () => help);
    }
    public static void Set(FrameworkElement target, Func<string> help)
    {
        var text = new TextBlock { Text = help(),
                                   FontFamily = new FontFamily("Microsoft YaHei UI"),
                                   FontSize = 12.5,
                                   LineHeight = 19,
                                   TextWrapping = TextWrapping.Wrap,
                                   MaxWidth = 226,
                                   Foreground = Talk.Paint("#64374F") };
        var tip = new ToolTip { Content = text,
                                Placement = target is MenuItem ? PlacementMode.Top : PlacementMode.Mouse,
                                Template = (ControlTemplate)Buddy.LetterSkin["Note"],
                                IsHitTestVisible = false,
                                HasDropShadow = false,
                                HorizontalOffset = 0,
                                VerticalOffset = target is MenuItem ? -1 : 5 };
        target.ToolTip = tip;
        AutomationProperties.SetHelpText(target, text.Text);
        ToolTipService.SetInitialShowDelay(target, Delay);
        ToolTipService.SetBetweenShowDelay(target, 0);
        ToolTipService.SetShowDuration(target, 8500);
        ToolTipService.SetShowOnDisabled(target, true);
        target.ToolTipOpening += (s, e) =>
        {
            if (e.OriginalSource != target)
                return;
            if (Mouse.LeftButton == MouseButtonState.Pressed || Mouse.RightButton == MouseButtonState.Pressed)
            {
                e.Handled = true;
                return;
            }
            text.Text = help();
            AutomationProperties.SetHelpText(target, text.Text);
        };
    }
    static string Explain(string label)
    {
        switch (label)
        {
        case "信箱":
            return "打开信箱，和爱莉聊天、发图片或视频。";
        case "看屏":
            return "框选或按空格选整屏，Esc 取消。寄出后才会把截图发给 " + ChatService.Recipient + "。";
        case "欢呼":
            return "让爱莉为你欢呼，播放欢呼动作和台词。";
        case "飞吻":
            return "让爱莉送你一个飞吻，播放对应台词。";
        case "更多":
            return "管理对话服务、主动看屏、声音和桌宠位置。";
        case "主动看屏":
            return "框选后自动把选区截图发给 " + ChatService.Recipient +
                   "。再点可停止。间隔和朗读可在「看屏设置」中调整。";
        case "连续看屏":
            return "手动框选后每约 3 秒在本机比较画面，每轮最多发 3 张给 " + ChatService.Recipient +
                   "。可问信箱「我刚才在干什么？」。切换模式前先停止。";
        case "看屏设置":
            return "选择主动点评的最短间隔和是否自动朗读。修改后立即生效，重启后保留。";
        case "自动朗读点评":
            return "按当前语音设置读出新点评。独立于信箱朗读，静音时不播放。关闭会停止当前点评的朗读。";
        case "退出":
            return "关闭桌宠和托盘图标，停止播放和听写。";
        case "对话服务":
            return "使用自定义 API、Codex 或 WorkBuddy。服务之间的记录和记忆分开保存。";
        case "自定义 API":
            return "配置兼容 OpenAI Chat Completions 的地址、模型与密钥。打开设置会停止看屏。";
        case "GPT · Codex":
            return "使用已登录的 ChatGPT 账户和 Codex 额度，默认使用 Astra。";
        case "WorkBuddy":
            return "使用腾讯 WorkBuddy Code 的账户和额度，需先完成命令行登录。";
        case "选择模型":
            return "选择当前服务的聊天和看屏模型。切换模型会停止主动看屏，保留聊天和草稿。";
        case "登录 WorkBuddy":
            return "选择 Chinese Site 完成浏览器授权。若已进入命令行，输入 /login 并回车。";
        case "朗读音源目录":
            return "打开 VoiceKit 的 Reference 目录。安装引擎后放入 reference.wav 和同名文字稿。";
        case "专属声线":
            return "使用本机的 elysia.onnx 微调模型，关闭时使用基础模型。需先准备引擎和音源。";
        case "系统朗读":
            return "没有配置本地声线时，可在本次运行中用 Windows 语音朗读。";
        case "显卡加速":
            return "优先使用本机 CUDA，加载失败时尝试 CPU。需先配置语音引擎与音源。";
        case "声音":
            return "调整朗读和静音，或播放原声台词。";
        case "贴边收起":
            return "开启后，拖到屏幕边缘松手只留小信封。点信封就能展开。";
        case "鼠标跟随":
            return "开启后，爱莉会朝鼠标移动的方向轻轻转头。";
        case "回到右下角":
            return "让爱莉从隐藏或贴边状态回到主屏幕右下角。";
        case "隐藏":
            return "收起桌宠和信箱。双击系统托盘里的信封就能找回爱莉。";
        case "静音":
            return "关闭或恢复桌宠的全部声音，动作和聊天不受影响。";
        case "自动朗读回复":
            return "自动读出信箱里的新回复。主动点评的朗读在「看屏设置」中单独控制。";
        case "暂停 / 继续":
            return Clips.paused ? "从暂停处继续播放。" : "暂停当前语音，再点一次继续。";
        case "停止朗读":
            return "停止正在播放的声音，取消后续语音合成。";
        case "原声台词":
            return "选择一段本机保存的角色原声播放。";
        case "打开原声文件夹":
            return "打开原声目录，按问候、欢呼等动作分类查看录音。";
        case "给我打气":
            return "把打气请求填到空白输入框，改好后再点寄出。";
        case "清空":
            return "确认后删除本机的聊天记录，不会清除长期记忆。";
        case "寄出":
            return "把文字、所选画面和相关上下文发送给 " + ChatService.Recipient + "，使用 " +
                   ChatService.Quota + " 额度。也可按回车。";
        case "说话":
            return "用普通话听写，最长 45 秒。转成文字后可修改，再点寄出。";
        case "结束":
            return "停止听写，把听到的内容放进输入框，核对后再寄出。";
        case "＋":
            return "选取最多 4 张图片或 1 个视频，也可以拖入信箱。视频只发送抽取的画面。";
        case "×":
            return "收起信箱并停止播放。未寄出的截图会丢弃。也可按 Esc。";
        case "移除":
            return "移除这次要寄出的附件，保留文字和原文件。";
        case "上一张":
            return "查看上一张画面，也可以按左方向键。";
        case "下一张":
            return "查看下一张画面，也可以按右方向键。";
        default:
            if (label.EndsWith(" 秒") || label.EndsWith(" 分钟"))
                return "画面明显变化时，最多每 " + label + " 发送一次。间隔越短，可能使用的额度越多。";
            if (label.StartsWith("播放"))
                return "播放「" + label.Substring(2) + "」对应的本地原声台词。";
            return null;
        }
    }
    public static void Action(FrameworkElement target, string label)
    {
        if (Explain(label) == null)
            throw new ArgumentException("缺少控件说明 " + label);
        // WPF disables the parent MenuItem tooltip while a submenu is open.
        // The visible row remains available for hover help.
        var menu = target as MenuItem;
        if (menu != null)
            menu.Loaded += delegate
            {
                if (!menu.HasItems)
                    return;
                var row = menu.Template.FindName("Row", menu) as Border;
                if (row == null || row.ToolTip != null)
                    return;
                Set(row, Explain(label));
                ((ToolTip)row.ToolTip).Placement = PlacementMode.Top;
                ((ToolTip)row.ToolTip).VerticalOffset = -1;
            };
        Set(target,
            () =>
            {
                var border = target as Border;
                var child = border == null ? null : border.Child as TextBlock;
                return Explain(label == "说话" && child != null && child.Text == "结束" ? "结束" : label);
            });
    }
}
