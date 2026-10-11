using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace AppStructure.Tests.Editor
{
    public class AppStateRootLifecycleRegressionTests
    {
        private readonly List<string> _trace = new();
        private GameObject _host;
        private LifecycleStateElementProbe _stateA;
        private LifecycleStateElementProbe _stateB;
        private LifecycleStaticElementProbe _staticA;
        private LifecycleStaticElementProbe _staticB;

        [SetUp]
        public void SetUp()
        {
            _trace.Clear();
            _host = new GameObject(nameof(AppStateRootLifecycleRegressionTests));
            _host.SetActive(false);
            _stateA = _host.AddComponent<LifecycleStateElementProbe>();
            _stateB = _host.AddComponent<LifecycleStateElementProbe>();
            _staticA = _host.AddComponent<LifecycleStaticElementProbe>();
            _staticB = _host.AddComponent<LifecycleStaticElementProbe>();
            _stateA.Label = "stateA";
            _stateB.Label = "stateB";
            _staticA.Label = "staticA";
            _staticB.Label = "staticB";
            _stateA.Trace = _trace;
            _stateB.Trace = _trace;
            _staticA.Trace = _trace;
            _staticB.Trace = _trace;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_host);

        [TestCase(false)]
        [TestCase(true)]
        public async Task SuccessfulLifecyclePreservesPreparationAndTeardownOrder(bool versioned)
        {
            var root = CreateRoot(versioned);
            var model = new object();
            root.PreInitialize();
            Assert.That(await root.InitializeAsync(), Is.True);
            Assert.That(await root.BindAsync(model), Is.True);
            Assert.That(await root.PostInitializeAsync(), Is.True);
            Assert.That(_stateA.LastBoundModel, Is.SameAs(model));
            Assert.That(_stateB.LastBoundModel, Is.SameAs(model));
            Assert.That(_staticA.LastBoundModel, Is.SameAs(model));
            Assert.That(_staticB.LastBoundModel, Is.SameAs(model));
            root.CancelPendingOperations();
            Assert.That(await root.DeinitializeAsync(), Is.True);
            var expected = new List<string>();
            expected.AddRange(new[] { "staticA.pre", "staticB.pre", "stateA.pre", "stateB.pre", "root.defaults" });
            expected.AddRange(new[] { "staticA.initialize", "staticB.initialize", "stateA.initialize", "stateB.initialize" });
            expected.AddRange(new[] { "staticA.bind", "staticB.bind", "stateA.bind", "stateB.bind" });
            expected.AddRange(new[] { "staticA.post", "staticB.post", "stateA.post", "stateB.post" });
            expected.AddRange(new[] { "stateA.cancel", "stateB.cancel", "staticA.cancel", "staticB.cancel" });
            expected.AddRange(new[] { "stateA.deinitialize", "stateB.deinitialize", "staticA.deinitialize", "staticB.deinitialize" });
            Assert.That(_trace, Is.EqualTo(expected));
            Assert.That(root.DefaultResetCount, Is.EqualTo(1));
            if (versioned)
                Assert.That(((VersionedAppStateRootLifecycleProbe)root).DeinitializeHookCalls, Is.EqualTo(1));

            _trace.Clear();
            Assert.That(await root.BindAsync(model), Is.False, "Cancellation retires preparation until the next PreInitialize.");
            Assert.That(_trace, Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task DefaultCancellationFailureStillDeinitializesEveryElementAndNextPreparationRecovers(bool staticFailure)
        {
            var root = CreateRoot(false);
            root.PreInitialize();
            Action fail = () => throw new InvalidOperationException("test cancellation failure");
            if (staticFailure)
                _staticA.CancelAction = fail;
            else
                _stateA.CancelAction = fail;

            ExpectFailure(staticFailure, false, "test cancellation failure");
            _trace.Clear();
            root.CancelPendingOperations();
            Assert.That(await root.DeinitializeAsync(), Is.False);
            Assert.That(_trace, Is.EqualTo(new[] { "stateA.cancel", "stateB.cancel", "staticA.cancel", "staticB.cancel", "stateA.deinitialize", "stateB.deinitialize", "staticA.deinitialize", "staticB.deinitialize" }));

            _stateA.CancelAction = null;
            _staticA.CancelAction = null;
            root.PreInitialize();
            Assert.That(await root.BindAsync(new object()), Is.True);
            Assert.That(await root.DeinitializeAsync(), Is.True, "A new preparation clears the previous cancellation failure.");
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public async Task DefaultDeinitializationFailureIsLoggedAndRemainingElementsStillRun(bool staticFailure, bool asynchronousFailure)
        {
            var root = CreateRoot(false);
            root.PreInitialize();
            Func<Task> fail = () => asynchronousFailure ? Task.FromException(new InvalidOperationException("test deinitialization failure")) : throw new InvalidOperationException("test deinitialization failure");
            if (staticFailure)
                _staticA.DeinitializeAction = fail;
            else
                _stateA.DeinitializeAction = fail;

            ExpectFailure(staticFailure, true, "test deinitialization failure");
            _trace.Clear();
            Assert.That(await root.DeinitializeAsync(), Is.False);
            Assert.That(_trace, Is.EqualTo(new[] { "stateA.deinitialize", "stateB.deinitialize", "staticA.deinitialize", "staticB.deinitialize" }));
        }

        [Test]
        public async Task DeinitializationCapturesCancellationFailureBeforeItsAwait()
        {
            var root = CreateRoot(false);
            root.PreInitialize();
            _stateA.CancelAction = () => throw new InvalidOperationException("test captured cancellation failure");
            ExpectFailure(false, false, "test captured cancellation failure");
            root.CancelPendingOperations();
            var gate = new TaskCompletionSource<bool>();
            _stateA.DeinitializeAction = () => gate.Task;
            var oldDeinitialization = root.DeinitializeAsync();
            try
            {
                Assert.That(oldDeinitialization.IsCompleted, Is.False);
                _stateA.CancelAction = null;
                _stateA.DeinitializeAction = null;
                root.PreInitialize();
                Assert.That(await root.BindAsync(new object()), Is.True);
                _trace.Clear();
                gate.SetResult(true);
                Assert.That(await oldDeinitialization, Is.False, "Resetting cancellation during the await cannot erase the captured failure.");
                Assert.That(_trace, Is.EqualTo(new[] { "stateB.deinitialize", "staticA.deinitialize", "staticB.deinitialize" }));
                Assert.That(await root.DeinitializeAsync(), Is.True);
            }
            finally
            {
                gate.TrySetResult(true);
                await oldDeinitialization;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task DerivedDeinitializationHookStopsStaleTraversalAfterAwait(bool awaitStaticElement)
        {
            var root = (VersionedAppStateRootLifecycleProbe)CreateRoot(true);
            root.PreInitialize();
            var gate = new TaskCompletionSource<bool>();
            if (awaitStaticElement)
                _staticA.DeinitializeAction = () => gate.Task;
            else
                _stateA.DeinitializeAction = () => gate.Task;

            _trace.Clear();
            var oldDeinitialization = root.DeinitializeAsync();
            try
            {
                Assert.That(oldDeinitialization.IsCompleted, Is.False);
                Assert.That(_trace, Is.EqualTo(awaitStaticElement ? new[] { "stateA.deinitialize", "stateB.deinitialize", "staticA.deinitialize" } : new[] { "stateA.deinitialize" }));
                root.AdvanceLifecycle();
                _stateA.DeinitializeAction = null;
                _staticA.DeinitializeAction = null;
                root.PreInitialize();
                var successorModel = new object();
                Assert.That(await root.BindAsync(successorModel), Is.True);
                _trace.Clear();
                gate.SetResult(true);
                Assert.That(await oldDeinitialization, Is.False);
                Assert.That(_trace, Is.Empty, "The old traversal cannot call the next state or static worker.");
                Assert.That(await root.BindAsync(successorModel), Is.True);
                _trace.Clear();
                Assert.That(await root.DeinitializeAsync(), Is.True);
                Assert.That(_trace, Is.EqualTo(new[] { "stateA.deinitialize", "stateB.deinitialize", "staticA.deinitialize", "staticB.deinitialize" }));
                Assert.That(root.DeinitializeHookCalls, Is.EqualTo(2));
            }
            finally
            {
                gate.TrySetResult(true);
                await oldDeinitialization;
            }
        }

        [TestCase("initialize", false)]
        [TestCase("initialize", true)]
        [TestCase("bind", false)]
        [TestCase("bind", true)]
        [TestCase("post", false)]
        [TestCase("post", true)]
        public async Task LatePreparationCannotContinueIntoSuccessorElementsOrReportSuccess(string phase, bool awaitStaticElement)
        {
            var root = (VersionedAppStateRootLifecycleProbe)CreateRoot(true);
            root.PreInitialize();
            var gate = new TaskCompletionSource<bool>();
            SetPreparationGate(phase, awaitStaticElement, gate.Task);
            var oldModel = new object();
            _trace.Clear();
            var oldPreparation = RunPreparationPhase(root, phase, oldModel);
            try
            {
                Assert.That(oldPreparation.IsCompleted, Is.False);
                Assert.That(_trace, Is.EqualTo(awaitStaticElement ? new[] { "staticA." + phase } : new[] { "staticA." + phase, "staticB." + phase, "stateA." + phase }));
                root.AdvanceLifecycle();
                SetPreparationGate(phase, awaitStaticElement, null);
                root.PreInitialize();
                var successorModel = new object();
                Assert.That(await root.InitializeAsync(), Is.True);
                Assert.That(await root.BindAsync(successorModel), Is.True);
                Assert.That(await root.PostInitializeAsync(), Is.True);
                _trace.Clear();
                gate.SetResult(true);
                Assert.That(await oldPreparation, Is.False);
                Assert.That(_trace, Is.Empty, "Late completion cannot call B or another group in the successor lifecycle.");
                Assert.That(_stateB.LastBoundModel, Is.SameAs(successorModel));
                Assert.That(_staticB.LastBoundModel, Is.SameAs(successorModel));
                Assert.That(await root.BindAsync(successorModel), Is.True);
                Assert.That(await root.DeinitializeAsync(), Is.True);
            }
            finally
            {
                gate.TrySetResult(true);
                await oldPreparation;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task ReentrantCancellationCannotCancelRemainingSuccessorElementsOrPoisonItsFlags(bool reenterStaticElement)
        {
            var root = (VersionedAppStateRootLifecycleProbe)CreateRoot(true);
            root.PreInitialize();
            var successorModel = new object();
            Action replaceLifecycle = () =>
            {
                _stateA.CancelAction = null;
                _staticA.CancelAction = null;
                root.AdvanceLifecycle();
                root.PreInitialize();
                Assert.That(root.BindAsync(successorModel).GetAwaiter().GetResult(), Is.True);
                Assert.That(root.PostInitializeAsync().GetAwaiter().GetResult(), Is.True);
                throw new InvalidOperationException("test retired cancellation failure");
            };
            if (reenterStaticElement)
                _staticA.CancelAction = replaceLifecycle;
            else
                _stateA.CancelAction = replaceLifecycle;

            ExpectFailure(reenterStaticElement, false, "test retired cancellation failure");
            _trace.Clear();
            root.CancelPendingOperations();
            var expected = new List<string>();
            if (reenterStaticElement)
                expected.AddRange(new[] { "stateA.cancel", "stateB.cancel", "staticA.cancel" });
            else
                expected.Add("stateA.cancel");

            expected.AddRange(new[] { "staticA.pre", "staticB.pre", "stateA.pre", "stateB.pre", "root.defaults" });
            expected.AddRange(new[] { "staticA.bind", "staticB.bind", "stateA.bind", "stateB.bind" });
            expected.AddRange(new[] { "staticA.post", "staticB.post", "stateA.post", "stateB.post" });
            Assert.That(_trace, Is.EqualTo(expected));
            Assert.That(await root.BindAsync(successorModel), Is.True, "The old cancellation cannot clear successor preparation.");
            Assert.That(await root.DeinitializeAsync(), Is.True, "The old failure cannot overwrite successor cancellation success.");
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public async Task ReentrantPreInitializationCannotResetOrPoisonSuccessor(bool reenterStaticElement, bool retiredCallbackFails)
        {
            var root = (VersionedAppStateRootLifecycleProbe)CreateRoot(true);
            var successorModel = new object();
            var successorDefaultValue = 0;
            root.DefaultResetAction = () => successorDefaultValue = -1;
            Action replaceLifecycle = () =>
            {
                _stateA.PreInitializeAction = null;
                _staticA.PreInitializeAction = null;
                root.AdvanceLifecycle();
                root.PreInitialize();
                Assert.That(root.BindAsync(successorModel).GetAwaiter().GetResult(), Is.True);
                Assert.That(root.PostInitializeAsync().GetAwaiter().GetResult(), Is.True);
                successorDefaultValue = 42;
                if (retiredCallbackFails)
                    throw new InvalidOperationException("test retired preinitialization failure");
            };
            if (reenterStaticElement)
                _staticA.PreInitializeAction = replaceLifecycle;
            else
                _stateA.PreInitializeAction = replaceLifecycle;

            if (retiredCallbackFails)
                ExpectFailure(reenterStaticElement, false, "test retired preinitialization failure");

            root.PreInitialize();
            var expected = new List<string>();
            if (reenterStaticElement)
                expected.Add("staticA.pre");
            else
                expected.AddRange(new[] { "staticA.pre", "staticB.pre", "stateA.pre" });

            expected.AddRange(new[] { "staticA.pre", "staticB.pre", "stateA.pre", "stateB.pre", "root.defaults" });
            expected.AddRange(new[] { "staticA.bind", "staticB.bind", "stateA.bind", "stateB.bind" });
            expected.AddRange(new[] { "staticA.post", "staticB.post", "stateA.post", "stateB.post" });
            Assert.That(_trace, Is.EqualTo(expected));
            Assert.That(root.DefaultResetCount, Is.EqualTo(1));
            Assert.That(successorDefaultValue, Is.EqualTo(42), "Stale PreInitialize cannot apply defaults after successor binding.");
            Assert.That(await root.BindAsync(successorModel), Is.True, "Stale failure cannot overwrite the successor preparation flag.");
            Assert.That(await root.DeinitializeAsync(), Is.True);
        }

        private AppStateRootLifecycleProbe CreateRoot(bool versioned)
        {
            AppStateRootLifecycleProbe root;
            if (versioned)
                root = _host.AddComponent<VersionedAppStateRootLifecycleProbe>();
            else
                root = _host.AddComponent<AppStateRootLifecycleProbe>();

            root.Configure(_trace, new[] { _stateA, _stateB }, new[] { _staticA, _staticB });
            return root;
        }

        private void ExpectFailure(bool staticElement, bool asynchronous, string message)
        {
            var elementType = staticElement ? "GeneralView" : "StateViewElement";
            var operation = asynchronous ? "async apply" : "apply";
            LogAssert.Expect(LogType.Error, $"Cannot {operation} processAction for {elementType}");
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: " + Regex.Escape(message)));
        }

        private void SetPreparationGate(string phase, bool staticElement, Task gate)
        {
            if (staticElement)
            {
                switch (phase)
                {
                    case "initialize": _staticA.InitializeAction = gate == null ? null : () => gate; break;
                    case "bind": _staticA.BindAction = gate == null ? null : _ => gate; break;
                    case "post": _staticA.PostInitializeAction = gate == null ? null : () => gate; break;
                }
            }
            else
            {
                switch (phase)
                {
                    case "initialize": _stateA.InitializeAction = gate == null ? null : () => gate; break;
                    case "bind": _stateA.BindAction = gate == null ? null : _ => gate; break;
                    case "post": _stateA.PostInitializeAction = gate == null ? null : () => gate; break;
                }
            }
        }

        private Task<bool> RunPreparationPhase(AppStateRootLifecycleProbe root, string phase, object model)
        {
            switch (phase)
            {
                case "initialize": return root.InitializeAsync();
                case "bind": return root.BindAsync(model);
                default: return root.PostInitializeAsync();
            }
        }
    }
}
