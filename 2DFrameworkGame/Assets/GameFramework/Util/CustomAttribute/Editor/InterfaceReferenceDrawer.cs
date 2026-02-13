using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace GameFramework.Util.Editor
{
    [CustomPropertyDrawer(typeof(InterfaceReference<>))]
    public class InterfaceReferenceDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // 获取泛型参数类型 TInterface
            var type = fieldInfo.FieldType;
            if (type.IsArray)
            {
                type = type.GetElementType();
            }
            else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                type = type.GetGenericArguments()[0];
            }
            
            // 获取 InterfaceReference<T> 中的 T
            var interfaceType = type.GetGenericArguments()[0];

            var targetProp = property.FindPropertyRelative("_target");
            
            EditorGUI.BeginChangeCheck();
            var newValue = EditorGUI.ObjectField(position, label, targetProp.objectReferenceValue, typeof(UnityEngine.Object), true);
            
            if (EditorGUI.EndChangeCheck())
            {
                if (newValue == null)
                {
                    targetProp.objectReferenceValue = null;
                }
                else
                {
                    // 1. 优先检查对象本身是否实现了接口 (支持 ScriptableObject 或已是正确的 Component)
                    if (interfaceType.IsAssignableFrom(newValue.GetType()))
                    {
                        targetProp.objectReferenceValue = newValue;
                    }
                    // 2. 如果是 GameObject 或 Component，尝试获取对应的接口组件
                    else 
                    {
                        GameObject go = newValue as GameObject;
                        if (go == null && newValue is Component comp) go = comp.gameObject;

                        if (go != null)
                        {
                            var component = go.GetComponent(interfaceType);
                            if (component != null)
                            {
                                targetProp.objectReferenceValue = component;
                            }
                            else
                            {
                                Debug.LogWarning($"对象 '{go.name}' 未实现接口 {interfaceType.Name}");
                                // 保持为 null 或回滚，这里选择清空以提示错误
                                targetProp.objectReferenceValue = null; 
                            }
                        }
                        else
                        {
                             Debug.LogWarning($"对象 '{newValue.name}' 未实现接口 {interfaceType.Name}");
                             targetProp.objectReferenceValue = null;
                        }
                    }
                }
            }
        }
    }
}