# 戒语 / RingLex 1.1

悬浮魔戒采用 UpdateLayeredWindow，静置时没有动画定时器。--ring 参数可直接进入悬浮模式。LiveTest 检查戒心点穿、移位、记忆、收放与截图取消。程序使用 PerMonitorV2 物理坐标。标题以外的主要文字采用无衬线字体。小字号标签用三倍采样绘制。所有按钮先重绘整个底面，再叠加状态与文字，避免透明控件残影。

另有显式前台测试开关 -LiveTest -ForegroundTest，会在自己的样例窗口上尝试取得焦点（仅在鼠标静止并且测试窗口位于目标点上时点击），然后用系统输入事件测试 Alt+W。测试时请暂停其他桌面操作。

Windows 11 x64 · .NET Framework 4.8 · C# 5 · WinForms / Win32

Review 使用隔离的测试目录和仅在 REVIEW 编译时存在的模拟网络响应，覆盖 MyMemory 回退、小牛翻译双向 JSON 协议及失败处理。小牛成功响应未使用付费账户验证。原文与结果框保留原生选区与输入法，按可见行数绘制金色滑块。

## 编译

在解压后的源码目录中运行 PowerShell 脚本 `./build.ps1`，使用系统 64 位 .NET Framework 编译器和系统 WinMetadata，无 NuGet、浏览器或后台服务。生成的 RingLex.exe 和 words.bin 放在一起即可运行。分发请在仓库根目录通过 ./package.ps1 打包，完整附上许可和使用说明。普通启动显示输入窗口，传入 --tray 可仅启动托盘。编译前退出当前目录运行的程序，避免文件占用。

## 可选测试

- `./build.ps1 -SelectionTest` 在隔离的 RichTextBox 窗口上回放鼠标钩子事件，模拟按键与前台窗口状态，使用 Windows UI 自动化读取样例。覆盖首次划词、延迟选区、连续选择、焦点变化、密码框保护和返回主页。不会注入系统输入事件。

- `./build.ps1 -LiveTest -DefaultKeys` 真实双屏取图测试。运行前退出其他戒语实例。临时样例窗口会在每个显示器显示英语单词和短句。测试程序仅在自己的样例窗口处于前台时注入按键，前台不可用时改为分发热键消息，并在日志标注。每轮均用窗口消息模拟拖选，截图不保存，只保存样例词卡。测试版限制翻译请求为指定测试句子。去掉 -DefaultKeys 可用 Alt+F7、Alt+F8 和 Alt+F9 测试。
- Review 的重绘测试会从不同底色开始，反复模拟鼠标移入和移出，逐像素核查按钮的最终状态。运行 `./Review.exe --hd` 可输出双倍缩放的预览图。

- `./build.ps1 -Check` 构建单独的 Review.exe，渲染界面图片、验证音频解码、加密存储、用量限制、分词、模拟截图和 OCR。会临时注册三组快捷键并测试 Alt 拖选钩子的注册，向 MyMemory、有道发出固定测试内容。使用系统临时目录下单独的 RingTest-* 子目录，不读取用户档案。
- `./build.ps1 -TrayTest` 运行短时托盘测试，先退出已有的戒语实例。测试发布配置相同的源码并用模拟消息唤起输入窗口。十秒样本会受桌面活动和系统调度影响。
- 辅助测试源码 nettest.cs、nettest_local.cs、nettest_select.cs 和 dictcheck.cs 不属于应用主编译单元。其中 nettest_local.cs 在本机回环地址模拟兼容 API，独立使用时与 Providers.cs 和包含测试 Config 的 nettest.cs 一并编译，指定入口 Ring.LocalTests。nettest_select.cs 与 Selection.cs 一并编译并引用 UIAutomationClient、UIAutomationTypes 和 WindowsBase。

## 重建可选资源

- RingLex 题字来自 Windows Gabriola 的第七组花体变体。系统编译器单独编译 Lettering.cs，引用 System.Xaml.dll、WPF 目录的 WindowsBase.dll、PresentationCore.dll 和 PresentationFramework.dll。运行 Lettering.exe 后生成的 letter-7-0.png 用于编译，主程序不在运行时排版花体字。

- 横幅和图标使用内置图像生成工具制作。原稿为四份 *-original.png，提示词见 Art-direction.md 和 Art-scenes.md。用系统 csc.exe 单独编译 Assets.cs，运行 Assets.exe 可重建三幅 JPEG、signet-256.png 与 signet.ico。
- words.bin 已包含。若需更新，请使用 [ECDICT](https://github.com/skywind3000/ECDICT) 的完整 ecdict.csv，先阅读 Dictionary-License.txt。以 /codepage:65001 /optimize+ 单独编译 dictbuild.cs，然后运行 `dictbuild.exe ecdict.csv words.bin`。较新版本的原始词库可能产生不同的条目和文件尺寸。
- 源程序中不含私人 API 密钥。若改动提供方，请继续保持密钥按来源隔离、自定义端点限制、取消处理和离线模式。
