# StadiaToolBox

Stadia 手柄的 Windows 配置与固件工具箱（Windows 10/11 x64）。

<p align="center">
  <img src="app/assets/readme-logo-toolbox.svg" width="112" height="112" alt="StadiaToolBox">
</p>

## 功能

- **手柄配置** — 死区、响应曲线、灵敏度、震动增益、按键映射、语音快捷键
- **诊断页** — HID 回报率直读（RateProbe），验证 1000 Hz 固件
- **固件安装器** — SDP + flashloader 流程，支持任意合法 `.bin`
- **摇杆死区方案** — A 模式（径向死区 + 拉伸补偿），消除中心跳变
- **中文界面** — 5 语言：简体中文 / English / Français / Deutsch / Español
- **托盘支持** — 电量显示、可选的最小化到托盘
- **鸣谢页** — 列出全部参考的开源项目

## 下载

[Releases](https://github.com/4c304af/StadiaToolBox/releases/latest) 提供两个版本：

| 文件 | 说明 |
|---|---|
| `StadiaToolBox-portable-*.zip` | **免安装版** — 解压即用，驱动需手动安装 |
| `StadiaToolBox.Setup.exe` | **安装版** — 自动安装驱动与快捷方式 |

## 快速开始

1. 下载并解压/安装
2. **首次使用需安装 WinStadia 驱动**
   - 安装版：自动完成
   - Portable：右键 `driver\install.ps1` → 使用 PowerShell 运行（管理员）
3. 连接 Stadia 手柄（USB 或蓝牙）
4. 启动 `StadiaToolBox.exe`

## 固件

`firmware/` 目录提供：

| 文件 | 说明 |
|---|---|
| `bruce_pvt_a-r15_stadia.bin` | **推荐** — 径向死区 + 拉伸，跳变消除 |
| `bruce_pvt_a-r5_stadia.bin` | 小死区（3.9%） |
| `bruce_pvt_none_stadia.bin` | 原样透传（无死区） |
| `firmware/patches/*.fwpatch` | 差分补丁（~3 KB，需自备原厂固件） |

**刷写前提**：设备须已烧写 `FIELD_RETURN` eFuse（HAB 解锁），刷写入 Application A（`0x60040000`）。固件分发声明见 [NOTICE-FIRMWARE.md](NOTICE-FIRMWARE.md)。

**回报率档位**：250 / 500 / 1000 Hz，热键 `Stadia + 方向上/下` 切换。

## 构建

要求：Windows x64、.NET Framework 4.8（`csc.exe`）、WDK（构建驱动时）。

```powershell
cd app
.\package.ps1           # 应用 + 安装器 + 更新器
.\package.ps1 -Driver   # 同时构建驱动
```

测试：

```powershell
cd tests
.\run.ps1
```

## 许可

**GPL-3.0** — 完整文本见 [LICENSE](LICENSE)。

驱动与界面部分的版权归属、派生关系与第三方声明见 [UPSTREAM-README.md](UPSTREAM-README.md)。

## 鸣谢

应用内「鸣谢」页列出全部参考的开源项目。

本项目为社区非官方工具，与 Google 无关。

## 声明

本项目是 **minysito/StadiaLink** 的二次开发（fork）：在其 WPF 配置工具基础上重构了界面（Material Design 3），增加了回报率诊断、固件安装器与摇杆死区方案，并以 GPL-3.0 继续分发。原作者版权声明保留，完整归属见 [UPSTREAM-README.md](UPSTREAM-README.md)。