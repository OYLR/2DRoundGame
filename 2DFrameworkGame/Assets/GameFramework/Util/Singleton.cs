using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;

namespace GameFramework.Util
{
    public class SingletonBase : MonoBehaviour
    {
        public bool IsInit
        {
            get;
            private set;
        }

        public virtual void Init()
        {
            IsInit = true;
        }
    }

    public class GlobalSingleton<T> : SingletonBase where T : SingletonBase
    {
        protected static T _instance;

        public static T GetInstance()
        {
            if (_instance == null)
            {
                Framework.Interface.GetUtility<IGameObjectUtility>().RegisterGlobalSingleton<T>();
            }
            if (!_instance.IsInit)
            {
                _instance.Init();
            }
            return _instance;
        }

        protected virtual void Awake()
        {
            if (_instance != null)
            {
                Debug.LogError("Singleton multiple:" + typeof(T).Name);
            }
            _instance = this as T;
        }

        protected virtual void OnDestroy()
        {
            _instance = null;
        }
    }

    public class SceneSingleton<T> : SingletonBase where T : SingletonBase
    {
        protected static T _instance;

        public static T GetInstance()
        {
            if (_instance == null)
            {
                Framework.Interface.GetUtility<IGameObjectUtility>().RegisterSceneSingleton<T>();
            }
            if (!_instance.IsInit)
            {
                _instance.Init();
            }
            return _instance;
        }

        protected virtual void Awake()
        {
            if (_instance != null)
            {
                Debug.LogError("Singleton multiple:" + typeof(T).Name);
            }
            _instance = this as T;
        }

        protected virtual void OnDestroy()
        {
            _instance = null;
        }
    }
}