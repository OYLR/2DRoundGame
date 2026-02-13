using UnityEngine;
using QFramework;
using System;

namespace GameLogic
{
    interface ILogicUtility : IUtility
    {
        public Type FindType(string fullName);
        public void Log(string sourceModule, string relatedModule, string message);
        public void LogWarning(string sourceModule, string relatedModule, string message);
        public void LogError(string sourceModule, string relatedModule, string message);
    }

    public class LogicUtility : ILogicUtility
    {
        public Type FindType(string fullName)
        {
            // Type.GetType 在 Unity 下通常需要 assembly-qualified name，因此这里遍历已加载程序集。
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                var t = assemblies[i].GetType(fullName, false);
                if (t != null)
                {
                    return t;
                }
            }

            return null;
        }

        public void Log(string sourceModule, string relatedModule, string message)
        {
            Debug.Log($"[{sourceModule}] ({relatedModule}) {message}");
        }

        public void LogWarning(string sourceModule, string relatedModule, string message)
        {
            Debug.LogWarning($"[{sourceModule}] ({relatedModule}) {message}");
        }

        public void LogError(string sourceModule, string relatedModule, string message)
        {
            Debug.LogError($"[{sourceModule}] ({relatedModule}) {message}");
        }
    }
}