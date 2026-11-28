# Unity AI Engineering Harness

面向 Unity 游戏客户端的 Codex 辅助开发工作流。首个验证项目为 SLG UI Framework。在 Codex Work 打开工程根目录。项目级 AGENTS.md 指向[架构索引](Architecture.md)和三个专项流程文件，由 Codex 按任务显式读取。

## 第一次使用

在 Work 中输入：「按项目规范复跑红点领域测试，只验证。告诉我每项用例的结果，并给出本次新报告的路径。」Codex 运行独立 NUnit 测试并核对生成的 XML。

处理开发需求时，可以输入：「需求是〈预期行为〉，验收条件是〈玩家操作与可观察结果〉。先定位入口和现有用例，按项目规范实现并验证，提交变更摘要和测试证据供我审查。」涉及业务语义的取舍由负责人决定。

需要 Unity Editor 时，由你在本机终端执行下节对应命令，把打印出的 summary.json 路径发给 Work。Codex 核对本次数据并说明失败发生在哪一步。遇到已有业务测试失败，由你决定是否另开修复任务。

## 迁移到其他 Unity 项目

可复用规则到专项流程的映射方式、CLI 的报告格式和人工审查步骤。接入新工程时，按实际程序集、模块入口和测试更新架构索引与专项流程；核对编辑器版本、安装路径和 Test Framework。迁移 Compile 命令需带上 HarnessCompile.cs 及其 .meta，或将 -executeMethod 改为新工程的编译检查入口。红点独立运行器和 RedPointTreeTests 用例属于本案例。跨工程运行尚待实测。

## 复现

在 Windows PowerShell 中切换到工程根目录。使用 ProjectSettings 指定的编辑器，首次打开项目需能完成许可检查、包解析与导入。运行批处理时先关闭占用同一工程的编辑器。以下命令分别产生独立结果。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Verify-Unity.ps1 -Mode Compile
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Verify-Unity.ps1 -Mode EditMode -Filter RedPointTreeTests
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Verify-Unity.ps1 -Mode EditMode
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Tools\Verify-Unity.ps1 -Mode PlayMode
```

非默认安装位置可传 -Editor 和 Unity.exe 的绝对路径。每次运行查看打印的 HarnessRuns 子目录。summary.json 给出模式、editorExit、通过/失败数和诊断；editor.log 由编辑器生成，测试 XML 由 Unity Test Framework 生成。外层退出 0 表示该项通过，1 表示失败或未取得证据。Compile 检查脚本编译和 Editor 入口执行，不生成 Player。

## 独立复核案例

下节启动诊断与 `evidence/` 下的归档均来自 D 盘历史副本。当前项目的验证结果请查看命令本次输出的路径。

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
