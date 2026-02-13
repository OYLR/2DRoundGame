using UnityEngine;
using UnityEditor;
using System;
using System.Reflection;
using System.Linq;
using GameLogic.PuginsExtend.VisualScripting.Node;
using GameFramework.UI;

namespace GameLogic.PuginsExtend.VisualScripting.Editor
{
    [CustomEditor(typeof(OpenUIWindowNode))]
    public class OpenUIWindowNodeEditor : UnityEditor.Editor
    {
        private OpenUIWindowNode m_Target;
        private string[] m_ParamTypeNames;
        private string[] m_ParamTypeDisplayNames;
        private int m_SelectedParamIndex = -1;
        private object m_ParamInstance;
        private bool m_ShowParameters = true;
        private string cachedName;

        private void OnEnable()
        {
            m_Target = (OpenUIWindowNode)target;
            RefreshParameterTypes();
        }

        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();

            // 绘制窗口名称字段
            EditorGUILayout.LabelField("Window Settings", EditorStyles.boldLabel);
            string newwrapperName = EditorGUILayout.TextField("Window Wrapper Name", m_Target.GetWindowWrapperName());

            // 检查窗口名称是否改变
            if (newwrapperName != m_Target.GetWindowWrapperName())
            {
                m_Target.SetWindowWrapperName(newwrapperName);
                RefreshParameterTypes();
            }

            EditorGUILayout.Space();

            // 绘制参数类型选择
            DrawParameterTypeSelection();

            // 绘制参数字段
            DrawParameterFields();

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(target);
            }
        }

        private void RefreshParameterTypes()
        {
            string wrapperName = m_Target.GetWindowWrapperName();

            // 如果窗口名称没有改变，不需要刷新
            if (cachedName == wrapperName && m_ParamTypeNames != null)
                return;

            cachedName = wrapperName;

            if (string.IsNullOrEmpty(wrapperName))
            {
                m_ParamTypeNames = new string[0];
                m_ParamTypeDisplayNames = new string[0];
                m_SelectedParamIndex = -1;
                m_Target.SetSelectedParamTypeName("");
                m_Target.SetSerializedParam("");
                return;
            }

            // 获取所有可用的参数类型
            Type[] availableTypes = m_Target.GetAvailableParamTypes();

            if (availableTypes.Length == 0)
            {
                m_ParamTypeNames = new string[0];
                m_ParamTypeDisplayNames = new string[0];
                m_SelectedParamIndex = -1;
                m_Target.SetSelectedParamTypeName("");
                m_Target.SetSerializedParam("");
                return;
            }

            // 添加"None"选项
            m_ParamTypeNames = new string[availableTypes.Length + 1];
            m_ParamTypeDisplayNames = new string[availableTypes.Length + 1];

            m_ParamTypeNames[0] = "";
            m_ParamTypeDisplayNames[0] = "None";

            for (int i = 0; i < availableTypes.Length; i++)
            {
                m_ParamTypeNames[i + 1] = availableTypes[i].AssemblyQualifiedName;
                m_ParamTypeDisplayNames[i + 1] = availableTypes[i].Name;
            }

            // 更新选中的索引
            string currentSelectedType = m_Target.GetSelectedParamTypeName();
            m_SelectedParamIndex = Array.IndexOf(m_ParamTypeNames, currentSelectedType);
            if (m_SelectedParamIndex == -1)
            {
                m_SelectedParamIndex = 0; // 默认选择"None"
            }
        }

        private void DrawParameterTypeSelection()
        {
            EditorGUILayout.LabelField("Parameter Settings", EditorStyles.boldLabel);

            if (m_ParamTypeNames == null || m_ParamTypeNames.Length == 0)
            {
                EditorGUILayout.HelpBox("No parameter types found for this window.", MessageType.Info);
                return;
            }

            // 参数类型下拉菜单
            int newSelectedIndex = EditorGUILayout.Popup("Parameter Type", m_SelectedParamIndex, m_ParamTypeDisplayNames);

            if (newSelectedIndex != m_SelectedParamIndex)
            {
                m_SelectedParamIndex = newSelectedIndex;
                string selectedTypeName = m_ParamTypeNames[m_SelectedParamIndex];
                m_Target.SetSelectedParamTypeName(selectedTypeName);

                // 创建新的参数实例
                CreateParameterInstance();
            }
        }

        private void DrawParameterFields()
        {

            Type selectedType = m_Target.GetSelectedParamType();
            if (selectedType == null)
                return;

            EditorGUILayout.Space();

            // 确保有参数实例
            if (m_ParamInstance == null)
            {
                CreateParameterInstance();
            }

            // 参数折叠面板
            m_ShowParameters = EditorGUILayout.BeginFoldoutHeaderGroup(m_ShowParameters,
                $"Parameters ({selectedType.Name})");

            if (m_ShowParameters && m_ParamInstance != null)
            {
                EditorGUI.indentLevel++;

                bool hasChanges = false;

                // 绘制字段
                var fields = selectedType.GetFields(BindingFlags.Public | BindingFlags.Instance);
                foreach (var field in fields)
                {
                    object oldValue = field.GetValue(m_ParamInstance);
                    object newValue = DrawFieldForType(field.Name, field.FieldType, oldValue);

                    if (!Equals(oldValue, newValue))
                    {
                        field.SetValue(m_ParamInstance, newValue);
                        hasChanges = true;
                    }
                }

                // 绘制属性
                var properties = selectedType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                foreach (var property in properties)
                {
                    if (property.CanRead && property.CanWrite)
                    {
                        object oldValue = property.GetValue(m_ParamInstance);
                        object newValue = DrawFieldForType(property.Name, property.PropertyType, oldValue);

                        if (!Equals(oldValue, newValue))
                        {
                            property.SetValue(m_ParamInstance, newValue);
                            hasChanges = true;
                        }
                    }
                }

                if (hasChanges)
                {
                    SerializeParameters();
                }

                EditorGUI.indentLevel--;

                EditorGUILayout.Space();

                // 工具按钮
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Reset Parameters"))
                {
                    CreateParameterInstance();
                }
                if (GUILayout.Button("Show JSON"))
                {
                    Debug.Log($"Serialized Parameters: {m_Target.GetSerializedParam()}");
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void CreateParameterInstance()
        {
            Type selectedType = m_Target.GetSelectedParamType();
            if (selectedType == null)
            {
                m_ParamInstance = null;
                return;
            }

            // 尝试反序列化现有数据
            string existingData = m_Target.GetSerializedParam();
            if (!string.IsNullOrEmpty(existingData))
            {
                try
                {
                    m_ParamInstance = JsonUtility.FromJson(existingData, selectedType);
                    return;
                }
                catch
                {
                    // 反序列化失败，创建新实例
                }
            }

            // 创建新实例
            try
            {
                m_ParamInstance = Activator.CreateInstance(selectedType);
                SerializeParameters();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to create parameter instance: {ex.Message}");
                m_ParamInstance = null;
            }
        }

        private object DrawFieldForType(string fieldName, Type fieldType, object currentValue)
        {
            string label = ObjectNames.NicifyVariableName(fieldName);

            if (fieldType == typeof(int))
            {
                return EditorGUILayout.IntField(label, (int)(currentValue ?? 0));
            }
            else if (fieldType == typeof(float))
            {
                return EditorGUILayout.FloatField(label, (float)(currentValue ?? 0f));
            }
            else if (fieldType == typeof(string))
            {
                return EditorGUILayout.TextField(label, (string)(currentValue ?? ""));
            }
            else if (fieldType == typeof(bool))
            {
                return EditorGUILayout.Toggle(label, (bool)(currentValue ?? false));
            }
            else if (fieldType == typeof(Vector2))
            {
                return EditorGUILayout.Vector2Field(label, (Vector2)(currentValue ?? Vector2.zero));
            }
            else if (fieldType == typeof(Vector3))
            {
                return EditorGUILayout.Vector3Field(label, (Vector3)(currentValue ?? Vector3.zero));
            }
            else if (fieldType == typeof(Color))
            {
                return EditorGUILayout.ColorField(label, (Color)(currentValue ?? Color.white));
            }
            else if (fieldType.IsEnum)
            {
                return EditorGUILayout.EnumPopup(label, (Enum)(currentValue ?? Enum.GetValues(fieldType).GetValue(0)));
            }
            else if (typeof(UnityEngine.Object).IsAssignableFrom(fieldType))
            {
                return EditorGUILayout.ObjectField(label, (UnityEngine.Object)currentValue, fieldType, true);
            }
            else
            {
                EditorGUILayout.LabelField(label, $"Unsupported type: {fieldType.Name}");
                return currentValue;
            }
        }

        private void SerializeParameters()
        {
            if (m_ParamInstance != null)
            {
                try
                {
                    string json = JsonUtility.ToJson(m_ParamInstance, true);
                    m_Target.SetSerializedParam(json);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to serialize parameters: {ex.Message}");
                }
            }
        }
    }
}