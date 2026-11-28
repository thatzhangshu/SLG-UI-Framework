# 红点注册防环

以下执行记录及 `evidence/` 中的报告来自 D 盘副本 `D:\unityAIEngineeringHarness`。当时的红点套件有 3 项；其后新增了第 4 项，验证清零一个子节点后同级计数保持为 3、父节点总数从 5 降为 3。当前项目每次复跑的报告位于本项目的 `HarnessRuns/`。

基线为 SLG-UI-Framework 提交 a0ea63e4af180a09fa1b42dcfa1ac79d8a99a8c7。本次使用其已提交文件在独立工程中实施，原工作区的未提交内容未纳入。

## 需求与依据

GameLauncher.SwitchSession 调用 GameRedPointRegistration.RegisterAll，业务把邮件未读数汇总到 Mail、MainHUD 和 Root。RedPointManager.RegisterNode 最终调用 RedPointNode.AddChild。原实现只检查子节点是否已在当前列表中。若误将 Root 挂到孙节点，RefreshUpwards 将无法到达空父节点。现有配置检查未发现已成环的证据，本次修复针对注册 API 接受错误输入的行为。

## 执行记录

1. 按架构审查流程定位注册写入点和后续遍历。按验证流程选择直接断言 Parent 和 Children，使错误输入也能在有限时间内返回。
2. 新建三个 NUnit 用例，基线上运行 Unity Mono + 项目 NUnit。自注册及三级树的祖先回挂均违反「根节点 Parent 为空」断言。合法重复注册的子节点计数为 3，通过。[修复前 XML](evidence/domain-before.xml)
3. 只修改 AddChild。在写入 Children 和 Parent 前，从候选父节点沿 Parent 上溯；遇到 child 时提前返回。新增成本在注册阶段，为 O(树高) 时间、O(1) 额外空间。
4. 保持测试文件不变，重跑同一命令，三个用例均通过。业务修复迭代一次。[修复后 XML](evidence/domain-after.xml)
5. 编译、EditMode 定向和 PlayMode 启动尝试均返回编辑器退出码 140063，缺少 Editor 日志与成功标记或 XML。根因未确定。[编译](evidence/compile.json) · [EditMode](evidence/editmode.json) · [PlayMode](evidence/playmode.json)

## 代码审查及验收

2026-11-28 更新：在本机 Windows PowerShell 中启动 Unity Editor，使用 EditMode 的 RedPointTreeTests 过滤条件复跑。实际执行 3 项，3 项通过，0 项失败或跳过，编辑器退出码 0。[Unity 测试报告](evidence/redpoint-editor-results.xml) · [运行摘要](evidence/redpoint-editor-summary.json)。第 5 步记录的是此前的启动尝试。全量回归与人工验收另行记录。

现有业务注册是单父树，调用点使用 RegisterNode。局部保护依赖输入结构在调用前为合法树。跨父节点动态迁移和外部直接调用 SetParent 尚无完整约束；若需要支持动态改挂，需要另行确定旧父节点扣减、通知顺序和所有权。本次没有扩展这套语义。

| 人工验收项 | 复核方法 | 状态 |
| --- | --- | --- |
| 错误的自引用或回挂是否应静默忽略 | 查看 AddChild diff，确定是否需要开发期告警 | 待负责人确认 |
| 正常分支的计数与原有项目回归 | 本机 Editor，Work 对照日志与 XML | [编译通过](evidence/local-compile-summary.json)；[全量 EditMode 53 通过、4 失败](evidence/local-editmode-summary.json)；[PlayMode 29 通过](evidence/local-playmode-summary.json) |
| 邮件未读数显示 | Demo_Main 中读完最后一封未读邮件，观察入口红点 | 据操作者反馈，按预期消失 |

Codex 执行领域测试并修复一次。操作者执行本机 Editor 验证及游戏内检查，Harness 版本最终签收由负责人决定。4 个 EditMode 失败来自 UI 绑定测试，保留为工作流报告项目问题的实例。生命周期专项流程已编写，尚待单独实战验证。

## 可用简历表述

基于 Codex 为 Unity SLG UI 项目编写项目级开发规则、专项审查流程和命令行验证脚本；用 NUnit 回归用例复现并修复红点树错误注册问题，留存修复前后的测试报告。
