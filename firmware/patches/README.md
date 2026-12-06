# 固件差分补丁（Firmware Patches）

这些 `.fwpatch` 文件是在**原厂固件**上应用的小型差分补丁（约 3 KB），
让分发不必包含 1 MB 的完整固件（其中含 Google 版权内容）。

## 前置

你需要**原厂固件** `bruce_pvt_a_prod_signed.bin`：

- SHA-256：`466ddd2dbcd8d1a66e2826f25849a6e5e45d9bb7e696e3fe0d500af56a5507a3`
- 从官方 Stadia 更新器或社区镜像获取

## 生成完整镜像

```bash
python tools/fwpatch.py apply <原厂固件> firmware/patches/<变体>.fwpatch <输出.bin>
```

输出镜像的 SHA-256 应与 [../README.md](../README.md) 中对应变体一致。

## 变体

| 补丁 | 对应固件 | 说明 |
|---|---|---|
| `bruce_pvt_a-r15_stadia.fwpatch` | `bruce_pvt_a-r15_stadia.bin` | A 模式 r15（推荐） |
| `bruce_pvt_a-r5_stadia.fwpatch` | `bruce_pvt_a-r5_stadia.bin` | A 模式 r5 |
| `bruce_pvt_none_stadia.fwpatch` | `bruce_pvt_none_stadia.bin` | none 透传 |

## 校验

```bash
python tools/fwpatch.py verify <输出.bin> <SHA-256>
```

完整分发声明见 [../NOTICE.md](../NOTICE.md)。