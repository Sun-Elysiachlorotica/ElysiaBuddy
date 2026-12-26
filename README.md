<div align="center">
  <img src="docs/bunny.png" width="156" alt="抱着信封的送信兔小笺">
  <h1>LetterBuddy · 小笺</h1>
  <p>一只住在 Windows 桌面的送信兔。给它寄一封信，附上图片，或者框出一块屏幕一起看。</p>
  <p>
    <a href="https://github.com/sky1145142024/LetterBuddy/releases/latest"><b>下载 Windows 版</b></a>
    · <a href="#connect">接入 API</a>
    · <a href="#privacy">隐私与数据</a>
    · <a href="LICENSE">MIT License</a>
  </p>
</div>

<p align="center">
  <img width="303" src="docs/chat.png" alt="小笺的信箱">
  &nbsp;
  <img width="360" src="docs/api.png" alt="自定义 API 配置窗口">
</p>

## 第一次使用

1. 在 [Releases](https://github.com/sky1145142024/LetterBuddy/releases/latest) 下载文件名含 **win-x64** 的 ZIP，解压到自己有写入权限的目录。GitHub 自动提供的 Source code 压缩包只含源码。
2. 双击 **LetterBuddy.exe**，让旁边的 LetterBuddy.exe.config 保持原位。适用于 Windows 10 / 11 x64，需 .NET Framework 4.8。发布包未进行代码签名。
3. 双击小笺打开信箱。首次启动处于未连接状态，点击信箱顶部的「点此连接 API」。也可以右键小笺或托盘信封，依次选择 **更多 → 对话服务 → 自定义 API**。
4. 配置完成后发一句「你好」，确认能收到回信。需要识图时，再试着拖入一张不含隐私的图片并寄出。

无需为基础功能安装 Python、Node.js 或显卡驱动工具包。项目没有附送账号、密钥或模型额度。

<a id="connect"></a>
## 把自己的 API 接进来

选择顶部预设会填写服务地址，并清空正在输入的模型和密钥。也可以直接填写其他兼容服务。**先确认服务地址属于你信任的提供商，再输入密钥。**

| 选项 | Base URL | Model ID 示例 | API Key |
| --- | --- | --- | --- |
| [OpenAI](https://developers.openai.com/api/docs/models/gpt-4.1-mini) | <code>https://api.openai.com/v1</code> | <code>gpt-4.1-mini</code> | 在 [OpenAI 控制台](https://platform.openai.com/api-keys) 创建 |
| [DeepSeek](https://api-docs.deepseek.com/) | <code>https://api.deepseek.com</code> | <code>deepseek-flash</code> | 在 [DeepSeek 控制台](https://platform.deepseek.com/api_keys) 创建 |
| [Ollama](https://docs.ollama.com/api/openai-compatibility) | <code>http://localhost:11434/v1</code> | 填写本机 ollama list 中完整的模型名，包括标签 | 本机免密服务留空 |
| 其他兼容网关 | 服务商提供的 HTTPS 根路径，含必要的版本号 | 服务商后台显示的完整模型 ID | 该网关签发的密钥 |

模型名只是填写示例。可用型号、视觉能力、价格和账户权限以服务商为准。

1. **服务地址**可填根路径或完整的 <code>/chat/completions</code> 路径。程序只会补上这段后缀，不会自动加 <code>/v1</code>。不要填聊天网页、控制台网址或密钥。远程服务使用 HTTPS，HTTP 仅允许 localhost、127.0.0.1 和 IPv6 回环地址。
2. **模型名称**填 API 接收的 ID，保留大小写及标签。请不要填写网页上的营销名称。
3. **API Key** 只粘贴密钥本身，程序会加上 Bearer 前缀。请勿把密钥发给小笺、写进源码或贴到 Issue。
4. 点 **测试连接**。程序向目标地址发一句固定问候，不附带聊天、记忆或截图。这次请求可能计费。成功仅说明文字接口可用。
5. 点 **保存并使用**。设置只在这台电脑生效。再次打开窗口时不回显密钥。地址相同且密钥栏留空时沿用旧值，修改地址后需重新输入密钥。点「移除」可删除保存的配置。若密钥泄露，还需在服务商后台撤销。

**只想本地运行？** 先启动 Ollama 并确认已有模型。在 PowerShell 运行以下命令，复制 NAME 列的一项到模型栏。选择 Ollama 预设，留空密钥并测试。若要看屏，请使用支持图像输入的本地模型。

~~~powershell
ollama list
~~~

### 支持的协议

应用发送非流式 [Chat Completions](https://developers.openai.com/api/reference/resources/chat) 请求，使用 system 和 user 两条消息，读取 <code>choices[0].message.content</code> 中的文本。图片通过 [image_url](https://developers.openai.com/api/docs/guides/images-vision) 的 JPEG 数据 URL 提交。仅支持 Responses、Anthropic Messages、SSE 或自定义签名的端点需要另配兼容网关。应用不会自动跟随 HTTP 重定向。

### 可选的命令行服务

「更多 → 对话服务」也可以选择已登录的 GPT · Codex 或 WorkBuddy。它们各自使用本机命令行登录和权限，不需要填写上面的 API Key。选择服务后点「选择模型」查看实际列表。

- **Codex** 使用 Windows 桌面版安装在本机用户目录下的 codex.exe 和 [app-server](https://learn.chatgpt.com/docs/app-server)。需要已登录的 ChatGPT 账户。
- **WorkBuddy** 需要安装在标准 Program Files 目录的 x64 Node.js 和 [腾讯命令行](https://www.codebuddy.cn/docs/cli/quickstart)。在 LetterBuddy.exe 所在目录打开 PowerShell，执行下方命令，再选择「登录 WorkBuddy」完成授权。命令行组件单独安装，版本和访问权限可能变化。

~~~powershell
npm install --prefix .\WorkBuddy --ignore-scripts --no-fund --no-audit @tencent-ai/codebuddy-code@2.191.9
~~~

## 桌面操作

| 想做什么 | 操作 |
| --- | --- |
| 打开、收起 | 双击小笺或点信封。拖到屏幕边缘松手可收起，单击露出的信封恢复。滚轮调整大小 |
| 聊天和记忆 | 输入「以后叫我小星」「记住我喜欢桂花茶」「你记得我什么」「忘记全部记忆」。清空对话与清除长期记忆分开 |
| 图片与视频 | 点加号或拖入最多 4 张图片或 1 个视频。视频仅取最多 6 帧，不传声音。视频和 WebP 需自备可信的 [FFmpeg](https://ffmpeg.org/download.html)，把 ffmpeg.exe 放到程序旁 |
| 朗读与听写 | 「更多 → 声音」控制系统朗读。右键一条回复可重读。「说话」使用 Windows 普通话听写，转写后需手动寄出。可用性取决于已安装的系统语音和麦克风权限 |
| 找回或退出 | 双击系统托盘里的信封，或再次运行程序。右键选「退出」关闭 |

### 让小笺一起看屏幕

- **看屏**只截取一次。框选后可预览或移除，寄出时才发给所选服务。
- **更多 → 主动看屏**在选区明显变化时发送一张图。**更多 → 连续看屏**约每 3 秒在本机取样，把最近 30 秒内最多 3 张变化画面按时间顺序作为一组发送。可以问信箱「我刚才在干什么？」查看最近 3 分钟内的判断。模型可能漏看或误判。
- 两种自动模式每次启动都关闭，手动框选后几秒钟开始首次分析。之后在「看屏设置」选择最短间隔，默认 2 分钟，可选 15 秒至 10 分钟。图片越多、间隔越短，可能消耗越多额度。
- 空格选整屏，Esc 取消。**选区固定在屏幕坐标上**，经过的通知和其他窗口也可能被发送。打开信箱会暂停。查看私人内容前请点状态条「停止」。自动过滤无法识别所有敏感内容。

<a id="privacy"></a>
## 隐私与数据

程序不内置公共转发服务器。消息、角色说明、近期上下文、匹配的记忆和所选附件由当前服务处理。自动看屏会发送选区画面及近期观察。服务商或命令行工具可能有自己的日志、保留策略和费用，请先了解再使用。

桌宠在 <code>%LOCALAPPDATA%\LetterBuddy</code> 下保存设置。自定义 API 配置、最近 12 轮对话和长期记忆使用 [Windows DPAPI CurrentUser](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.dataprotectionscope) 加密。它不防范同一 Windows 用户下的恶意程序。不要分享这个目录。

当前保存一套自定义 API 配置。同一地址切换模型会沿用历史，替换地址会创建独立历史。移除配置不会删除旧历史文件。自动看屏缓存只在内存中，停止后清除；手动寄出的截图可能出现在文字回复中。若要彻底重置，先退出应用，再备份并移走该数据目录。此操作也会移走自备录音。

## 自定义形象

内置形象由 [Mascot.cs](src/Mascot.cs) 绘制。也可以在程序旁创建 Skins 目录，自备有权使用的正方形透明 PNG 文件。重启后加载，缺失的动作使用内置图。

~~~text
LetterBuddy.exe
LetterBuddy.exe.config
Skins/
  idle.png    默认
  kiss.png    飞吻
  cheer.png   欢呼
~~~

在「更多 → 声音 → 原声台词 → 打开原声文件夹」可按动作放入自己的 WAV 或 MP3。动态回复使用 Windows 系统朗读。公开版不附带第三方角色资源、配音样本或训练权重。

## 常见问题

| 现象 | 先检查 |
| --- | --- |
| 401 / 403 | 确认密钥与地址属于同一平台，且账号有该模型的访问权限 |
| 404 | 核对路径中的版本号、模型 ID，以及是否支持 Chat Completions |
| 429 | 核对额度或限速，调长看屏间隔 |
| 文字正常，识图失败 | 用一张小 JPG 测试，确认模型和网关支持多模态及 Base64 图片 |
| 连接失败或超时 | 确认网络、证书、本机服务端口和代理。程序不会把密钥转发到重定向地址 |
| 程序没出现 | 检查托盘、解压目录和 .NET Framework 4.8。构建前请先退出正在运行的同目录程序 |

## 从源码构建

在 Windows x64 上用 PowerShell 打开仓库根目录。构建脚本使用 .NET Framework 自带的 C# 编译器和 WPF，无需 NuGet 恢复。

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test
.\out\LetterBuddy.exe
~~~

测试仅使用本机回环模拟服务，不需要真实密钥。可选的 <code>-Preview</code> 还会在 out 中输出界面预览。提交改动前请阅读 [贡献指南](CONTRIBUTING.md)。项目代码和内置兔子按 [MIT](LICENSE) 许可，外部服务、可选工具及自备素材遵循各自条款。
