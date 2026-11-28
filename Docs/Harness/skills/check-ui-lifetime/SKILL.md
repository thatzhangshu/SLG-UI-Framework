---
name: check-ui-lifetime
description: 检查关闭重开、切换账号、待完成的界面加载和列表对象回收中的状态与资源所有权。
---
读 UIManager.OpenUIAsync 与 CompleteOpen，画出调用者取消、共享请求、会话切换、加载完成的次序。检查 await 后实例存活、session、取消状态，检查 finally 清理的是否仍为同一个 pending 请求。
分开追踪 prefab 来源、窗口实例与列表 Item。对照 IUIResourceLoader、ReleaseUI 与 UIItemPool，写清每个对象谁持有、何时回收；引入新的资源后端才讨论其专属句柄。
使用现有 PlayMode 测试或可控的延迟 loader 复现旧回包晚于新请求，断言当前窗口与 pending 数；记录对象释放和订阅解除的证据。
