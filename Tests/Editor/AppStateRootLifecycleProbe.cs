using System;
using System.Collections.Generic;
using AppStructure.BaseElements;

namespace AppStructure.Tests.Editor
{
    public class AppStateRootLifecycleProbe : AppStateRoot<int, object>
    {
        [NonSerialized] public List<string> Trace;
        [NonSerialized] public Action DefaultResetAction;
        [NonSerialized] public int DefaultResetCount;

        public void Configure(List<string> trace, StateViewElement<int, object>[] stateElements, StaticStateViewElement<int, object>[] staticElements)
        {
            Trace = trace;
            _stateElements = new List<StateViewElement<int, object>>(stateElements);
            _staticElements = new List<StaticStateViewElement<int, object>>(staticElements);
        }

        protected override void SetDefaultValues()
        {
            DefaultResetCount++;
            Trace.Add("root.defaults");
            DefaultResetAction?.Invoke();
        }
    }
}
