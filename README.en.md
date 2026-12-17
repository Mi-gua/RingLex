<p align="center"><img src="docs/images/title.png" width="100%" alt="RingLex · 戒语"></p>

<p align="center">
  <a href="https://github.com/Miggua1024/RingLex/releases/tag/v1.1"><img alt="Release 1.1" src="https://img.shields.io/badge/release-1.1-dcb573?style=flat-square&amp;labelColor=232823"></a>
  <a href="https://github.com/Miggua1024/RingLex/actions/workflows/build.yml"><img alt="Windows build" src="https://github.com/Miggua1024/RingLex/actions/workflows/build.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/Miggua1024/RingLex/releases/download/v1.1/RingLex-1.1-win64.zip"><img alt="Windows 11 x64" src="https://img.shields.io/badge/Windows_11-x64-86b8a6?style=flat-square&amp;labelColor=232823"></a>
  <a href="LICENSE"><img alt="Code license MIT" src="https://img.shields.io/badge/license-MIT-dcb573?style=flat-square&amp;labelColor=232823"></a>
</p>

<h3 align="center">A pocket English–Chinese dictionary for Windows</h3>
<p align="center">Look up a word, listen to it and return to the page. The window folds into a small gold ring.</p>
<p align="center"><a href="https://github.com/Miggua1024/RingLex/releases/download/v1.1/RingLex-1.1-win64.zip"><b>Download for Windows x64 ↓</b></a>　·　<a href="README.md">简体中文</a>　·　<a href="https://github.com/Miggua1024/RingLex/issues">Issues</a></p>

<p align="center"><img src="docs/images/home.png" width="48%" alt="幽谷 · 划词与截图翻译">　<img src="docs/images/study.png" width="48%" alt="烛光书房 · 生词本"></p>

## Start reading

Extract the entire [portable ZIP](https://github.com/Miggua1024/RingLex/releases/download/v1.1/RingLex-1.1-win64.zip) and launch **RingLex.exe**. Keep **words.bin** beside it. The interface is in Simplified Chinese. No key is needed for the default service.

| Shortcut | Action |
| --- | --- |
| Alt + Q | Look up selected text. Try *hypotheses* to see the base form and hear its pronunciation. |
| Alt + W | Draw a rectangle to read text with Windows OCR. Press Esc to cancel. |
| Alt + E | Type or paste a paragraph. Press Enter to translate. |
| Ctrl + D | Save a word or sentence to your local notebook. |
| Ctrl + L | Edit the original text after OCR. |
| Alt + Home | Clear the current query and return home. |

Drag the floating ring by its rim. The center lets clicks reach the page underneath. The ring disappears during capture.

## Privacy

Windows OCR processes the image locally. Online translation sends text to the selected provider. The default is MyMemory with optional Google fallback. Online pronunciation sends the headword to Youdao. Choose **仅离线词典** in settings to disable network requests and use only the local dictionary, cached audio and installed voices.

## Build

Run `.\package.ps1` in PowerShell on Windows 11 x64 with .NET Framework 4.8. The portable ZIP and its SHA-256 file appear in `dist`.

[MIT code license](LICENSE) · [Dictionary credits](src/Dictionary-License.txt) · [Artwork and notices](NOTICE.md)

