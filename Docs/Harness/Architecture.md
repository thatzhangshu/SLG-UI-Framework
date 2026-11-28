# 架构与变更入口

| 源码入口（Assets/_Project/Scripts 下） | 责任与评审点 |
| --- | --- |
| Runtime/Bootstrap/GameLauncher.cs | Awake 初始化 UIRegistry 并加载配置。SwitchSession 重置 UI、邮件绑定和红点状态，重新注册节点后打开 MainHUD。 |
| Runtime/Framework/UI/Core/UIManager.cs | 根据 UIRegistry 的定义打开界面，统一管理实例、缓存和 pending。同类型同 key 可共享请求，CompleteOpen 在 await 后核对会话和取消状态。 |
| Runtime/Framework/UI/Loading | IUIResourceLoader 提供同步及带 CancellationToken 的异步加载。直接引用 Prefab 还可走 Catalog 定义。 |
| Runtime/Framework/RedPoints | Manager 注册树、刷新路径计数并通知订阅者。Node 保存父子关系与 SelfCount、TotalCount。 |
| Runtime/Game/Configuration/RedPoints 与 Game/Integration/RedPoints | Game 层声明业务节点，并把邮件变化接入通用红点树。 |
| Tests/EditMode、Tests/PlayMode | 复用 SLG.Tests.EditMode 与 SLG.Tests.PlayMode；前者可验证纯数据，后者覆盖界面实例和场景。 |

Codex 在本地项目中读取 AGENTS.md 和任务对应的流程文件，模型据此选择变更并调用 PowerShell。CLI 的进程退出状态、XML 断言和日志返回到同一会话。模型根据实际结果修改代码，人工审查行为约定、变更和最终验收记录。
