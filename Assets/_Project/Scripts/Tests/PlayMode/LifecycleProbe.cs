using System;
using System.Collections.Generic;
using SLG.Framework.UI.Base;

namespace SLG.Tests.PlayMode
{
    public sealed class LifecycleProbe : UIBase
    {
        public readonly List<string> Calls = new();
        public Action ClosedAction;
        protected override void OnCreate() => Calls.Add("create:" + Definition.Key);
        protected override void OnEnter(object data)
        {
            Calls.Add("enter:" + data);
            if (data is Action action) action();
        }
        protected override void OnRefresh(object data) => Calls.Add("refresh:" + data);
        protected override void OnClosing() => Calls.Add("closing");
        protected override void OnClosed()
        {
            Calls.Add("closed");
            ClosedAction?.Invoke();
        }
        protected override void OnDispose() => Calls.Add("dispose");
    }
}
