> **本项目是 [minysito/StadiaLink](https://github.com/minysito/StadiaLink) 的二次开发（fork）。**
> 在原作者 WPF 配置工具的基础上重构了界面（Material Design 3），增加了回报率诊断、固件安装器与摇杆死区方案，并以 GPL-3.0 继续分发。
> 原作者版权声明保留；详细归属见 [UPSTREAM-README.md](UPSTREAM-README.md)。

<div align="center">
  <img src="app/assets/readme-logo-toolbox.svg" width="112" height="112" alt="StadiaToolBox logo">
  <h1>StadiaToolBox</h1>
  <p><strong>你的 Stadia，你的方式。</strong></p>
  <p>Windows 11 x64 · Stadia 手柄配置工具 · 版本 1.0.2</p>
  <p><a href="https://github.com/minysito/StadiaLink/releases/latest"><strong>⬇ 下载</strong></a> · <a href="https://github.com/minysito/StadiaLink/issues">反馈问题</a> · <a href="LICENSE">GPL-3.0</a></p>
  <p>🪟 Windows 11 x64 &nbsp; · &nbsp; 🎮 XInput &nbsp; · &nbsp; 🔗 USB + 蓝牙</p>
  <p><a href="README.md"><img src="app/assets/flag-es.svg" width="24" height="16" alt="ES"> Español</a> &nbsp; | &nbsp; <a href="README.en.md"><img src="app/assets/flag-en.svg" width="24" height="16" alt="EN"> English</a> &nbsp; | &nbsp; <a href="README.fr.md"><img src="app/assets/flag-fr.svg" width="24" height="16" alt="FR"> Français</a> &nbsp; | &nbsp; <a href="README.de.md"><img src="app/assets/flag-de.svg" width="24" height="16" alt="DE"> Deutsch</a> &nbsp; | &nbsp; <strong><img src="app/assets/flag-zh.svg" width="24" height="16" alt="ZH"> 中文</strong></p>
</div>

---

## 🎮 功能

- USB 和蓝牙连接，输出兼容 XInput。
- 按键映射、快捷键和按键通话（Push to talk）。
- 摇杆灵敏度、死区和扳机调节。
- 分马达振动测试，支持连续测试和手动停止。
- 配置文件可导入导出。
- 手柄蓝牙固件一键刷写。
- 电量显示、通知、托盘图标和开机自启。
- 支持西班牙语、英语、法语、德语和简体中文。

## 🚀 安装

从 [Releases](https://github.com/minysito/StadiaLink/releases/latest) 下载 `StadiaToolBox.Setup.exe`，运行并批准管理员权限以安装驱动。通过 USB 连接手柄，或在 Windows 蓝牙设置中配对并开机。StadiaToolBox 会自动检测可用的手柄。

蓝牙功能需要手柄刷入蓝牙固件；StadiaToolBox 可以在 **设置 → 蓝牙固件** 中按官方方法自动刷写。安装包自带全部组件和对应源码，可离线安装。程序基于 .NET Framework 4.8 和 Windows 自带组件，不需要第三方手柄模拟器或额外运行时。

校验下载文件的哈希值（与同一版本的 `SHA256SUMS.txt` 对比）：

```powershell
Get-FileHash .\StadiaToolBox.Setup.exe -Algorithm SHA256
```

## 🛠 从零编译

### 环境要求

- Windows 11 x64 及系统自带的 Windows PowerShell 5.1。
- [Git for Windows](https://git-scm.com/downloads/win)，或从 GitHub 下载源码 ZIP。
- [Visual Studio 2022 或 Build Tools 2022](https://visualstudio.microsoft.com/downloads/)，勾选 **使用 C++ 的桌面开发**、MSVC x64 和 Windows SDK **10.0.26100.0**。
- .NET Framework **4.8**。脚本使用 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` 和 Windows 自带的 WPF 库，不需要 Node.js 或 `dotnet build`。
- 首次编译驱动需要联网。脚本会从 NuGet 下载 `Microsoft.Windows.WDK.x64` **10.0.26100.6584**，使用 UMDF **2.31**，并把 WDK 缓存在 `.build/driver/.wdk`。

在一个工作目录中打开 Windows PowerShell。编译不需要管理员权限，安装驱动才需要。

```powershell
git clone https://github.com/4c304af/StadiaToolBox.git
cd StadiaToolBox

# 如果脚本被阻止，仅对当前会话生效。
Set-ExecutionPolicy -Scope Process -ExecutionPolicy RemoteSigned

# 驱动、应用程序、原生库和安装包。
.\app\package.ps1 -Driver

# 输入翻译和应用程序模型测试。
.\tests\run.ps1
```

安装包生成在 `release/` 中，对应源码以 `Source.zip` 形式内置于安装包。`.build/` 仅包含编译临时文件。

如果使用 GitHub 的 ZIP，请解压后在包含 `app`、`driver` 和 `tests` 的目录中打开 PowerShell。若 Windows 标记脚本来自网络，请先检查脚本再解除阻止。示例中的策略不会修改系统的永久执行策略。

| 路径 | 产物 |
| --- | --- |
| `release/StadiaToolBox.exe` | x64 WPF 应用程序。 |
| `release/StadiaToolBox.exe.config` | .NET Framework 配置。 |
| `release/StadiaDevice.dll` | 原生电量读取库。 |
| `release/StadiaToolBox.Setup.exe` | 内置组件和源码的安装包。 |
| `release/StadiaToolBox.Setup.exe.config` | 安装程序配置。 |
| `release/SHA256.txt` | 本地生成的安装包哈希。 |
| `driver/out/pkg/` | 编译好的 UMDF 驱动包。 |
| `.build/` | 依赖、中间文件和测试结果。 |

运行 `release/StadiaToolBox.Setup.exe` 即可安装你自己的编译版本。只打开应用程序不会安装驱动。

分步编译：

```powershell
.\driver\build.ps1       # 仅驱动。
.\app\build.ps1          # 应用程序和原生库。
.\app\package.ps1        # 已有驱动时打包安装程序。
.\tests\run.ps1          # 需要先编译好应用程序。
```

缺少 MSVC 时请检查 Visual Studio 的 C++ 工作负载；缺少头文件或库时请安装指定版本的 SDK；WDK 下载失败时请检查 NuGet 网络访问。驱动会内嵌每次编译的日期和版本，不同编译的二进制不一定完全一致。

## ⚙️ 使用

拖动振动滑块时即时应用并保存。按键、语言等配置文件改动需要点击 **保存并应用**。切换标签会丢弃未保存的配置改动。开机自启勾选后立即保存。连续振动可通过 **停止** 按钮、切换标签或退出程序来停止。

Windows 快捷键需要程序保持运行（包括最小化到托盘）。请在游戏或语音软件中设置相同的按键或组合键作为按键通话。开机自启会在启用它的用户登录时把 StadiaToolBox 打开到托盘。

配置文件保存在 `%LOCALAPPDATA%\StadiaStudio\profiles.json`，程序安装在 `%LOCALAPPDATA%\Programs\StadiaStudio`。这些内部名称为兼容旧版本而保留。

## 📡 蓝牙固件

StadiaToolBox 可以在 **设置 → 蓝牙固件** 中安装官方蓝牙固件。流程完全按照手柄公开的刷写方法进行，只写入 Google 官方镜像。

1. 拔下手柄，按住 **菜单键（⋯）** 的同时插入 USB。状态灯必须保持熄灭；如果亮起，请拔下重试。
2. 同时按下 **菜单键 + 助手键 + A + Y** 进入刷写模式。手柄不会有任何可见反应。
3. 点击 **开始刷写**，等待显示 **刷写完成**，期间不要断开手柄。

首次运行会从官方固件的公共镜像下载文件，写入前校验 SHA-256；文件缓存在 `%LOCALAPPDATA%\StadiaStudio\firmware`。也可以用 **选择本地固件文件…** 选择本地 `.bin` 文件。序列号为 91-94 的手柄不支持此更新，应用会拒绝刷写。写入过程中切勿断开手柄。

刷写完成后重新配对：按住 **Y + Stadia** 键 2 秒（橙色灯），然后在 Windows 蓝牙设置中添加手柄。

## 🔋 电量：检测与启用

无需激活固件功能，也不需要额外工具。检测到手柄后，应用通过 `StadiaDevice.dll` 在后台每 **30 秒** 读取一次电量百分比，并显示在界面和托盘图标上。

- **蓝牙：** Windows 需要枚举已配对手柄的 BLE Battery Service（`0x180F`）。库在同一设备上查找 Battery Level（`0x2A19`）并强制从手柄读取，校验 0 到 100 的单字节响应。不会写入电池服务，也不修改 HID 服务。
- **USB：** 查找 Stadia 的 WinUSB 接口 `VID_18D1 / PID_9400 / MI_00`，用控制请求 `0x83` 请求数据、`0x84` 读取响应，校验格式和百分比。不写入固件。
- **充电：** 检测到 USB 时显示 **正在充电**，若读到 100 % 则显示 **充电完成**。这是基于连接状态的推断，不测量电流，也不确认电池实际是否在充电。
- **通知：** 启用通知后，会提示连接、断开、电量低于 **15 %** 和达到 **100 %**。满电通知需要有效读数。

如果显示 **电量：不可用**，表示读取失败，程序不会编造百分比。蓝牙下可关闭再打开手柄等待下一次读数；若仍不行，请检查配对，删除并重新配对可以让 Windows 重新枚举服务。USB 下请检查数据连接和 WinUSB 接口是否可用。按键正常不代表 Windows 暴露了电量接口。

## 💬 问题、贡献与卸载

提交 [issue](https://github.com/minysito/StadiaLink/issues) 时请附上 Windows 版本、应用版本、USB 或蓝牙连接方式和复现步骤。安装日志位于 `%LOCALAPPDATA%\StadiaStudio\logs\driver-install.log`，分享前请删除个人信息。

欢迎提交 pull request。请写明验证步骤；修改配置或输入翻译时请运行 `tests/run.ps1`。不要上传下载的依赖、生成的二进制、个人配置文件或固件研究材料。

从 Windows **已安装的应用** 卸载 StadiaToolBox。若只想从编译目录移除驱动：

```powershell
.\driver\install.ps1 -Uninstall
```

该命令需要管理员权限，会删除此驱动的包并把手柄恢复为 Windows 自带的 HID 驱动，可能需要重新插拔。

## 🤝 兼容性、致谢与许可

蓝牙振动使用 Windows 私有接口，在 Windows 11 build 26200 上验证；系统更新可能改变这些接口。

GPL-3.0。驱动基于 [aisk/WinStadia](https://github.com/aisk/WinStadia)。详见 [LICENSE](LICENSE) 和 [UPSTREAM-README.md](UPSTREAM-README.md)。本项目与 Google、Microsoft 无关。

**内含第三方代码：[aisk/WinStadia](https://github.com/aisk/WinStadia)。** 它是本仓库原生驱动的基础，并包含 StadiaToolBox 的修改。集成内容包括 `driver/` 下的 UMDF 结构、Stadia 到 XInput 的输入翻译和 USB/蓝牙传输，以及派生的脚本和 INF。

原仓库完整地址：**https://github.com/aisk/WinStadia**。

上游参考：[commit e9e84a0a24c3cc13bf7cc7ac2b8baa2b653ce80a](https://github.com/aisk/WinStadia/commit/e9e84a0a24c3cc13bf7cc7ac2b8baa2b653ce80a)。保留原有版权声明。StadiaToolBox 及其修改以 GPL-3.0 发布。

固件刷写流程参考 [GaryOderNichts/StadiaController](https://github.com/GaryOderNichts/StadiaController)（MIT）以及保存在 [ChristopherKlay/stadiacontroller](https://github.com/ChristopherKlay/stadiacontroller) 中的 Google 官方更新工具二进制文件。刷写固件存在风险，请自行核实来源并谨慎使用。

## ✨ 使用 ChatGPT / Codex 开发

本项目由 **ChatGPT / Codex** 协助管理和开发，采用 **vibe coding** 方式：负责人定义功能并审查结果，Codex 负责实现、调研、文档和验证。真机测试和改动审查是工作的一部分。此协助不代表 OpenAI、Google 或 Microsoft 的认证或背书。

拖动振动滑块时即时应用并保存。测试使用与游戏相同的增益。应用启动时及每六小时检查一次新版本，下载需在设置中手动进行。`StadiaToolBox.Setup.exe` 包含应用和驱动；`StadiaToolBox.Update.exe` 只更新应用，保留配置文件并检查已装驱动是否兼容，不兼容时需使用完整安装包。
