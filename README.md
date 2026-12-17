<p align="center"><img src="docs/images/title.png" width="100%" alt="RingLex · 戒语"></p>

<p align="center">
  <a href="https://github.com/Miggua1024/RingLex/releases/tag/v1.1"><img alt="Release 1.1" src="https://img.shields.io/badge/release-1.1-dcb573?style=flat-square&amp;labelColor=232823"></a>
  <a href="https://github.com/Miggua1024/RingLex/actions/workflows/build.yml"><img alt="Windows build" src="https://github.com/Miggua1024/RingLex/actions/workflows/build.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/Miggua1024/RingLex/releases/download/v1.1/RingLex-1.1-win64.zip"><img alt="Windows 11 x64" src="https://img.shields.io/badge/Windows_11-x64-86b8a6?style=flat-square&amp;labelColor=232823"></a>
  <a href="LICENSE"><img alt="Code license MIT" src="https://img.shields.io/badge/license-MIT-dcb573?style=flat-square&amp;labelColor=232823"></a>
</p>

<h3 align="center">戒语　·　给读英文论文与原著的人</h3>
<p align="center">划过一个词，听见它的读音。读完这一页，词卡便收成一枚金戒。</p>

<p align="center">
  <a href="https://github.com/Miggua1024/RingLex/releases/download/v1.1/RingLex-1.1-win64.zip"><b>下载 Windows 便携版 ↓</b></a>　·　
  <a href="docs/使用说明.md">使用手册</a>　·　
  <a href="https://github.com/Miggua1024/RingLex/issues/new/choose">反馈问题</a>　·　
  <a href="README.en.md">English</a>
</p>

<p align="center"><img src="docs/images/home.png" width="48%" alt="幽谷 · 划词与截图翻译">　<img src="docs/images/study.png" width="48%" alt="烛光书房 · 生词本"></p>

<p align="center"><img width="246" src="docs/images/evenstar.svg" alt=""></p>

## 初入幽谷

[下载并解压便携包](https://github.com/Miggua1024/RingLex/releases/download/v1.1/RingLex-1.1-win64.zip)，双击 **RingLex.exe**。首次使用无需注册或填写密钥。请把词库 `words.bin` 留在程序旁边。

| 阅读时 | 快捷键 | 试一试 |
| :--- | :--- | :--- |
| 选中一个词 | <kbd>Alt</kbd> + <kbd>Q</kbd> | 选中 **hypotheses**，查看原形 *hypothesis*，对照英音与美音。 |
| 遇到扫描页 | <kbd>Alt</kbd> + <kbd>W</kbd> | 框住一栏文字，松开鼠标即可识别。按 <kbd>Esc</kbd> 取消。 |
| 整理一段原文 | <kbd>Alt</kbd> + <kbd>E</kbd> | 粘贴 PDF 段落，合并行内断行。按 <kbd>Enter</kbd> 翻译。 |

<img align="right" width="82" src="docs/images/pendant.png" alt="可拖动的悬浮金戒">

也可以按住 <kbd>Alt</kbd> 拖选。遇到想记住的词，按 <kbd>Ctrl</kbd> + <kbd>D</kbd> 收进生词本。点击左下角的小房子或按 <kbd>Alt</kbd> + <kbd>Home</kbd> 返回主页。

点窗口右上角的金戒收起，拖动戒身就能让它停在页边。**戒心可以点穿**，截图时金戒也会自动隐去。

<details>
<summary><b>翻看词卡与魔多暮色</b>　·　点标题栏的远山切换风景</summary>

<p align="center"><img width="48%" src="docs/images/word.png" alt="本地英汉词卡">　<img width="48%" src="docs/images/mordor.png" alt="魔多主题"></p>

词卡获得焦点时，空格重播美音。按 <kbd>Ctrl</kbd> + <kbd>L</kbd> 可重新编辑原文。点主窗的 × 会收进系统托盘。

</details>

## 原文会发往哪里？

> [!IMPORTANT]
> **截图识别在本机完成。** 在线翻译会发送识别出的文字。阅读未公开的论文前，请在齿轮菜单选择「仅离线词典」。

- **本地查词**　优先匹配随附的英汉词库。离线模式下可用系统语音和已有录音，不请求网络服务。
- **免密钥翻译**　默认先用 MyMemory，失败后将原文发往 Google 网页翻译。可单独关闭回退。
- **单词发音**　开启联网发音后，程序将单词发往有道并在本机缓存录音。

<details>
<summary><b>自选翻译源与 API 设置</b>　·　小牛、百度、DeepL、Azure、Google Cloud、OpenAI 兼容接口</summary>

<p align="center"><img width="48%" src="docs/images/preferences.png" alt="默认翻译设置">　<img width="48%" src="docs/images/niutrans.png" alt="小牛翻译设置"></p>

从设置顶部选择来源，按提示填写自己的凭据。密钥、生词本、外观和用量使用当前 Windows 账户加密保存在 `%LOCALAPPDATA%\RingLex`，录音单独缓存。各服务的额度、代理与离线限制见[使用手册](docs/使用说明.md)。

</details>

## 从源码构建

Windows 11 x64 · C# · WinForms · .NET Framework 4.8 · Windows OCR

```powershell
git clone https://github.com/Miggua1024/RingLex.git
cd RingLex
.\package.ps1
```

在 `dist` 中取得便携包与 SHA-256 校验文件。构建用系统编译器，无需下载 NuGet 包。只想启动开发版，可运行 `.\src\build.ps1`，再打开 `.\src\RingLex.exe`。

[构建与测试](src/BuildNotes.md)　·　[参与开发](CONTRIBUTING.md)　·　[更新记录](CHANGELOG.md)　·　[校验下载](https://github.com/Miggua1024/RingLex/releases/tag/v1.1)

<p align="center"><img width="246" src="docs/images/evenstar.svg" alt=""></p>

<p align="center">
  <b>RingLex · 戒语 1.1</b><br>
  <sub>代码采用 <a href="LICENSE">MIT</a> 许可　✦　词典源自 <a href="src/Dictionary-License.txt">ECDICT</a>　✦　<a href="NOTICE.md">美术与署名</a></sub>
</p>
