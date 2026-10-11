using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppStructure.BaseElements;
using AppStructure.Utils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AppStructure
{
    public abstract class AppStateRoot<TState, TAppModel> : AppPartRoot<TAppModel>
    {
        [SerializeField] protected List<StateViewElement<TState, TAppModel>> _stateElements;
        [SerializeField] protected List<StaticStateViewElement<TState, TAppModel>> _staticElements;

        private bool _preInitializationSucceeded;
        private bool _cancellationSucceeded = true;

        public bool IsActive { get; protected set; }
        protected virtual uint LifecycleVersion => 0;

        public override void PreInitialize()
        {
            var lifecycleVersion = LifecycleVersion;
            var succeeded = true;
            _preInitializationSucceeded = true;
            _cancellationSucceeded = true;
            succeeded &= _staticElements.ProcessStaticViewElements(element => InvokeIfLifecycleCurrent(lifecycleVersion, element.PreInitialize));
            if (lifecycleVersion != LifecycleVersion)
                return;

            _preInitializationSucceeded = succeeded;
            succeeded &= _stateElements.ProcessStateViewElements(element => InvokeIfLifecycleCurrent(lifecycleVersion, element.PreInitialize));
            if (lifecycleVersion != LifecycleVersion)
                return;

            _preInitializationSucceeded = succeeded;
            SetDefaultValues();
        }

        public override async Task<bool> InitializeAsync()
        {
            var lifecycleVersion = LifecycleVersion;
            if (!_preInitializationSucceeded)
                return false;

            var succeeded = true;
            succeeded &= await _staticElements.ProcessStaticViewElementsAsync(element => lifecycleVersion == LifecycleVersion ? element.InitializeAsync() : Task.CompletedTask);
            if (lifecycleVersion != LifecycleVersion)
                return false;

            succeeded &= await _stateElements.ProcessStateViewElements(element => lifecycleVersion == LifecycleVersion ? element.InitializeAsync() : Task.CompletedTask);
            return succeeded && lifecycleVersion == LifecycleVersion;
        }

        public override async Task<bool> BindAsync(TAppModel appModel)
        {
            var lifecycleVersion = LifecycleVersion;
            if (!_preInitializationSucceeded)
                return false;

            var succeeded = true;
            succeeded &= await _staticElements.ProcessStaticViewElementsAsync(element => lifecycleVersion == LifecycleVersion ? element.BindAsync(appModel) : Task.CompletedTask);
            if (lifecycleVersion != LifecycleVersion)
                return false;

            succeeded &= await _stateElements.ProcessStateViewElements(element => lifecycleVersion == LifecycleVersion ? element.BindAsync(appModel) : Task.CompletedTask);
            return succeeded && lifecycleVersion == LifecycleVersion;
        }

        public override async Task<bool> PostInitializeAsync()
        {
            var lifecycleVersion = LifecycleVersion;
            if (!_preInitializationSucceeded)
                return false;

            var succeeded = true;
            succeeded &= await _staticElements.ProcessStaticViewElementsAsync(element => lifecycleVersion == LifecycleVersion ? element.PostInitializeAsync() : Task.CompletedTask);
            if (lifecycleVersion != LifecycleVersion)
                return false;

            succeeded &= await _stateElements.ProcessStateViewElements(element => lifecycleVersion == LifecycleVersion ? element.PostInitializeAsync() : Task.CompletedTask);
            return succeeded && lifecycleVersion == LifecycleVersion;
        }

        public override void CancelPendingOperations()
        {
            var lifecycleVersion = LifecycleVersion;
            var succeeded = _cancellationSucceeded;
            _preInitializationSucceeded = false;
            succeeded &= _stateElements.ProcessStateViewElements(element => InvokeIfLifecycleCurrent(lifecycleVersion, element.CancelPendingOperations));
            if (lifecycleVersion != LifecycleVersion)
                return;

            _cancellationSucceeded = succeeded;
            succeeded &= _staticElements.ProcessStaticViewElements(element => InvokeIfLifecycleCurrent(lifecycleVersion, element.CancelPendingOperations));
            if (lifecycleVersion != LifecycleVersion)
                return;

            _cancellationSucceeded = succeeded;
        }

        public override async Task<bool> DeinitializeAsync()
        {
            var lifecycleVersion = LifecycleVersion;
            var succeeded = _cancellationSucceeded;
            succeeded &= await DeinitializeElementsAsync();
            return succeeded && lifecycleVersion == LifecycleVersion;
        }

        protected virtual async Task<bool> DeinitializeElementsAsync()
        {
            var lifecycleVersion = LifecycleVersion;
            var succeeded = true;
            succeeded &= await _stateElements.ProcessStateViewElements(element => lifecycleVersion == LifecycleVersion ? element.DeinitializeAsync() : Task.CompletedTask);
            if (lifecycleVersion != LifecycleVersion)
                return false;

            succeeded &= await _staticElements.ProcessStaticViewElementsAsync(element => lifecycleVersion == LifecycleVersion ? element.DeinitializeAsync() : Task.CompletedTask);
            return succeeded && lifecycleVersion == LifecycleVersion;
        }

        private void InvokeIfLifecycleCurrent(uint lifecycleVersion, Action action)
        {
            if (lifecycleVersion == LifecycleVersion)
                action();
        }

        public virtual void EnableOnTransfer(TransferInfo<TState> transferInfo)
        {
            _staticElements.ProcessStaticStateViews(s => s.Enable(transferInfo));
            _stateElements.ProcessStateViewElements(s => s.EnableElement(transferInfo));
        }

        public virtual void DisableOnTransfer(TransferInfo<TState> transferInfo)
        {
            _staticElements.ProcessStaticStateViews(s => s.Disable(transferInfo));
            _stateElements.ProcessStateViewElements(s => s.DisableElement(transferInfo));
        }

        protected virtual void StartDisable(TransferInfo<TState> transferInfo)
        {
            IsActive = false;
            _stateElements.ProcessStateViewElements(s => s.OnStartScreenDisable(transferInfo));
        }
        
        protected virtual void StartEnable(TransferInfo<TState> transferInfo)
        {
            gameObject.SetActive(true);
            IsActive = true;

            _stateElements.ProcessStateViewElements(s => s.OnStartStateEnable(transferInfo));
        }

        protected virtual void DisableCompletely(TransferInfo<TState> transferInfo)
        {
            SetDefaultValues();
            if (_stateElements == null) 
                return;
            
            _stateElements.ProcessStateViewElements(s => s.OnCompletelyDisable(transferInfo));
        }

        protected abstract void SetDefaultValues();
        
        protected IEnumerable<MonoBehaviour> GetAllElementsBehaviours()
        {
            return _staticElements.Select(e => (MonoBehaviour) e).Concat(_stateElements.Select(e => (MonoBehaviour) e));
        }
    }
}
