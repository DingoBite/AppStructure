using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AppStructure.BaseElements;

namespace AppStructure.Tests.Editor
{
    public class LifecycleStaticElementProbe : StaticStateViewElement<int, object>
    {
        [NonSerialized] public string Label;
        [NonSerialized] public List<string> Trace;
        [NonSerialized] public Action PreInitializeAction;
        [NonSerialized] public Action CancelAction;
        [NonSerialized] public Func<Task> InitializeAction;
        [NonSerialized] public Func<object, Task> BindAction;
        [NonSerialized] public Func<Task> PostInitializeAction;
        [NonSerialized] public Func<Task> DeinitializeAction;
        [NonSerialized] public object LastBoundModel;

        public override void PreInitialize()
        {
            Trace.Add(Label + ".pre");
            PreInitializeAction?.Invoke();
        }

        public override Task InitializeAsync()
        {
            Trace.Add(Label + ".initialize");
            return InitializeAction?.Invoke() ?? Task.CompletedTask;
        }

        public override Task BindAsync(object appModel)
        {
            Trace.Add(Label + ".bind");
            LastBoundModel = appModel;
            return BindAction?.Invoke(appModel) ?? Task.CompletedTask;
        }

        public override Task PostInitializeAsync()
        {
            Trace.Add(Label + ".post");
            return PostInitializeAction?.Invoke() ?? Task.CompletedTask;
        }

        public override void CancelPendingOperations()
        {
            Trace.Add(Label + ".cancel");
            CancelAction?.Invoke();
        }

        public override Task DeinitializeAsync()
        {
            Trace.Add(Label + ".deinitialize");
            return DeinitializeAction?.Invoke() ?? Task.CompletedTask;
        }
    }
}
