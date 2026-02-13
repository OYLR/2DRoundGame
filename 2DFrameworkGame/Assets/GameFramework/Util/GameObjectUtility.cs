using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;

namespace GameFramework.Util
{
    public interface IGameObjectUtility : IUtility
    {
        public void RegisterGlobalSingleton<T>() where T : Component;
        public void RegisterSceneSingleton<T>() where T : Component;
    }

    public class GameObjectUtility : IGameObjectUtility
    {
        public void RegisterGlobalSingleton<T>() where T : Component
        {
            var globalObj = GameObject.Find(FrameworkMain.GLOBAL_OBJECT_NAME);
            if (globalObj == null)
            {
                Debug.LogError("Cannot Find GlobalObject!");
                return;
            }
            var obj = new GameObject(typeof(T).Name);
            obj.transform.parent = globalObj.transform;
            obj.AddComponent<T>();
        }

        public void RegisterSceneSingleton<T>() where T : Component
        {
            var sceneObj = GameObject.Find(FrameworkMain.SCENE_OBJECT_NAME);
            if (sceneObj == null)
            {
                Debug.LogError("Cannot Find SceneObject!");
                return;
            }
            var obj = new GameObject(typeof(T).Name);
            obj.transform.parent = sceneObj.transform;
            obj.AddComponent<T>();
        }
    }
}