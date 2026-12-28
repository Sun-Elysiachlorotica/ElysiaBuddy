<div align="center">
  <img src="docs/kiss.png" width="125" alt="飞吻">
  <img src="docs/smile.png" width="210" alt="爱莉捧着鲜花">
  <img src="docs/cheer.png" width="125" alt="欢呼">
  <h1>爱莉的信箱 · ElysiaBuddy</h1>
  <p>双击爱莉写一封信，给她看一张照片，或者框选一块屏幕让她陪你一起看。</p>
  <p><a href="https://github.com/Sun-Elysiachlorotica/ElysiaBuddy/releases/latest"><b>下载 Windows 原版</b></a> · <a href="#connect">接入对话服务</a> · <a href="#voice">专属声线</a> · <a href="#privacy">隐私</a></p>
</div>

## 下载和启动

v1.4.0 新增灵敏看屏和实时通话实验，保留原版的捧花图片、飞吻和欢呼表情、五组动作原声、日常与晚安参考音，以及微调后的专属声线。支持 Windows 10 / 11 x64，需 .NET Framework 4.8。程序未签名。

| 下载文件 | 用途 |
| --- | --- |
| [ElysiaBuddy-Original-v1.4.0-win-x64.zip](https://github.com/Sun-Elysiachlorotica/ElysiaBuddy/releases/download/v1.4.0/ElysiaBuddy-Original-v1.4.0-win-x64.zip) | **先下载这个主包**，约 1.24 GB。包含桌宠、原声、语音模型、CPU 推理组件、FFmpeg 和 WorkBuddy 命令行 |
| [ElysiaBuddy-Original-v1.1.0-gpu.zip](https://github.com/Sun-Elysiachlorotica/ElysiaBuddy/releases/download/v1.1.0/ElysiaBuddy-Original-v1.1.0-gpu.zip) | 可选，约 922 MB。用于 ZipVoice 的 NVIDIA 显卡加速，需配套 CUDA 运行库，无法单独运行 |

已安装 v1.3.0 的用户可以只下载[小型更新包](https://github.com/Sun-Elysiachlorotica/ElysiaBuddy/releases/download/v1.4.0/ElysiaBuddy-Original-v1.4.0-update.zip)。退出爱莉后解压到原安装目录的上一级，合并同名文件夹并替换文件。GPU 扩展沿用 v1.1.0。

1. 将主包完整解压到简短、可写的目录，如 D:\Pets。打开 **ElysiaBuddy-Original**，双击 **启动爱莉.exe**。不要把启动器和 ElysiaVoice 文件夹分开。
2. 双击爱莉打开信箱。单击摸头，按住拖动，滚轮缩放。拖到屏幕边缘可收起，点击小信封恢复。再次运行启动器可以找回隐藏的爱莉。
3. 右键爱莉或托盘信封，进入 **更多 → 对话服务**，按下方说明选择已登录的服务或配置 API。软件不附带账号、密钥或模型额度。

GitHub 自动生成的 Source code 压缩包只提供源码和小型素材。需要直接运行时请用上表的主包。旧的 [v1.0.0 重绘版](https://github.com/Sun-Elysiachlorotica/ElysiaBuddy/releases/tag/v1.0.0) 保留在历史版本中，两版的设置和聊天记录相互独立。

## 连续看屏与实时通话 · v1.4.0

- 右键「更多 → 连续看屏」，框选后约每秒采样，首次约 2 秒后尝试分析。等回复时仍在本机采样，同一时间只发送一组，最多 3 张。云端响应时间另计。
- 「更多 → 看屏设置」新增「灵敏」。连续模式遇到明显变化且画面稳定时最快 5 秒发一组，其他变化通常至少等 15 秒，长时间没有互动时放慢普通点评。原有设置保留。间隔短会增加用量。信箱输入「先别说话」暂停桌面看屏，输入「可以说话了」后收起信箱继续。
- 「更多 → 实时通话实验」另开浏览器，需 Python 3.13 x64、麦克风、Chrome 或 Edge 和有 Realtime 权限的 OpenAI API 密钥。与 WorkBuddy 独立计费。密钥仅供本机桥接进程建立本次连接，不写入文件。启动后请在 5 分钟内接通。
- 通话通过 WebRTC 传输麦克风语音。共享需另行选择，约每 3 秒检查一次，变化的画面以压缩图片发往 OpenAI，不传系统声音。通话共享没有桌面版的敏感窗口检测，请只选择安全窗口。长时间共享会增加费用。用完点击「挂断」。
- 默认使用服务原生声音。选「爱莉本地配音」会等文字生成后在本机朗读，优先使用已安装的自然声线，否则使用 CPU 版 ZipVoice。实时通话属于实验功能，尚未完成付费服务实机联调。

设计参考了 [DragonBot](https://github.com/Silverdragon003/dragonbot) 的陪伴功能。新增实现独立编写，不含该项目源码或素材。通话接口参考 [OpenAI WebRTC](https://developers.openai.com/api/docs/guides/realtime-webrtc)。

## 自然声线 · v1.3.0

可选安装。默认仍可直接使用原版 ZipVoice。新版提供 GPT-SoVITS V2 和 V2Pro 两套微调声线。V2Pro 会按对话调整语气，并在本机回听合成结果，减少漏读。以普通话为主，中英混读、多音字和长句仍可能读错，也可能有电音。

1. 退出爱莉，准备 NVIDIA 显卡、兼容 CUDA 11.8 的驱动、Python 3.13 x64 和 curl.exe。建议预留至少 10 GB 空间。测试显卡为 RTX 4060 Laptop 8 GB。
2. 在完整安装目录双击「安装自然声线.cmd」。需要联网访问 PyTorch、PyPI、Hugging Face 和 GitHub。程序会下载数 GB 依赖和基础模型，校验模型并测试两种声线。失败后可重试。无需另装旧版 ZipVoice 显卡扩展。
3. 提示 Voice engines are ready 后启动爱莉，开启「专属声线」「显卡加速」「自然声线」「情绪语气」。首次加载可能需要几十秒。关闭「情绪语气」切回 V2，关闭「自然声线」切回 ZipVoice。

完整包内含微调权重与参考特征，更新包沿用 v1.3.0 的模型，无需单独下载 profile13.zip。源码压缩包缺少桌面程序和 VoiceKit，运行请使用上面的 Windows 包。

推理代码节选自 [GPT-SoVITS](https://github.com/RVC-Boss/GPT-SoVITS/tree/6d51ffceafbf240145619af4c92408a6e54b7924)，保留[上游许可](ElysiaVoice/Natural/repo/LICENSE)及文件内声明。为精简推理依赖，t2s_model.py 跳过训练指标，models.py 延迟导入 DiT。安装器使用 [基础模型](https://huggingface.co/lj1995/GPT-SoVITS/tree/8f8857563c040d542de108a2c18b0425abd6c9c5) 和 [sherpa-onnx Paraformer](https://github.com/k2-fsa/sherpa-onnx/releases/tag/asr-models)。仅供个人非商业交流，请遵守各组件和素材的使用条款。

## 新版信箱 · v1.2.0

- 「回忆与偏好」支持编辑长期记忆、搜索最近 12 轮对话、设置措辞和自动记忆。
- 「临时寄信」每封独立发送，不带旧对话或偏好，不写入信箱。服务商仍可能保留请求。
- 「日常」默认在本机摘录普通来信中的经历和计划，最多 80 条。可整理旧信、删除摘记或关闭自动摘记。相关摘记可能随普通来信发送给当前服务。
- 「日常」可设置生日与主动留信，默认 8 至 23 点间收起信箱时每两小时留信，未读时不重复。清空聊天也会清空经历手记。
- 「日常 → 语音通话」接通后使用 Windows 中文语音识别逐句发送文字，点击「打断重听」可中断。需要麦克风、语音包和已配置的对话服务。
- 「日常 → 观影 / 游戏 / 学习」框选后收起信箱即可开始连续看屏。画面将定期发送给所选服务，请避开私人内容，用完点停止。通话和看屏可能消耗额度。

<a id="connect"></a>
## 接入对话服务

- **自定义 API**　在「更多 → 对话服务 → 自定义 API」选择 OpenAI、DeepSeek 或 Ollama。核对地址，填写实际的模型 ID 和密钥，点「测试连接」，成功后点「保存并使用」。测试会发出一句问候，可能计费。
- **GPT · Codex**　原版默认选择 Codex 的 Astra。需在本机安装并登录 Codex 桌面版。如果默认模型不可用，进入「选择模型」选择账户可用的模型，或改用自定义 API。
- **WorkBuddy**　请将 x64 Node.js 安装在标准 Program Files 目录，选择「登录 WorkBuddy」并完成授权。若已进入命令行可输入 /login。此版本随附 WorkBuddy Code 命令行。

| 服务 | 地址 | 模型和密钥 |
| --- | --- | --- |
| OpenAI | https://api.openai.com/v1 | 账户可用的模型 ID 和 OpenAI API Key |
| DeepSeek | https://api.deepseek.com | 账户可用的模型 ID 和 DeepSeek API Key |
| Ollama | http://localhost:11434/v1 | 填入 ollama list 中的完整模型名。本机免密服务可留空密钥 |

其他服务需兼容 Chat Completions。远程地址须使用 HTTPS，先确认域名再填写密钥。图片、视频抽帧和看屏需使用支持视觉输入的模型。各服务分别保存聊天和记忆。

<a id="voice"></a>
## 专属声线

动作原声已放在 **ElysiaVoice\ElysiaBuddy\原声**。动态朗读需要 64 位 Python 3.13，原版会查找以下位置。

~~~text
%LOCALAPPDATA%\Programs\Python\Python313\python.exe
~~~

- **使用 CPU**　在「更多 → 声音」关闭「显卡加速」。主包已经包含 CPU 推理组件、基础模型、微调模型及两套参考录音。右键一条回复可重读。
- **使用显卡**　将两个 ZIP 解压到同一父目录，让同名文件夹合并。确认 ElysiaVoice\VoiceKit\accelerator 与 ElysiaVoice\VoiceKit\lib 并排。原版使用 ONNX Runtime GPU 1.20.1、cuDNN 8 和本机 Python 3.13 下 torch\lib 的 CUDA 11.8 运行库。环境不匹配时请使用 CPU。
- **切换音色**　在「更多 → 声音」切换「专属声线」。打开时使用 elysia.onnx，关闭时使用 decoder.onnx。语音在本机合成。

<a id="privacy"></a>
## 看屏与隐私

「看屏」可框选并预览，寄出后才发送。手动开启「更多 → 主动看屏」或「连续看屏」后，变化的选区画面会自动发给当前对话服务，可能消耗额度。连续模式每约 1 秒在本机取样，每轮最多发送 3 张图。在「看屏设置」调整发送间隔和自动朗读。查看私人内容前请先点「停止」。

原版在 **%LOCALAPPDATA%\ElysiaBuddy** 保存配置、对话和记忆。在已有原版的电脑上启动会沿用当前 Windows 用户的数据。分发包不含个人聊天、账户登录信息或 API 密钥。请勿把自己的数据目录交给他人。

## 源码与许可

在 Windows 上打开仓库根目录，运行下列命令构建启动器和主程序。若要使用完整的运行环境，可先将主包中的 ElysiaVoice 文件夹合并到仓库同名目录，然后在应用退出时构建。

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\开发资料\源码\buildChat.ps1
~~~

[使用说明](使用说明.txt) · [详细说明](ElysiaVoice/ElysiaBuddy/说明.txt) · [源码](开发资料/源码) · [小笺版](https://github.com/Sun-Elysiachlorotica/LetterBuddy)

非官方同人项目。[MIT 许可](LICENSE) 仅适用于本项目自有代码。角色、图片、配音、语音模型和第三方组件的权利归各自权利人，相关许可见 [许可目录](ElysiaVoice/许可) 及随附组件。
