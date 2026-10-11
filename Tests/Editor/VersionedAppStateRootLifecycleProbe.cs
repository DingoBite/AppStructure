using System;
using System.Threading.Tasks;

namespace AppStructure.Tests.Editor
{
    public class VersionedAppStateRootLifecycleProbe : AppStateRootLifecycleProbe
    {
        [NonSerialized] public uint Version;
        [NonSerialized] public int DeinitializeHookCalls;

        protected override uint LifecycleVersion => Version;

        public void AdvanceLifecycle() => Version++;

        protected override Task<bool> DeinitializeElementsAsync()
        {
            DeinitializeHookCalls++;
            return base.DeinitializeElementsAsync();
        }
    }
}
