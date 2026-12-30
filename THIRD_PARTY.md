# 第三方组件与工具 / Third-party notes

## com0com 3.0.0.0 x64

感谢 Vyacheslav Frolov 和 com0com 项目。GiveMe2Coms 是独立开发的管理界面，与微软、原作者和签名厂商没有隶属关系。

- [Null-modem emulator / com0com](https://com0com.sourceforge.net/) · Copyright © 2004–2012 Vyacheslav Frolov · GPL-2.0-or-later，见 [GPL v2](LICENSE) 和原始文件头。
- [原始发布目录](https://sourceforge.net/projects/com0com/files/com0com/3.0.0.0/) · [对应版本源码 com0com-3.0.0.0.zip](https://sourceforge.net/projects/com0com/files/com0com/3.0.0.0/com0com-3.0.0.0.zip/download) · [Microsoft Update Catalog](https://www.catalog.update.microsoft.com/Search.aspx?q=com0com) · [AMD64 总线条目](https://www.catalog.update.microsoft.com/ScopedViewInline.aspx?updateid=8b7ac115-c76c-40be-8e5b-126f2a24c282)。
- 驱动 com0com.sys 建立虚拟串口。管理器通过 LoadLibraryEx 和 GetProcAddress 动态调用 setup.dll 的 MainA 入口，使用 Windows PnPUtil 暂存标准端口 INF。未修改这两个二进制文件。
- [微软托管的 CAB](https://catalog.s.download.windowsupdate.com/d/msdownload/update/driver/drvs/2017/03/3a6be190-78d5-4d50-8a7d-b957789491d3_1e751599f18446e50375e85c981a9cb7215ba282.cab) 在用户电脑上下载，SHA-256 固定为 `C14225D86E4AD4A8414F7FB44F0014D7A8A1FD1993EC76CF79E5B2E7FE47DB51`。为兼容早期开发版，缓存位于 `%LOCALAPPDATA%\PortPair\driver.cab`。包内另有 NLudp，工具不安装该驱动。
- DLL 和 SYS 的内嵌签名来自 FuJian Newland Auto-ID Tech Co.,Ltd.，相关 CAT 由 Microsoft Windows Hardware Compatibility Publisher 签名。核对样本时，排除 PE 校验和、证书表位置与长度及证书内容后，两份文件分别与 SourceForge 2012 年原版及 2017 年签名版 x64 对应文件一致。INF 有差异，未从历史源码复现构建。

## 系统组件及开发工具

- Windows PowerShell、.NET Framework、WPF、System.Drawing、C# 编译器 csc.exe、System.IO.Ports.SerialPort。
- Windows expand.exe 解包，PnPUtil.exe 暂存驱动。设备变更需要 UAC 提权。
- 开发核对用到 7-Zip、Python 和 LLVM llvm-objdump，运行程序无需安装这些工具。

The repository and release assets do not bundle third-party drivers, DLLs or tools. The app fetches the original CAB from Microsoft, verifies its SHA-256 and calls com0com's setup.dll at runtime. The upstream source and download links are above. Third-party software remains subject to its own terms.
