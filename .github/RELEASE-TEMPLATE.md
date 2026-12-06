# Release 描述模板

> 复制以下内容到 GitHub Release 描述中，按需替换 `{{版本}}`、`{{日期}}` 等占位符。

---

# StadiaToolBox {{版本}}

{{日期}} · Stadia 手柄配置与固件工具箱

## ⚠️ 固件分发声明

本 Release 中的固件镜像（`*.bin`）基于 **Google 官方 Stadia 固件**修改，
**固件主体版权归 Google LLC 所有**；补丁代码以 MIT 许可发布。
**仅限个人研究与非商业使用**，不得商业分发、再许可或声称所有权。

完整声明见仓库根 [NOTICE-FIRMWARE.md](https://github.com/4c304af/StadiaToolBox/blob/master/NOTICE-FIRMWARE.md)。

## 📦 固件变体

| 变体 | 文件 | SHA-256 | 说明 |
|---|---|---|---|
| **A-r15（推荐）** | `bruce_pvt_a-r15_stadia.bin` | `4cc7010c…` | 径向死区 + 拉伸补偿，跳变消除 |
| A-r5 | `bruce_pvt_a-r5_stadia.bin` | `1df27c0e…` | 小死区（3.9%），跳变部分保留 |
| none | `bruce_pvt_none_stadia.bin` | `4ad83136…` | 摇杆原样透传 |

### 小型补丁（推荐分发方式）

不下载完整固件时，可用差分补丁（约 3 KB，需自备原厂固件）：

```bash
python tools/fwpatch.py apply bruce_pvt_a_prod_signed.bin firmware/patches/bruce_pvt_a-r15_stadia.fwpatch out.bin
python tools/fwpatch.py verify out.bin 4cc7010cb42c47c1ff4502fe57fabd7756ea74b79aac8cc0bc78a99c1559ab95
```

## 💾 刷写前提

1. 手柄必须**已烧写 `FIELD_RETURN` eFuse**（HAB 解锁）
2. 刷写写入 Application A（`0x60040000`），原厂固件可回滚
3. 刷写期间不要断电

## 🛠️ 安装

1. 下载 `StadiaToolBox.Setup.exe`
2. 运行安装（驱动安装需要管理员权限）
3. 启动 StadiaToolBox

## 📝 变更

- TODO

## 🔧 环境

- Windows 10/11 x64
- .NET Framework 4.8
- WinUSB 驱动（安装器自动处理）

## 🙏 鸣谢

基于 [minysito/StadiaLink](https://github.com/minysito/StadiaLink)（GPL-3.0）与
[aisk/WinStadia](https://github.com/aisk/WinStadia)（GPL-3.0）；
刷机协议参考 [GaryOderNichts/StadiaController](https://github.com/GaryOderNichts/StadiaController)（MIT）；
固件补丁参考 [rinkehorb/stadia-rate-firmware](https://github.com/rinkehorb/stadia-rate-firmware)（MIT）。
完整列表见应用内「鸣谢」页。
