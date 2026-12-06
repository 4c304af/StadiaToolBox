# 固件分发声明（Firmware Distribution Notice）

> 本文件适用于本项目分发或提及的**全部 Stadia 手柄固件镜像**（`*.bin`），
> 包括但不限于：RATE-B 回报率补丁、死区变体（none / A / B / C）、
> 以及基于 Google 官方固件生成的任何派生物。

## 1. 版权归属

本分发中的固件镜像是 **Google 官方 Stadia 手柄固件**（`bruce_pvt_a_prod_signed.bin`，
SHA-256 `466ddd2dbcd8d1a66e2826f25849a6e5e45d9bb7e696e3fe0d500af56a5507a3`）的**派生物**：

- **固件主体内容版权归 Google LLC 所有。**
- 派生的补丁代码（回报率档位、摇杆死区几何）由各自作者以 **MIT** 许可发布，
  详见上游项目与 `LICENSE`。
- **固件镜像整体不在 MIT 许可、也不在本项目 GPL-3.0 许可范围内。**

## 2. 使用限制

上述固件镜像**仅限**：

- 个人研究、学习与技术验证
- 设备恢复、回滚与个人使用
- **非商业用途**

**禁止：**

- 商业分发、销售、捆绑销售或用于营利服务
- 再许可（sublicense）或声称对固件拥有版权/所有权
- 删除或修改本声明与版权信息
- 在违反当地法律的前提下使用

## 3. 刷写风险

- 刷写固件**可能导致设备无法使用（变砖）**，且可能不可逆。
- 本项目固件需刷入**已烧写 `FIELD_RETURN` eFuse（HAB 已解锁）**的设备；
  未解锁设备无法启动未签名镜像。
- 刷写前请阅读对应上游项目文档（如 `stadia-rate-firmware`、`Stadia-Xbox-Firmware`）。
- **所有操作风险由使用者自行承担。** 本项目不对固件正确性、兼容性、
  设备损坏或数据丢失承担任何责任。

## 4. 原厂固件获取

- 原厂固件可通过官方 Stadia 更新器或其公开镜像获取。
- 本项目**不再分发原厂固件本体**；如需原厂固件用于回滚，请自行从上述来源获取并核对 SHA-256。
- 构建补丁镜像需要原厂固件作为输入，详见各项目的构建说明。

## 5. 第三方声明

| 组件 | 版权/许可 | 说明 |
|---|---|---|
| Google Stadia 官方固件 | 版权归 Google | 固件主体 |
| rinkehorb/stadia-rate-firmware | MIT | RATE-B 补丁与死区几何（代码部分） |
| TommyLiu06/Stadia-Xbox-Firmware | 无 LICENSE（保留所有权利） | 死区改造方法参考（未复制代码） |
| GaryOderNichts/StadiaController | MIT | 刷写协议参考 |

## 6. 免责声明

```text
THE FIRMWARE IMAGES AND RELATED MATERIALS ARE PROVIDED "AS IS",
WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT
LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR
PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT
HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN
AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN
CONNECTION WITH THE FIRMWARE OR THE USE OR OTHER DEALINGS IN THE
FIRMWARE.

THIS IS AN UNOFFICIAL COMMUNITY PROJECT. IT IS NOT AFFILIATED WITH,
ENDORSED BY, OR SPONSORED BY GOOGLE LLC.
```

## 7. 联系人

如任何权利人认为本分发侵犯其权益，请通过项目 issue 提出，我们将及时移除相关内容。

---

**最后更新：** 2026-12-06
