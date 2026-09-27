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

        public override void PreInitialize()
        {
            _preInitializationSucceeded = true;
            _cancellationSucceeded = true;
            _preInitializationSucceeded &= _staticElements.ProcessStaticViewElements(element => element.PreInitialize());
            _preInitializationSucceeded &= _stateElements.ProcessStateViewElements(element => element.PreInitialize());
            SetDefaultValues();
        }

        public override async Task<bool> InitializeAsync()
        {
            if (!_preInitializationSucceeded)
                return false;

            var succeeded = true;
            succeeded &= await _staticElements.ProcessStaticViewElementsAsync(element => element.InitializeAsync());
            succeeded &= await _stateElements.ProcessStateViewElements(element => element.InitializeAsync());
            return succeeded;
        }

        public override async Task<bool> BindAsync(TAppModel appModel)
        {
            if (!_preInitializationSucceeded)
                return false;

            var succeeded = true;
            succeeded &= await _staticElements.ProcessStaticViewElementsAsync(element => element.BindAsync(appModel));
            succeeded &= await _stateElements.ProcessStateViewElements(element => element.BindAsync(appModel));
            return succeeded;
        }

        public override async Task<bool> PostInitializeAsync()
        {
            if (!_preInitializationSucceeded)
                return false;

            var succeeded = true;
            succeeded &= await _staticElements.ProcessStaticViewElementsAsync(element => element.PostInitializeAsync());
            succeeded &= await _stateElements.ProcessStateViewElements(element => element.PostInitializeAsync());
            return succeeded;
        }

        public override void CancelPendingOperations()
        {
            _preInitializationSucceeded = false;
            _cancellationSucceeded &= _stateElements.ProcessStateViewElements(element => element.CancelPendingOperations());
            _cancellationSucceeded &= _staticElements.ProcessStaticViewElements(element => element.CancelPendingOperations());
        }

        public override async Task<bool> DeinitializeAsync()
        {
            var succeeded = _cancellationSucceeded;
            succeeded &= await _stateElements.ProcessStateViewElements(element => element.DeinitializeAsync());
            succeeded &= await _staticElements.ProcessStaticViewElementsAsync(element => element.DeinitializeAsync());
            return succeeded;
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
