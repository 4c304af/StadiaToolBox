# StadiaToolBox 固件镜像

本目录分发 Stadia 手柄（rev. A / PVT，已烧写 `FIELD_RETURN` eFuse）可用的改造固件。
**分发声明见 [NOTICE.md](NOTICE.md)：固件主体版权归 Google，仅限个人非商业使用。**

## 镜像列表

| 文件 | 摇杆几何 | 死区 | 边界跳变 | 推荐场景 |
|---|---|---|---|---|
| `bruce_pvt_a-r15_stadia.bin` | **A 模式**（径向死区 + 拉伸补偿） | 15 计数（≈11.8%） | **已消除**（最小非零输出 ≈0.9%） | **当前推荐**，中心平滑 |
| `bruce_pvt_a-r5_stadia.bin` | A 模式 | 5 计数（≈3.9%） | 部分保留（≈8.9%） | 想保留更小中心死区时 |
| `bruce_pvt_none_stadia.bin` | none（透传） | 无 | 保留（≈11.8%） | 只想恢复原厂手感 |

## SHA-256

```text
4cc7010cb42c47c1ff4502fe57fabd7756ea74b79aac8cc0bc78a99c1559ab95  bruce_pvt_a-r15_stadia.bin
1df27c0eda2617486c4665facb268a70e9229274e2acd8b054f85cc74ded42de  bruce_pvt_a-r5_stadia.bin
4ad83136b57454846febcc0b65560ada33a694ffe8407a6a57ccdecf07fde4f7  bruce_pvt_none_stadia.bin
```

## 共同特性

- **保持原厂 Stadia HID 身份**（`18d1:9400`），不伪装 Xbox
- **有线回报率档位**：250 / 500 / 1000 Hz，热键 `Stadia + 方向上/下` 切换
- **签名区不变**：`0xFF000` 起的 IVT / CSF / 签名与原厂一致
- 蓝牙链路不受回报率补丁影响（约 125 Hz）

## 刷写前提

1. 设备必须**已烧写 `FIELD_RETURN` eFuse**（HAB 解锁）；未解锁设备无法启动未签名镜像。
2. 刷写会写入 **Application A（`0x60040000`）**；原厂固件仍可回滚。
3. **不要**在刷写过程中断电或拔 USB。

## 刷写方式

- **StadiaToolBox**：「设置 → 安装蓝牙固件 → 选择本地 firmware」，选择本目录的 `.bin`。
- **外部工具**：`stadiatool`（GaryOderNichts）或本项目记录的 SDP + flashloader 流程。

## 回滚

刷回**原厂固件**（`bruce_pvt_a_prod_signed.bin`，
SHA-256 `466ddd2dbcd8d1a66e2826f25849a6e5e45d9bb7e696e3fe0d500af56a5507a3`）即可恢复。

## 来源与许可

- 补丁逻辑：`rinkehorb/stadia-rate-firmware`（MIT）
- 死区几何研究：`rinkehorb/stadia-rate-firmware` + `TommyLiu06/Stadia-Xbox-Firmware`（方法参考）
- 固件主体：Google Stadia 官方固件（版权归 Google）

完整声明见 [NOTICE.md](NOTICE.md) 与仓库根 [NOTICE-FIRMWARE.md](../NOTICE-FIRMWARE.md)。
