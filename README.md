# ANLAbel 简体中文版

开源的 Windows 工业标签设计与打印工具，支持直接基于本地 Excel / CSV 数据批量设计、预览与打印标签。轻量、独立、稳定、无需云服务。

- [下载 Windows 64 位简体中文安装包](https://github.com/Dripman/anlabel/releases/latest)
- [简体中文使用说明](docs/ANLAbel-使用说明-简体中文.txt)
- [English README](README.en.md)
- 上游原版仓库：[ducancdt/anlabel](https://github.com/ducancdt/anlabel)（基于 `v0.266`）

---

## 中文 Fork 修改说明（2026-12-10）

本项目基于上游 [ducancdt/anlabel](https://github.com/ducancdt/anlabel) `v0.266` 进行简体中文化与本地化适配修复，主要改动如下：

1. **全界面简体中文化**
   - 完整汉化全部 25 个 WPF 窗口、设计器右键菜单、预检与状态提示、内置帮助手册。
2. **修复打印预览（Ctrl+P）闪退与跨线程问题**
   - 修复 `PrintPreviewWindow.xaml` 中 `ProgressBar.Value` 绑定至只读属性 `PreviewProgressPercent` 时因默认 `TwoWay` 绑定导致触发 `InvalidOperationException` 闪退的问题（改为 `Mode=OneWay`）。
   - 修复预览计划解析在 MTA 线程池直接调用 WPF `PrintDialog` 的问题，改为通过专用 STA 线程执行。
   - 在 `App.xaml.cs` 注册全局未处理异常捕获并输出日志至 `%LocalAppData%\ANLAbel\logs\crash.log`，防止静默闪退。
3. **兼容国产热敏标签打印机（以得力 DL-888B(NEW) 为例）**
   - 兼容热敏驱动返回的 `ConflictStatus.ConflictResolved` 有效票据，并在 DPI 冲突时自动回退重试，不再直接阻断打印。
   - 当热敏驱动上报的可打印区域超出当前纸张边界（`imageable-area-outside-media`）或默认卷纸尺寸与自定义标签不同时，自动忽略驱动异常边界并按模板精确物理尺寸渲染输出。
4. **完善中文字体与中英文混排打印支持**
   - 在字体目录 `TextStylePickerCatalog` 中新增 **微软雅黑、宋体、楷体、黑体、仿宋、等线、新宋体** 等常用 Windows 中文字体，并在下拉列表中优先显示中文名称。
   - 为 `Arial`、`Courier New`、`Segoe UI` 等默认英文字体增加确定性中文回退链，使默认字体输入中文时无需报错即可正常预览与打印。
5. **新增 Windows x64 安装包脚本**
   - 新增 NSIS 64 位简体中文安装脚本 [`installer/ANLAbel-zh-CN-x64.nsi`](installer/ANLAbel-zh-CN-x64.nsi)。

---

## 基本使用流程

1. 下载并安装 Windows 64 位（`x64`）简体中文安装包。
2. 设置标签物理尺寸（mm），放置文本、文本框、一维码、二维码（QR / DataMatrix）、图片与图形。
3. 导入本地 Excel（`.xlsx` / `.xls`）或 CSV 文件，将列字段绑定到标签对象。
4. 点击 **预览（Ctrl+P）** 检查排版与预检结果，选择已安装的标签打印机队列后直接打印。

---

## 构建、测试与打包

### 运行单元测试（.NET 8）

```bash
dotnet restore src/ANLAbel.UnitTests/ANLAbel.UnitTests.csproj
dotnet test src/ANLAbel.UnitTests/ANLAbel.UnitTests.csproj --no-restore
```

### 发布 Windows x64 自包含版本与 NSIS 打包

```bash
dotnet publish src/ANLAbel.App/ANLAbel.App.csproj -c Release -r win-x64 --self-contained true -p:EnableWindowsTargeting=true -o publish_out/release-x64
makensis installer/ANLAbel-zh-CN-x64.nsi
```

---

## 开源协议

本项目遵循 **GNU General Public License v3.0（GPL-3.0-only）** 开源协议发布，完整协议文本见 [LICENSE](LICENSE)。
上游原作者与版权归属请参见原仓库 [ducancdt/anlabel](https://github.com/ducancdt/anlabel)。
