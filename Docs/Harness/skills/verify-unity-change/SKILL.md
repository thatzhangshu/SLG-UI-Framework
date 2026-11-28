---
name: verify-unity-change
description: 用于 Unity 项目编译、EditMode 和 PlayMode 测试、诊断缺失结果与根据失败断言回归修复。
---
读取 ProjectVersion.txt 及 asmdef，选择最窄的可观测断言。纯数据结构用 EditMode；涉及 Unity 帧、销毁和窗口交互用 PlayMode。
依照项目 AGENTS.md 选择执行环境。本机 Editor 验证由操作者运行 Tools/Verify-Unity.ps1，先用 -Filter 定向跑。向操作者索取命令打印的 summary.json 路径，在同目录核对模式、过滤条件、editorExit 和 results.xml 中的 test-case。Compile 模式核对 editor.log 中的 [Harness] compile-ok。汇报实际执行者、命令和证据路径。已归档报告注明为历史记录；启动失败导致缺少 XML 时标记为未执行。
独立于引擎的红点节点可通过 Tools/Test-RedPointDomain.ps1 执行同一 NUnit 用例。记录运行器；领域测试与 Editor 验收分别计数。
修复后用同一个过滤条件复跑，再运行编译与相关套件。向人工审查人列出断言、影响范围和未验收项。
