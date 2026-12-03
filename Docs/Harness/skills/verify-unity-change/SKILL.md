---
name: verify-unity-change
description: 用于 Unity 项目编译、EditMode 和 PlayMode 测试、诊断缺失结果与根据失败断言回归修复。
---
读取 ProjectVersion.txt 及 asmdef，选择最窄的可观测断言。纯数据结构用 EditMode；涉及 Unity 帧、销毁和窗口交互用 PlayMode。
按项目 AGENTS.md 和 Docs/Harness/README.md 从根目录自动运行 Tools/Verify-Unity.ps1，先用 -Filter 定向跑。只有 EditMode 的精确过滤值 RedPointTreeTests 使用 RedPointBatch.Run 同步入口。其他测试使用 Unity Test Framework CLI。自动启动不可用时，由操作者在本机终端运行相同命令并返回脚本打印的 summary.json 路径。需复核标准 CLI 或运行含跨帧用例的红点 fixture 时，追加 -StandardTestRunner。

出现 Sentinel H0033 弹窗时，先按本轮 PID 和报告定位失败。若 Editor 返回 140063 且 editor.log、results.xml 均未生成，记录为许可通信阶段启动失败，测试未执行。若失败命令在受限环境运行，且当前命令工具支持单次本机执行审批，针对相同项目、模式和过滤条件请求该次执行，核对新目录。审批不可用或本机运行仍遇同一错误时，保留两次运行各自的证据，使用人工后备。

在本轮输出目录核对 summary.json 的 mode、filter、runner、status、editorExit 和 results.xml 的用例全名、结果与计数。脚本与 Editor 均须退出 0，且两份报告须一致才记为通过。若写出 XML 后退出超时，分别记录断言结果与退出失败。启动失败且没有 XML 时，注明测试未执行。Compile 模式核对 editor.log 中的 [Harness] compile-ok。汇报实际执行者、命令、退出码和报告路径，归档结果注明为历史记录。
独立于引擎的红点节点可通过 Tools/Test-RedPointDomain.ps1 执行同一 NUnit 用例。记录运行器；领域测试与 Editor 验收分别计数。
修复后用同一个过滤条件复跑，再运行编译与相关套件。向人工审查人列出断言、影响范围和未验收项。
