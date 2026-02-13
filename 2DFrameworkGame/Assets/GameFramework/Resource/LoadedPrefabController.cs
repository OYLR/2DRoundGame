using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;

namespace GameFramework.Resource
{
    public interface IPoolableGameObject : IController
    {
        public void Reset();
    }

    public class BasicPoolableGameObject : MonoBehaviour, IPoolableGameObject
    {
        public void Reset()
        {

        }

        public IArchitecture GetArchitecture()
        {
            return Framework.Interface;
        }
    }

    public interface ILoadedPrefabController : IController
    {
        public string Key
        {
            get;
        }

        public bool IsFromPool
        {
            get;
        }

        public void SetParam(string key, bool isFromPool);
    }

    public class LoadedPrefabController : MonoBehaviour, ILoadedPrefabController
    {
        public string Key
        {
            get;
            private set;
        }
        public bool IsFromPool
        {
            get; private set;
        }

        public IArchitecture GetArchitecture()
        {
            return Framework.Interface;
        }

        public void SetParam(string key, bool isFromPool)
        {
            Key = key;
            IsFromPool = isFromPool;
        }

        private void OnDestroy()
        {
            this.SendCommand(new DestroyGameObjectCommond(gameObject));
        }
    }

    public class DestroyGameObjectCommond : AbstractCommand
    {
        private readonly GameObject _obj;

        public DestroyGameObjectCommond(GameObject obj)
        {
            _obj = obj;
        }

        protected override void OnExecute()
        {
            this.SendEvent(new DestroyGameObjectEvent() { gameObject = _obj });
        }
    }

    public struct DestroyGameObjectEvent
    {
        public GameObject gameObject;
    }
}