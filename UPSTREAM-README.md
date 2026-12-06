# 第三方代码与许可声明

## minysito/StadiaLink

- 仓库: https://github.com/minysito/StadiaLink
- 许可: GPL-3.0
- 关系: StadiaToolBox 的应用界面与结构以此项目为基础（fork 并大幅修改），保留原作者的版权声明；所有修改同样以 GPL-3.0 分发。

## aisk/WinStadia

- 仓库: https://github.com/aisk/WinStadia
- 源: https://github.com/aisk/WinStadia/commit/e9e84a0a24c3cc13bf7cc7ac2b8baa2b653ce80a
- 许可: GPL-3.0
- 关系: `driver/` 下的 UMDF 驱动结构、Stadia 输入到 XInput 的翻译、USB/蓝牙传输与安装/构建脚本源自 WinStadia 并包含修改。派生文件：`winstadia.c`、`winstadia.h`、`stadia.c`、`usb.c`、`bluetooth.c`、`winstadia.inf`、`build.ps1`、`install.ps1`、`status.ps1`。

## GaryOderNichts/StadiaController

- 仓库: https://github.com/GaryOderNichts/StadiaController
- 许可: MIT
- 关系: 刷机流程（SDP 写入、flashloader 协议）参考其 `stadiatool` 实现；相关算法在 `app/Firmware.cs` 中以独立代码实现，并在文件头保留 MIT 声明。

## tchebb/nxp-sdp-overrun

- 仓库: https://github.com/tchebb/nxp-sdp-overrun
- 许可: GPL-3.0
- 关系: HAB 绕过（SDP 溢出）作为外部刷机步骤调用，本仓库不包含其代码。

## rinkehorb/stadia-rate-firmware

- 仓库: https://github.com/rinkehorb/stadia-rate-firmware
- 许可: MIT
- 关系: 回报率与死区几何研究（A/B/C 模式）作为固件改造参考；本仓库不包含其固件镜像。

## TommyLiu06/Stadia-Xbox-Firmware

- 仓库: https://github.com/TommyLiu06/Stadia-Xbox-Firmware
- 许可: 仓库无 LICENSE 文件（默认保留所有权利）
- 关系: 死区改造方案与验收方法参考；未复制其代码。

## 其他

- `ikun3874/StadiaLink`（GPL-3.0）——径向死区补偿方案参考。
- `YUYEYU1412/Stadia-Flasher`——Windows 刷机工具参考（见其仓库许可以）。
- Google Stadia——原厂固件、硬件与逆向工程资料。

若上述任一权利人提出异议，我们将移除相应内容。本项目为社区非官方工具，与 Google 无关。
---

## MIT License 全文（GaryOderNichts/StadiaController）

```
MIT License

Copyright (c) 2023 GaryOderNichts

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```