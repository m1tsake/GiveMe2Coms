# GiveMe2Coms

一个给 Windows x64 用的虚拟串口对管理工具。选「新建串口对」，让两个程序各打开一端，就能在同一台电脑上收发串口数据。

[下载 GiveMe2Coms.exe](https://github.com/m1tsake/GiveMe2Coms/releases/latest/download/GiveMe2Coms.exe) · [全部版本与 SHA-256](https://github.com/m1tsake/GiveMe2Coms/releases) · [驱动来源与许可](THIRD_PARTY.md) · [English](#english)

```text
模拟采集板  ⇄  COM3  ⇄  com0com  ⇄  COM4  ⇄  上位机
```

这个工具起初是为了在没有采集板的情况下调试上位机。它给 [com0com](https://com0com.sourceforge.net/) 加了一个中文图形界面，可以创建和删除虚拟串口对、切换波特率模拟、测试双向通信。串口号由 Windows 自动分配，图中的 COM3 和 COM4 只是示例。

## 使用

1. 下载并双击 **GiveMe2Coms.exe**。管理器免安装，使用 Windows 自带的 .NET Framework 4.8 系列。程序本身未签名。
2. 点击「新建串口对」，保留「模拟波特率」，点击「创建」。首次管理需要联网从微软更新目录下载驱动包。核对 Windows 管理员请求后确认。
3. 在两个应用中分别选择一端，按实际协议设置串口参数。开启模拟时按发送端设置的波特率传输，关闭后尽快传输。
4. 要检查连通性，先关闭占用两端的程序，再点「通信测试」。工具按 2,000,000 波特、8N1 依次双向发送各 32 KiB，逐字节核对，结束后释放端口。

「就绪」表示 Windows 枚举到了两个端口。端口仍可能被其他应用占用。外部更改后点「刷新」。改设置、创建或删除前先断开正在使用的虚拟串口。退出程序会保留设备，删除一对端口也会保留驱动。

## 兼容性与排查

- 本机 Windows 11 x64 在安全启动和内存完整性开启时通过了测试。开发版 PortPair 验证了卸载后重装、创建、切换模拟和删除。改名后的 v0.1.0 验证了窗口启动、端口识别和双向测试。未覆盖其他电脑或重启恢复。
- 只管理本工具核对过的 com0com 3.0.0.0 x64 驱动。遇到其他版本时限制设备更改。请勿为了安装而关闭安全功能。
- 如果下载失败，请检查能否访问微软更新目录。升级权限时若切换到另一个用户，缓存可能无法共享。管理操作失败后先刷新，检查设备管理器和 `%windir%\INF\setupapi.dev.log`，避免重复创建。
- 虚拟串口适合测试软件协议，不能验证真实硬件的电气特性和传输稳定性。

## 构建

在 Windows x64 上，进入源码目录，用 PowerShell 运行：

```powershell
.\build.ps1
```

脚本用系统自带的 C# 编译器 csc.exe 编译 WPF 应用，用 System.Drawing 生成图标并嵌入 XAML。输出为 `bin\GiveMe2Coms.exe`。无需 NuGet 或 WDK。

## English

GiveMe2Coms is a small Windows x64 GUI for **com0com**, a virtual null-modem serial port driver. Connect two local applications through paired COM ports without a physical serial cable. The interface is in Simplified Chinese.

Download the unsigned standalone EXE above. Select **新建串口对** (new pair), then **创建** (create). Windows assigns the port numbers. The first management action downloads a pinned driver package from Microsoft Update Catalog and requests elevation. Close other serial applications before using **通信测试** (bidirectional test), **设置** (baud rate emulation), or **删除** (remove pair). See [third-party notes](THIRD_PARTY.md) for dependencies.

## License

Copyright © 2026 m1tsake. GiveMe2Coms is free software under the [GNU GPL](LICENSE), version 2 or, at your option, any later version (**GPL-2.0-or-later**). Distributed without warranty. Third-party components retain their respective licenses.
