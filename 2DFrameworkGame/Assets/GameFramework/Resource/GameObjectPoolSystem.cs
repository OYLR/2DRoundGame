using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;
using System.Threading.Tasks;

namespace GameFramework.Resource
{
    public interface IGameObjectPoolSystem : ISystem
    {
        public GameObject GetGameObject(string key, bool isFromPool);

        public Task<GameObject> GetGameObjectAsync(string key, bool isFromPool);

        public void ReleaseGameObject(GameObject go);
    }

    public class GameObjectPoolSystem : AbstractSystem, IGameObjectPoolSystem
    {
        private const int MAX_POOL_SIZE = 100;
        private Dictionary<string, Queue<GameObject>> _gameObjectPool;
        private int _curPoolSize;
        private LinkedList<string> _lruList;
        private Dictionary<string, LinkedListNode<string>> _lruNodeDic;

        protected override void OnInit()
        {
            _gameObjectPool = new Dictionary<string, Queue<GameObject>>();
            _curPoolSize = 0;
            _lruList = new LinkedList<string>();
            _lruNodeDic = new Dictionary<string, LinkedListNode<string>>();
            this.RegisterEvent<DestroyGameObjectEvent>(_OnDestroyGameObjectEvent);
        }

        protected override void OnDeinit()
        {
            // 取消注册事件
            this.UnRegisterEvent<DestroyGameObjectEvent>(_OnDestroyGameObjectEvent);
            
            // 清理对象池中的所有 GameObject
            if (_gameObjectPool != null)
            {
                foreach (var queue in _gameObjectPool.Values)
                {
                    while (queue.Count > 0)
                    {
                        var go = queue.Dequeue();
                        if (go != null)
                        {
                            Object.Destroy(go);
                        }
                    }
                }
                _gameObjectPool.Clear();
            }
            
            // 清理 LRU 相关数据结构
            _lruList?.Clear();
            _lruNodeDic?.Clear();
            _curPoolSize = 0;
            
            Debug.Log("GameObjectPoolSystem: 已卸载。");
        }

        public GameObject GetGameObject(string key, bool isFromPool)
        {
            GameObject go;
            if (!isFromPool)
            {
                go = _InstantiateGameObject(key, false);
                return go;
            }
            if (!_gameObjectPool.TryGetValue(key, out var queue))
            {
                queue = new Queue<GameObject>();
                _gameObjectPool.Add(key, queue);
            }
            if (queue.Count == 0)
            {
                go = _InstantiateGameObject(key, true);
            }
            else
            {
                go = queue.Dequeue();
                _curPoolSize--;
                if (go.TryGetComponent<IPoolableGameObject>(out var poolableGameObject))
                {
                    poolableGameObject.Reset();
                }
                else
                {
                    Debug.LogError("Cannot Find IPoolableGameObject when GetGameObjectFromPool: " + key);
                }
            }
            if (_lruNodeDic.TryGetValue(key, out var node))
            {
                _lruList.Remove(node);
                _lruList.AddFirst(node);
            }
            else
            {
                node = new LinkedListNode<string>(key);
                _lruList.AddFirst(node);
                _lruNodeDic.Add(key, node);
            }
            return go;
        }

        public async Task<GameObject> GetGameObjectAsync(string key, bool isFromPool)
        {
            GameObject go;
            if (!isFromPool)
            {
                go = await _InstantiateGameObjectAsync(key, false);
                return go;
            }
            if (!_gameObjectPool.TryGetValue(key, out var queue))
            {
                queue = new Queue<GameObject>();
                _gameObjectPool.Add(key, queue);
            }
            if (queue.Count == 0)
            {
                go = await _InstantiateGameObjectAsync(key, true);
            }
            else
            {
                go = queue.Dequeue();
                _curPoolSize--;
                if (go.TryGetComponent<IPoolableGameObject>(out var poolableGameObject))
                {
                    poolableGameObject.Reset();
                }
                else
                {
                    Debug.LogError("Cannot Find IPoolableGameObject when GetGameObjectFromPool: " + key);
                }
            }
            if (_lruNodeDic.TryGetValue(key, out var node))
            {
                _lruList.Remove(node);
                _lruList.AddFirst(node);
            }
            else
            {
                node = new LinkedListNode<string>(key);
                _lruList.AddFirst(node);
                _lruNodeDic.Add(key, node);
            }
            return go;
        }

        public void ReleaseGameObject(GameObject go)
        {
            go.SetActive(false);
            go.transform.SetParent(null);
            if (!go.TryGetComponent<ILoadedPrefabController>(out var controller))
            {
                Debug.LogError("GameObjectPool: Cannot Find ILoadedPrefabController when Destroy");
                return;
            }
            if (controller.IsFromPool)
            {
                if (!_gameObjectPool.TryGetValue(controller.Key, out var queue))
                {
                    queue = new Queue<GameObject>();
                    _gameObjectPool.Add(controller.Key, queue);
                    var node = new LinkedListNode<string>(controller.Key);
                    _lruNodeDic.Add(controller.Key, node);
                    _lruList.AddLast(node);
                }
                queue.Enqueue(go);
                _curPoolSize++;
                while (_curPoolSize > MAX_POOL_SIZE)
                {
                    var lastNode = _lruList.Last;
                    var key = lastNode.Value;
                    if (!_gameObjectPool.TryGetValue(key, out var lastQueue))
                    {
                        Debug.LogError("GameObjectPool: Cannot Find Queue when Destroy Excessive GameObject");
                        return;
                    }
                    if (lastQueue.Count == 0)
                    {
                        _DeletePath(key);
                        continue;
                    }
                    var lastGo = lastQueue.Dequeue();
                    GameObject.Destroy(lastGo);
                    _curPoolSize--;
                    if (lastQueue.Count == 0)
                    {
                        _DeletePath(key);
                    }
                }
            }
            else
            {
                GameObject.Destroy(go);
            }
        }

        private void _DeletePath(string key)
        {
            _gameObjectPool.Remove(key);
            var node = _lruNodeDic.GetValueOrDefault(key);
            _lruNodeDic.Remove(key);
            _lruList.Remove(node);
        }

        private GameObject _InstantiateGameObject(string key, bool fromPool)
        {
            IResourceSystem resourceSystem = this.GetSystem<IResourceSystem>();
            var prefab = resourceSystem.Load<GameObject>(key);
            if (prefab != null)
            {
                var go = Object.Instantiate(prefab, null);
                if (!go.TryGetComponent<ILoadedPrefabController>(out var controller))
                {
                    controller = go.AddComponent<LoadedPrefabController>();
                }
                if (fromPool && !go.TryGetComponent<IPoolableGameObject>(out var poolableGameObject))
                {
                    go.AddComponent<BasicPoolableGameObject>();
                }
                controller.SetParam(key, fromPool);
                return go;
            }
            else
            {
                return null;
            }
        }

        private async Task<GameObject> _InstantiateGameObjectAsync(string key, bool fromPool)
        {
            IResourceSystem resourceSystem = this.GetSystem<IResourceSystem>();
            var prefab = await resourceSystem.LoadAsync<GameObject>(key);
            if (prefab != null)
            {
                var go = Object.Instantiate(prefab, null);
                if (!go.TryGetComponent<ILoadedPrefabController>(out var controller))
                {
                    controller = go.AddComponent<LoadedPrefabController>();
                }
                if (fromPool && !go.TryGetComponent<IPoolableGameObject>(out var poolableGameObject))
                {
                    go.AddComponent<BasicPoolableGameObject>();
                }
                controller.SetParam(key, fromPool);
                return go;
            }
            else
            {
                return null;
            }
        }

        private void _OnDestroyGameObjectEvent(DestroyGameObjectEvent eventParam)
        {
            if (!eventParam.gameObject.TryGetComponent<ILoadedPrefabController>(out var controller))
            {
                Debug.LogError("Cannot Find ILoadedPrefabController when Destroy GameObject");
            }
            IResourceSystem resourceSystem = this.GetSystem<IResourceSystem>();
            resourceSystem.Release(controller.Key);
        }
    }
}