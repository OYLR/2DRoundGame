using TMPro;
using UnityEditor;
using UnityEngine;

namespace GameFramework.Util
{
    [CustomPropertyDrawer(typeof(LayerAttribute))]
    public class LayerPropertyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType == SerializedPropertyType.Integer)
            {
                // ��ʾLayer�����˵�
                property.intValue = EditorGUI.LayerField(position, property.intValue);
            }
            else
            {
                EditorGUI.PropertyField(position, property, label);
                EditorGUI.HelpBox(position, "LayerAttribute ֻ������int�����ֶ�", MessageType.Error);
            }
        }
    }
}