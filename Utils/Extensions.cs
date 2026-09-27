using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AppStructure.BaseElements;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AppStructure.Utils
{
    public static class Extensions
    {
        public static bool ProcessCollectionErrorHandle<T>(this IEnumerable<T> collection, Action<T> processAction, Func<T, string> catchMessage) where T : Object
        {
            if (collection == null)
                return true;

            var succeeded = true;
            
            foreach (var element in collection.Where(s => s != null))
            {
                try
                {
                    processAction.Invoke(element);
                }
                catch (Exception e)
                {
                    succeeded = false;
                    Debug.LogError(catchMessage(element));
                    Debug.LogException(e, element);
                }
            }

            return succeeded;
        }
        
        public static async Task<bool> ProcessCollectionErrorHandleAsync<T>(this IEnumerable<T> collection, Func<T, Task> processAction, Func<T, string> catchMessage) where T : Object
        {
            if (collection == null)
                return true;

            var succeeded = true;
            
            foreach (var element in collection.Where(s => s != null))
            {
                try
                {
                    await processAction.Invoke(element);
                }
                catch (Exception e)
                {
                    succeeded = false;
                    Debug.LogError(catchMessage(element));
                    Debug.LogException(e, element);
                }
            }

            return succeeded;
        }

        public static async Task<bool> ProcessCollectionErrorHandleAsync<T>(this IEnumerable<T> collection, Func<T, Task<bool>> processAction, Func<T, string> catchMessage) where T : Object
        {
            if (collection == null)
                return true;

            var succeeded = true;
            foreach (var element in collection.Where(s => s != null))
            {
                try
                {
                    if (await processAction.Invoke(element))
                        continue;

                    succeeded = false;
                    Debug.LogError(catchMessage(element), element);
                }
                catch (Exception error)
                {
                    succeeded = false;
                    Debug.LogError(catchMessage(element), element);
                    Debug.LogException(error, element);
                }
            }

            return succeeded;
        }

        public static Task<bool> ProcessAppStateViewsAsync<TState, TAppModel>(this IEnumerable<AppStateRoot<TState, TAppModel>> appStateViews, Func<AppStateRoot<TState, TAppModel>, Task<bool>> processAction)
        {
            return appStateViews.ProcessCollectionErrorHandleAsync(processAction, element => "App state root preparation failed.");
        }

        public static bool ProcessAppStateViews<TState, TAppModel>(this IEnumerable<AppStateRoot<TState, TAppModel>> appStateViews, Action<AppStateRoot<TState, TAppModel>> processAction)
        {
            return appStateViews.ProcessCollectionErrorHandle(processAction, e => $"Cannot apply {nameof(processAction)} for AppStateView");
        }
        
        public static async Task<bool> ProcessAppStateViewsAsync<TState, TAppModel>(this IEnumerable<AppStateRoot<TState, TAppModel>> appStateViews, Func<AppStateRoot<TState, TAppModel>, Task> processAction)
        {
            return await appStateViews.ProcessCollectionErrorHandleAsync(processAction, e => $"Cannot async apply {nameof(processAction)} for AppStateView");
        }
        
        public static bool ProcessStateViewElements<TState, TAppModel>(this IEnumerable<StateViewElement<TState, TAppModel>> appStateViews, Action<StateViewElement<TState, TAppModel>> processAction)
        {
            return appStateViews.ProcessCollectionErrorHandle(processAction, e => $"Cannot apply {nameof(processAction)} for StateViewElement");
        }
        
        public static async Task<bool> ProcessStateViewElements<TState, TAppModel>(this IEnumerable<StateViewElement<TState, TAppModel>> appStateViews, Func<StateViewElement<TState, TAppModel>, Task> processAction)
        {
            return await appStateViews.ProcessCollectionErrorHandleAsync(processAction, e => $"Cannot async apply {nameof(processAction)} for StateViewElement");
        }
        
        public static bool ProcessStaticStateViews<TState, TAppModel>(this IEnumerable<StaticStateViewElement<TState, TAppModel>> appStateViews, Action<StaticStateViewElement<TState, TAppModel>> processAction)
        {
            return appStateViews.ProcessCollectionErrorHandle(processAction, e => $"Cannot apply {nameof(processAction)} for StaticStateViewElement");
        }
        
        public static async Task<bool> ProcessStaticStateViewsAsync<TState, TAppModel>(this IEnumerable<StaticStateViewElement<TState, TAppModel>> appStateViews, Func<StaticStateViewElement<TState, TAppModel>, Task> processAction)
        {
            return await appStateViews.ProcessCollectionErrorHandleAsync(processAction, e => $"Cannot async apply {nameof(processAction)} for StaticStateViewElement");
        }
        
        public static bool ProcessStaticViewElements<TAppModel>(this IEnumerable<StaticViewElement<TAppModel>> appStateViews, Action<StaticViewElement<TAppModel>> processAction)
        {
            return appStateViews.ProcessCollectionErrorHandle(processAction, e => $"Cannot apply {nameof(processAction)} for GeneralView");
        }
        
        public static async Task<bool> ProcessStaticViewElementsAsync<TAppModel>(this IEnumerable<StaticViewElement<TAppModel>> appStateViews, Func<StaticViewElement<TAppModel>, Task> processAction)
        {
            return await appStateViews.ProcessCollectionErrorHandleAsync(processAction, e => $"Cannot async apply {nameof(processAction)} for GeneralView");
        }
    }
}