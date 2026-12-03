# Unity AI Engineering Harness

面向 Unity 游戏客户端的 Codex 辅助开发工作流。首个验证项目为 SLG UI Framework。在 Codex Work 打开工程根目录。项目级 AGENTS.md 指向[架构索引](Architecture.md)和三个专项流程文件，由 Codex 按任务显式读取。

## 第一次使用

在 Work 中输入：「按项目规范复跑红点领域测试，只验证。告诉我每项用例的结果，并给出本次新报告的路径。」Codex 运行独立 NUnit 测试并核对生成的 XML。

处理开发需求时，可以输入：「需求是〈预期行为〉，验收条件是〈玩家操作与可观察结果〉。先定位入口和现有用例，按项目规范实现并验证，提交变更摘要和测试证据供我审查。」涉及业务语义的取舍由负责人决定。

需要 Unity Editor 时，Work 通过本机命令工具运行下节对应命令，并使用当前环境提供的命令审批。若无法自动启动，由操作者在项目根目录运行同一命令，把本次打印的 summary.json 路径交给 Work。遇到已有业务测试失败，由你决定是否另开修复任务。

## 迁移到其他 Unity 项目

可复用规则到专项流程的映射方式、CLI 的报告格式和人工审查步骤。接入新工程时，按实际程序集、模块入口和测试更新架构索引与专项流程，核对编辑器版本、安装路径和 Test Framework。迁移 Compile 命令需带上 HarnessCompile.cs 及其 .meta，或将 -executeMethod 改为新工程的编译检查入口。红点独立运行器和 RedPointTreeTests 用例属于本案例。迁移后用目标工程的入口复验并保存该工程的报告。

## 复现

在 Windows PowerShell 中切换到工程根目录。使用 ProjectSettings 指定的编辑器，首次打开项目需能完成许可检查、包解析与导入。运行批处理时先关闭占用同一工程的编辑器。以下命令分别产生独立结果。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Verify-Unity.ps1 -Mode Compile
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Verify-Unity.ps1 -Mode EditMode -Filter RedPointTreeTests
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Verify-Unity.ps1 -Mode EditMode
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Verify-Unity.ps1 -Mode PlayMode
```

精确指定 `-Mode EditMode -Filter RedPointTreeTests` 时，脚本以 `-executeMethod SLG.Tests.EditMode.RedPointBatch.Run -quit` 启动项目指定的 Editor。入口用 Unity Test Framework API 同步运行完整 fixture，将 NUnit 返回的测试树写入 results.xml，随后由 Editor 自行退出。其他测试过滤条件、全量 EditMode 和 PlayMode 沿用标准 CLI。如需使用标准 CLI 人工复核，或今后 fixture 中加入跨帧用例，请在本机终端的定向命令末尾加 `-StandardTestRunner`。

非默认安装位置可传 -Editor 和 Unity.exe 的绝对路径。只使用命令本次打印的 HarnessRuns 子目录。测试通过需脚本退出 0、summary.json 的 status 为 Passed 且 editorExit 为 0，并核对同目录 results.xml 中的用例全名与通过、失败、跳过数。退出超时时保留已生成的 XML，并单独报告 Editor 退出失败。Compile 检查脚本编译及 editor.log 的 `[Harness] compile-ok` 标记。

2026-11-28，本项目在 Unity 2022.3.62f3c1、Test Framework 1.1.33 上以相同红点命令完成冷编译与热启动复跑。两次均为脚本和 Editor 退出 0，4 项通过、0 项失败、0 项跳过。本机运行目录分别为 `HarnessRuns/20261128-183154-EditMode-a7a7b800` 和 `HarnessRuns/20261128-183248-EditMode-5eb3e897`。

## 独立复核案例

### 本项目的 PlayMode 启动对照（2026-11-28）

19:56 的 `HarnessRuns/20261128-195617-PlayMode-c2ef2c23` 记录了 Sentinel 弹窗和 Editor 退出码 140063，当时没有 Editor 日志或测试 XML。19:57 在本机命令环境以同一 Editor 版本复跑 `-Mode PlayMode -Filter UIRegressionTests`，标准 Test Runner 执行 26 项，全部通过，Editor 和脚本均返回 0。报告在 `HarnessRuns/20261128-195744-PlayMode-f5077b83`。第一次运行的权限模式未记录。

若当前聊天已在受限环境遇到该错误，可通过受支持的单次命令审批执行下列命令。人工后备也可在工程根目录使用此命令，按其打印的路径核对新报告。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Verify-Unity.ps1 -Mode PlayMode -Filter UIRegressionTests -TimeoutMinutes 3
```

下节红点启动诊断与 `evidence/` 下的归档均来自 D 盘历史副本。当前项目的验证结果请查看命令本次输出的路径。

### Work 与本机终端的启动差异（2026-11-28）

同一工程、编辑器版本和红点过滤条件，本机 PowerShell 取得 [3 项通过的 Editor XML](evidence/redpoint-editor-results.xml)。Work 直接运行下列命令时，脚本启动的 Unity.exe（本次 PID 46928）显示了 Sentinel LDK Protection System 窗口，操作者确认提示为 H0033。确认弹窗后编辑器退出码 140063，脚本退出码 1，运行目录只生成了 [summary.json](evidence/redpoint-work-startup.json)。测试未执行。两个环境启动结果不同的底层原因待确认。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File Tools/Verify-Unity.ps1 -Mode EditMode -Filter RedPointTreeTests -TimeoutMinutes 3
```

若 Work 出现同一启动错误，当前可用路径是由操作者在本机 PowerShell 运行定向测试，将这次打印的 summary.json 路径交给 Codex。Codex 在同一目录读取 results.xml 核对测试名及结果。记录执行者和运行目录，以便区分直接执行与人工辅助执行。

**2026-11-28 启动诊断补记。** 在 11:10:26 的 Work 复现中，Unity.exe（17252）成功创建 hasp_rt.exe（47252）。后者在 11:10:26.7115425 创建本地命名管道成功，Unity 在 11:10:26.7132557 请求以读写方式打开同一管道时得到 ACCESS DENIED。Unity 于 11:10:29.7138969 以 140063 退出，许可子进程随后以 -1 退出。同一捕获中的另一组进程（17160/16076）曾成功写入自己的 Sentinel 管道。已定位失败操作，具体拒绝访问的策略尚未确认。本机终端执行 Editor、Work 读取本次报告的流程可继续使用。

### 红点领域测试

使用工程锁定版本的 Unity Mono 和已导入项目的 NUnit 包缓存。本机可直接运行下列命令，源码使用当前工作副本。其他机器替换为自己的已导入项目路径。

```powershell
Set-Location -LiteralPath 'C:\Users\73591\SLG-UI-Framework'
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Test-RedPointDomain.ps1
```

对照实验可额外传 -SourceRoot 指向基线提交的干净副本；两次运行都使用当前测试文件。脚本编译实际 RedPointNode.cs 和相同 NUnit fixture，执行后打印 XML 路径及退出状态。覆盖范围限定为红点节点逻辑。

[案例、结果与人工验收](Case-RedPoint.md)
