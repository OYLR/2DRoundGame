using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework
{
    public class FrameworkMain : MonoBehaviour
    {
        public const string GLOBAL_OBJECT_NAME = "GlobalObject";
        public const string SCENE_OBJECT_NAME = "SceneObject";

        private void Awake()
        {
            GameObject globalObj = GameObject.Find(GLOBAL_OBJECT_NAME);
            if (globalObj == null)
            {
                globalObj = new GameObject(GLOBAL_OBJECT_NAME);
                DontDestroyOnLoad(globalObj);
            }
            GameObject sceneObj = GameObject.Find(SCENE_OBJECT_NAME);
            if (sceneObj == null)
            {
                sceneObj = new GameObject(SCENE_OBJECT_NAME);
            }
        }
    }
}