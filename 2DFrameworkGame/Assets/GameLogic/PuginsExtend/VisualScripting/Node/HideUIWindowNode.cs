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
    public interface IHideUIWindowNode : IController
    {
        public void HideWindow();
    }

    public class HideUIWindowNode : MonoBehaviour, IHideUIWindowNode
    {
        [SerializeField] private string _windowWrapperName;
        private IUIWindowWrapper _windowWrapperInstance;

        // 运行时使用的参数实例
        private IUIWindowWrapperParam _param;

        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }

        public void HideWindow()
        {
            var instance = _GetWrapperInstance();
            if (instance == null)
            {
                return;
            }
            if (instance is IUIWindowWrapper wrapper)
            {
                wrapper.Hide();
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
    }
}