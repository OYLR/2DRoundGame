using TMPro;
using UnityEditor;
using UnityEngine;

namespace GameFramework.Util
{
    [CustomPropertyDrawer(typeof(TagAttribute))]
    public class TagPropertyDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType == SerializedPropertyType.String)
            {
                // ��ʾTag�����˵�
                property.stringValue = EditorGUI.TagField(position, label, property.stringValue);
            }
            else
            {
                EditorGUI.PropertyField(position, property, label);
                EditorGUI.HelpBox(position, "TagAttribute ֻ�������ַ��������ֶ�", MessageType.Error);
            }
        }
    }
}