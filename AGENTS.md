# Unity AI Engineering Harness

本项目基于 SLG UI Framework。Codex 读取需求后，先读 Docs/Harness/Architecture.md，再按任务读取对应 SKILL.md 并执行其中的步骤。项目内的相对路径从仓库根目录解析。

| 任务 | 必读流程 |
| --- | --- |
| 业务依赖、红点树、UI 框架变更 | Docs/Harness/skills/review-ui-architecture/SKILL.md |
| 界面重开、异步结果、资源与缓存 | Docs/Harness/skills/check-ui-lifetime/SKILL.md |
| 新增回归用例、运行 CLI、分析失败 | Docs/Harness/skills/verify-unity-change/SKILL.md |

先定位业务入口、状态所有者、现有回归测试，再改动。保持 SLG.Framework 独立于 Game。UI Key 与 Prefab 来源遵循现有 Catalog。生成的 Bindings.g.cs 应通过现有编辑器工具更新。保留 Unity 资源及脚本的 .meta。

修复问题时先用有界断言复现，再执行相同用例。区分 Editor 启动、脚本编译、测试断言和人工验收。保存命令、退出状态与结果文件。人工负责确认规则、涉及业务语义或架构的决策、审查 diff 和最终验收。

需要 Editor 时，Work 从项目根目录运行 Tools/Verify-Unity.ps1。若当前聊天在受限环境中，且同一环境曾在 Editor 启动时出现 Sentinel H0033，优先通过命令工具的单次审批发起本轮具体的 Unity 验证命令；当前已允许本机执行时直接运行。按 Docs/Harness/README.md 选择模式，核对本轮脚本和 Editor 的退出码及报告。自动启动不可用时，由操作者在本机终端运行对应命令并返回本轮 summary.json 路径。独立 NUnit 测试仍可直接运行。只要求验证时，记录失败用例与证据，把修复决定留给操作者。
