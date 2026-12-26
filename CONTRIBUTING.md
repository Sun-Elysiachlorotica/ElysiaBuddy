# 参与 ElysiaBuddy

请在 Windows x64 下运行 <code>.\build.ps1 -Test</code>。修改界面时再运行 <code>.\build.ps1 -Preview</code>，检查默认缩放和高 DPI 下的布局。提交前确认没有带入本地数据、密钥、私人截图、录音或未经授权的素材。

## 代码入口

- <code>Live.cs</code>、<code>Mascot.cs</code> 和 <code>EdgeDock.cs</code> 处理桌宠动作、形象与贴边。
- <code>LetterMenu.cs</code>、<code>LetterMenu.xaml</code> 和 <code>Hints.cs</code> 定义菜单和悬停帮助。添加菜单操作时也要提供说明。
- <code>ApiWindow.cs</code> 实现连接设置。<code>CompatibleApi.cs</code> 管理地址验证、加密存储、请求和响应。<code>GptClient.cs</code> 分发聊天和看屏请求，<code>WorkBuddy.cs</code> 管理服务切换和腾讯命令行。
- <code>Watch.cs</code> 负责会话生命周期。<code>WatchTrail.cs</code> 保存短时观察，<code>WatchFrame.cs</code> 负责采样、遮挡及过滤。

## 提交改动

1. 从 main 建分支，每个 PR 聚焦一个问题，说明用户可见行为和验证方法。
2. 网络适配改动请在 [tests/Checks.cs](tests/Checks.cs) 增加回环测试。不得要求 CI 提供真实密钥或上传桌面。
3. 更改看屏逻辑时，请验证默认关闭、取消选区、停止后丢弃旧请求，以及服务切换后不沿用前一服务的上下文。
4. 反馈问题时请提供 Windows 版本、程序版本、操作步骤和脱敏后的错误信息。不要附上配置目录、密钥、Authorization 头或真实聊天记录。

如需在自己的分支仓库启用 GitHub Actions，可将 [Windows 构建模板](docs/windows.yml) 复制到 <code>.github/workflows/windows.yml</code>，提交后即可在 Actions 页查看测试结果。
