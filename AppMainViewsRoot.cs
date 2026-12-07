using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AppStructure.BaseElements;
using AppStructure.Utils;
using AYellowpaper.SerializedCollections;
using UnityEngine;

namespace AppStructure
{
    public abstract class AppMainViewsRoot<TState, TAppModel> : AppPartRoot<TAppModel>
    {
        private const string STATE_PREFIX = "-s-";

        [SerializedDictionary("State", "View")]
        [SerializeField] private SerializedDictionary<TState, AppStateRoot<TState, TAppModel>> _stateViews;
        [SerializeField] private List<StaticStateViewElement<TState, TAppModel>> _staticStateViewElements;
        [SerializeField] private List<StaticViewElement<TAppModel>> _staticViewElements;

        private bool _preInitializationSucceeded;
        private bool _cancellationSucceeded = true;

        public IEnumerable<TState> States => _stateViews.Keys;

        public IEnumerable<TElement> GetStaticViewElements<TElement>() where TElement : StaticViewElement<TAppModel>
        {
            if (_staticViewElements == null)
                yield break;

            foreach (var element in _staticViewElements)
            {
                if (element != null && element is TElement typedElement)
                    yield return typedElement;
            }
        }
        
        public override void PreInitialize()
        {
            _preInitializationSucceeded = true;
            _cancellationSucceeded = true;
            _preInitializationSucceeded &= _stateViews.Values.ProcessAppStateViews(element => element.PreInitialize());
            _preInitializationSucceeded &= _staticStateViewElements.ProcessStaticStateViews(element => element.PreInitialize());
            _preInitializationSucceeded &= _staticViewElements.ProcessStaticViewElements(element => element.PreInitialize());
        }

        public override async Task<bool> InitializeAsync()
        {
            if (!_preInitializationSucceeded)
                return false;

            var succeeded = true;
            succeeded &= await _stateViews.Values.ProcessAppStateViewsAsync(element => element.InitializeAsync());
            succeeded &= await _staticStateViewElements.ProcessStaticStateViewsAsync(element => element.InitializeAsync());
            succeeded &= await _staticViewElements.ProcessStaticViewElementsAsync(element => element.InitializeAsync());
            return succeeded;
        }

        public override async Task<bool> BindAsync(TAppModel appModel)
        {
            if (!_preInitializationSucceeded)
                return false;

            var succeeded = true;
            succeeded &= await _stateViews.Values.ProcessAppStateViewsAsync(element => element.BindAsync(appModel));
            succeeded &= await _staticStateViewElements.ProcessStaticStateViewsAsync(element => element.BindAsync(appModel));
            succeeded &= await _staticViewElements.ProcessStaticViewElementsAsync(element => element.BindAsync(appModel));
            return succeeded;
        }

        public override async Task<bool> PostInitializeAsync()
        {
            if (!_preInitializationSucceeded)
                return false;

            var succeeded = true;
            succeeded &= await _stateViews.Values.ProcessAppStateViewsAsync(element => element.PostInitializeAsync());
            succeeded &= await _staticStateViewElements.ProcessStaticStateViewsAsync(element => element.PostInitializeAsync());
            succeeded &= await _staticViewElements.ProcessStaticViewElementsAsync(element => element.PostInitializeAsync());
            return succeeded;
        }

        public override void CancelPendingOperations()
        {
            _preInitializationSucceeded = false;
            _cancellationSucceeded &= _staticViewElements.ProcessStaticViewElements(element => element.CancelPendingOperations());
            _cancellationSucceeded &= _staticStateViewElements.ProcessStaticStateViews(element => element.CancelPendingOperations());
            _cancellationSucceeded &= _stateViews.Values.ProcessAppStateViews(element => element.CancelPendingOperations());
        }

        public override async Task<bool> DeinitializeAsync()
        {
            var succeeded = _cancellationSucceeded;
            succeeded &= await _staticViewElements.ProcessStaticViewElementsAsync(element => element.DeinitializeAsync());
            succeeded &= await _staticStateViewElements.ProcessStaticStateViewsAsync(element => element.DeinitializeAsync());
            succeeded &= await _stateViews.Values.ProcessAppStateViewsAsync(element => element.DeinitializeAsync());
            return succeeded;
        }

        public bool ApplyTransfer(TransferInfo<TState> transferInfo)
        {
            if (transferInfo.IsNone) return false;

            try
            {
                if (_stateViews.TryGetValue(transferInfo.From, out var stateView))
                    FromStateViewTransferHandle(transferInfo, stateView);

                if (_stateViews.TryGetValue(transferInfo.To, out stateView))
                    ToStateViewTransferHandle(transferInfo, stateView);
                
                foreach (var element in _staticStateViewElements)
                {
                    try
                    {
                        element.StaticTransfer(transferInfo);
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Cannot apply transfer {transferInfo}");
                Debug.LogException(e);
                return false;
            }

            return true;
        }

        private void OnValidate()
        {
            foreach (var (key, stateView) in _stateViews)
            {
                if (stateView != null) 
                    stateView.name = $"{STATE_PREFIX}{key}";
            }
        }

        private static void ToStateViewTransferHandle(TransferInfo<TState> transferInfo, AppStateRoot<TState, TAppModel> appStateRoot) => appStateRoot.EnableOnTransfer(transferInfo);
        private static void FromStateViewTransferHandle(TransferInfo<TState> transferInfo, AppStateRoot<TState, TAppModel> appStateRoot) => appStateRoot.DisableOnTransfer(transferInfo);
    }
}
