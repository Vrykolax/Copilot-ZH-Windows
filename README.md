# GitHub Copilot 中文助手 · Windows

给 Windows 版 GitHub Copilot 桌面客户端加一层简体中文标签。用本机词典翻译导航、设置、仓库菜单和部分动态提示，鼠标点击仍由原应用接收。非官方工具，与 GitHub 无隶属关系。

**[下载 Windows 2.0 中文助手（含源代码）](https://github.com/Vrykolax/Copilot-ZH-Windows/raw/refs/heads/main/downloads/CopilotZH-Windows-2.0.zip)**

安装包 SHA-256 为 `8ac57b0ad3d4668b412bef2ea69f49cfb962a00873b865cf4d9d0ee7724d3ad4`。

## 如何使用

1. 将发布包解压到一个普通文件夹。如果旧版正在运行，先右键任务栏托盘的绿色「中」，选择「退出中文助手」。
2. 打开 GitHub Copilot，再双击 `CopilotZH.exe`。启动提示会自行关闭，主程序留在系统托盘中。
3. 看左侧菜单。如果显示「新建」「合并请求」「问题与任务」，中文助手已经生效。

双击托盘中的「中」可暂停或恢复。右键可以切换深浅配色或退出。助手不设置开机启动，重启电脑后需要重新打开。退出后可删除解压目录。

## 2.0 的改动

- 使用普通窗口层级跟随 Copilot。切到其他应用时，仍可在露出的 Copilot 窗口区域看到中文。窗口最小化后隐藏译文。
- 窗口位置变化时移动已有译文。仅在标签或布局改变时重新绘制，短暂的读取失败会保留上一帧，超时后隐藏。
- 合并去重后包含 2,467 条固定译文。支持部分动态文案，例如文件数、筛选条件、相对时间、进度及基础分支。未匹配的内容保留原文。
- 空白输入框只在能判断为空时显示提示。修正工具栏中部分快捷键标签挤占仓库名称的问题。

## 使用范围与限制

面向 Windows 10/11 x64、.NET Framework 4.8 和默认位置安装的 GitHub Copilot 桌面客户端。开发时使用的客户端版本为 1.1.31。目标路径为 `%LOCALAPPDATA%\Programs\GitHub Copilot\github.exe`。GitHub Desktop、网页、编辑器扩展、其他安装路径和其他操作系统不在适配范围内。

这是本机显示辅助工具。滚动、快速切页或改变缩放比例时可能短暂错位。部分动态提示、插件说明、嵌套菜单或应用更新后的文案可能保留英文。与固定文案相同的内容也可能被误匹配。授权、付款、合并或删除前请先暂停，核对原文。

程序通过 Windows UI Automation 读取目标窗口的控件名称和位置。对匹配的非密码编辑框，仅判断有无输入。程序没有翻译服务器，不记录输入内容，不修改客户端安装文件，不操作代码仓库。二进制文件未做商业签名。

## 从源码构建

在有 .NET Framework 4.8 的 Windows x64 上打开项目目录，运行 `build.cmd`。构建脚本使用本机 C# 编译器，先运行 25 项词典与规则测试，全部通过后生成 `bin\CopilotZH.exe`。无需下载 NuGet 包。

| 文件 | 用途 |
| --- | --- |
| `Helper.cs` | 窗口跟随、控件定位、绘制和托盘菜单 |
| `Translator.cs` | 词典加载、空白符处理和动态文案匹配 |
| `labels.txt` | 本项目的优先译文，每行采用英文原文、竖线和中文译文 |
| `community.txt` | 从社区项目整理的基础词典 |
| `Tests.cs` | 正常文案、动态参数与不应翻译的内容测试 |

补充译文时请优先修改 `labels.txt`，重新构建后生效。报告漏译可以给出客户端版本、所在页面和英文短句，请先移除账号、路径、私有代码及其他个人信息。

## 授权与致谢

本项目采用 [MIT 许可证](LICENSE)。社区词典来自 [zhao818/copilot-desktop-zh](https://github.com/zhao818/copilot-desktop-zh) 和 [chengran123456/GitHub-ZH-CN-Patch](https://github.com/chengran123456/GitHub-ZH-CN-Patch)。来源版本、修改说明及许可全文见 [第三方许可](THIRD_PARTY_NOTICES.md)。
