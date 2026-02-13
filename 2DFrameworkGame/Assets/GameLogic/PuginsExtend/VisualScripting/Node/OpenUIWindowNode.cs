using System;
using System.Threading.Tasks;
using GameCreator.Runtime.Common;
using UnityEngine;
using PixelCrushers.DialogueSystem;
using UniRx;
using GameFramework.UI;
using System.Reflection;
using System.Linq;
using QFramework;
using GameFramework;

namespace GameLogic.PuginsExtend.VisualScripting.Node
{
    public interface IOpenUIWindowNode : IController
    {
        public Task OpenWindow(bool isAsync);
    }

    public class OpenUIWindowNode : MonoBehaviour, IOpenUIWindowNode
    {
        [SerializeField] private string _windowWrapperName;
        [SerializeField] private string _selectedParamTypeName;
        [SerializeField] private string _serializedParam;
        private IUIWindowWrapper _windowWrapperInstance;

        // 运行时使用的参数实例
        private IUIWindowWrapperParam _param;

        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }

        public async Task OpenWindow(bool isAsync)
        {
            var instance = _GetWrapperInstance();
            if (instance == null)
            {
                return;
            }
            // 反序列化参数
            if (!string.IsNullOrEmpty(_selectedParamTypeName) && !string.IsNullOrEmpty(_serializedParam))
            {
                Type paramType = Type.GetType(_selectedParamTypeName);
                if (paramType != null)
                {
                    try
                    {
                        _param = JsonUtility.FromJson(_serializedParam, paramType) as IUIWindowWrapperParam;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Failed to deserialize parameter: {ex.Message}");
                    }
                }
            }

            // 调用Show方法
            if (instance is IUIWindowWrapper wrapper)
            {
                if (_param != null)
                {
                    wrapper.SetParam(_param);
                }
                if (isAsync)
                {
                    await wrapper.LoadAsync();
                }
                else
                {
                    wrapper.Load();
                }
                wrapper.Show();
            }
        }

        private IUIWindowWrapper _GetWrapperInstance()
        {
            if (_windowWrapperInstance != null)
            {
                return _windowWrapperInstance;
            }
            if (string.IsNullOrEmpty(_windowWrapperName))
            {
                Debug.LogError("Window name is empty!");
                return null;
            }

            IUIWindowWrapper instance = Framework.Interface.GetSystem<IUISystem>().GetWindowWrapperInstance(_windowWrapperName);
            if (instance == null)
            {
                Debug.LogError($"Cannot find wrapper instance: {_windowWrapperName}");
                return null;
            }
            _windowWrapperInstance = instance;
            return instance;
        }

        #region Editor Support
        public string GetWindowWrapperName() => _windowWrapperName;
        public void SetWindowWrapperName(string windowWrapperName) => _windowWrapperName = windowWrapperName;
        public string GetSelectedParamTypeName() => _selectedParamTypeName;
        public void SetSelectedParamTypeName(string typeName) => _selectedParamTypeName = typeName;
        public string GetSerializedParam() => _serializedParam;
        public void SetSerializedParam(string serializedParam) => _serializedParam = serializedParam;

        public Type[] GetAvailableParamTypes()
        {
            if (string.IsNullOrEmpty(_windowWrapperName))
                return new Type[0];

            Type wrapperType = Framework.Interface.GetSystem<IUISystem>().GetWrapperType(_windowWrapperName);
            if (wrapperType == null)
                return new Type[0];

            return GetParameterTypes(wrapperType);
        }

        private Type[] GetParameterTypes(Type wrapperType)
        {
            var assembly = wrapperType.Assembly;
            var allTypes = assembly.GetTypes();

            return allTypes
                .Where(t => typeof(IUIWindowWrapperParam).IsAssignableFrom(t) &&
                           !t.IsInterface &&
                           !t.IsAbstract)
                .ToArray();
        }

        public Type GetSelectedParamType()
        {
            if (string.IsNullOrEmpty(_selectedParamTypeName))
                return null;

            return Type.GetType(_selectedParamTypeName);
        }
        #endregion
    }
}