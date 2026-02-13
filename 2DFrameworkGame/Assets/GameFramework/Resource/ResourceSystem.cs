using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using System;
using GameFramework.Util;

namespace GameFramework.Resource
{
    public interface IResourceSystem : ISystem
    {
        public T Load<T>(string key) where T : UnityEngine.Object;

        public Task<T> LoadAsync<T>(string key) where T : UnityEngine.Object;

        public void Release(string key);

        public void UnloadUnusedAssets(bool gcCollect = false);
    }

    public class ResourceSystem : AbstractSystem, IResourceSystem
    {
        private const int UNLOAD_UNUSED_ASSETS_THRESHOLD = 10;

        private Dictionary<string, ResourceInfo> _resources;
        private Dictionary<string, ResourceLoadInfo> _resourcesLoad;

        private int _unloadUnusedAssetsRequestCount;

        protected override void OnInit()
        {
            _resources = new Dictionary<string, ResourceInfo>();
            _resourcesLoad = new Dictionary<string, ResourceLoadInfo>();
            _unloadUnusedAssetsRequestCount = 0;
            TextAsset resources = Resources.Load<TextAsset>("Resources");
            if (resources == null)
            {
                Debug.LogError("ResourceSystem cannot find Resources.txt!");
                return;
            }
            string[] contents = resources.text.Split('\n');
            for (int i = 0; i < contents.Length; i++)
            {
                string content = contents[i];
                content = content.Replace("\r", "");
                if (content.IsNullOrEmpty())
                {
                    continue;
                }
                string[] temp = content.Split('\t');
                if (temp.Length != 3)
                {
                    Debug.LogError("Resources.txt content error: " + contents[i]);
                    continue;
                }
                ResourceInfo info = new ResourceInfo(temp[0], temp[1], temp[2]);
                if (_resources.ContainsKey(info.Key))
                {
                    Debug.LogError($"Resources.txt has duplicated key: {info.Key}");
                    continue;
                }
                _resources.Add(info.Key, info);
            }
        }

        protected override void OnDeinit()
        {
            // 清理所有已加载的资源引用
            _resourcesLoad?.Clear();
            _resources?.Clear();
            
            _unloadUnusedAssetsRequestCount = 0;
            
            // 卸载未使用的资源
            Resources.UnloadUnusedAssets();
            
            Debug.Log("ResourceSystem: 已卸载。");
        }

        public T Load<T>(string key) where T : UnityEngine.Object
        {
            T obj;
            obj = _CheckCacheObject<T>(key);
            if (obj != null)
            {
                return obj;
            }
            obj = _LoadResource<T>(key);
            if (obj == null)
            {
                Debug.LogError("Cannot Load Resource: " + key);
                return null;
            }
            CreateCacheObject(key, obj);
            return obj;
        }

        public async Task<T> LoadAsync<T>(string key) where T : UnityEngine.Object
        {
            T obj;
            obj = _CheckCacheObject<T>(key);
            if (obj != null)
            {
                return obj;
            }
            obj = await _LoadResourceAsync<T>(key);
            if (obj == null)
            {
                Debug.LogError("Cannot load resource: " + key);
                return null;
            }
            CreateCacheObject(key, obj);
            return obj;
        }

        public void Release(string key)
        {
            if (!_resourcesLoad.TryGetValue(key, out var loadInfo))
            {
                Debug.LogError(string.Format("Cannot find {0} when release", key));
                return;
            }
            if (loadInfo.refCount <= 0)
            {
                Debug.LogError(string.Format("RefCount is less than 0 when release {0}", key));
            }
            loadInfo.refCount--;
            if (loadInfo.refCount <= 0)
            {
                loadInfo.resource = null;
                _resourcesLoad.Remove(key);
                _RequestUnloadUnusedAssets();
            }
        }

        public void UnloadUnusedAssets(bool gcCollect = false)
        {
            Resources.UnloadUnusedAssets();
            if (gcCollect)
            {
                GC.Collect();
            }
            _unloadUnusedAssetsRequestCount = 0;
        }

        private T _LoadResource<T>(string key) where T : UnityEngine.Object
        {
            if (!_resources.TryGetValue(key, out var info))
            {
                return null;
            }
            return Resources.Load<T>(info.path + info.fileName);
        }

        private T _CheckCacheObject<T>(string key) where T : UnityEngine.Object
        {
            if (!_resourcesLoad.TryGetValue(key, out var loadInfo))
            {
                return null;
            }

            if (loadInfo.resource == null)
            {
                _resourcesLoad.Remove(key);
                return null;
            }

            loadInfo.refCount++;
            return loadInfo.resource as T;
        }

        private void CreateCacheObject(string key, UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (_resourcesLoad.TryGetValue(key, out var loadInfo))
            {
                loadInfo.resource = obj;
                loadInfo.refCount = Math.Max(loadInfo.refCount, 1);
                return;
            }

            _resourcesLoad.Add(key, new ResourceLoadInfo(obj, 1));
        }

        private void _RequestUnloadUnusedAssets()
        {
            _unloadUnusedAssetsRequestCount++;
            if (_unloadUnusedAssetsRequestCount >= UNLOAD_UNUSED_ASSETS_THRESHOLD)
            {
                Resources.UnloadUnusedAssets();
                _unloadUnusedAssetsRequestCount = 0;
            }
        }

        private async Task<T> _LoadResourceAsync<T>(string key) where T : UnityEngine.Object
        {
            if (!_resources.TryGetValue(key, out var info))
            {
                return null;
            }
            var obj = await Resources.LoadAsync<T>(info.path + info.fileName);
            return obj as T;
        }

        private class ResourceInfo
        {
            public string fileName;
            public string ext;
            public string path;
            public string Key
            {
                get; private set;
            }

            public ResourceInfo(string fileName, string ext, string path)
            {
                this.fileName = fileName;
                this.ext = ext;
                this.path = path;
                Key = fileName + ext;
            }
        }

        private class ResourceLoadInfo
        {
            public UnityEngine.Object resource;
            public int refCount;

            public ResourceLoadInfo(UnityEngine.Object resource, int refCount)
            {
                this.resource = resource;
                this.refCount = refCount;
            }
        }
    }

    public class ResourceRequestLoader : INotifyCompletion, IClassObjectPool
    {
        public static ClassObjectPool<ResourceRequestLoader> pool = new ClassObjectPool<ResourceRequestLoader>();

        public bool IsCompleted
        {
            get
            {
                if (_request == null)
                {
                    return false;
                }
                else
                {
                    return _request.isDone;
                }
            }
        }
        private ResourceRequest _request;

        public void BindRequest(ResourceRequest request)
        {
            _request = request;
        }

        public void OnCompleted(Action continuation)
        {
            continuation();
        }

        public UnityEngine.Object GetResult()
        {
            var res = _request.asset;
            pool.Release(this);
            return res;
        }

        public void Release()
        {
            _request = null;
        }
    }

    public static class AsyncOperationExtension
    {
        public static ResourceRequestLoader GetAwaiter(this ResourceRequest request)
        {
            var requestLoader = ResourceRequestLoader.pool.New();
            requestLoader.BindRequest(request);
            return requestLoader;
        }
    }
}