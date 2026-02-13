using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;
using System.Threading.Tasks;
using System;
using System.Reflection;
using GameFramework.Resource;
using GameFramework.Util;

namespace GameFramework.UI
{
    public interface IUIWindowWrapperParam
    {

    }

    public interface IUIWindowWrapper : IController
    {
        public void Show();

        public Task ShowAsync();

        public void Hide();

        public Task LoadAsync();

        public void Load();

        public void SetParam(IUIWindowWrapperParam param);
    }

    public class UIWindowWrapper<T> : SceneSingleton<T>, IUIWindowWrapper where T : SingletonBase
    {
        private IUIWindow _window;

        public IArchitecture GetArchitecture()
        {
            return Framework.Interface;
        }

        public async void Show()
        {
            await LoadAsync();
            if (_window != null)
            {
                _window.Show();
            }
        }

        public async Task ShowAsync()
        {
            await LoadAsync();
            if (_window != null)
            {
                _window.Show();
            }
        }


        public void Hide()
        {
            if (_window == null)
            {
                return;
            }
            _window.Hide();
        }

        public async Task LoadAsync()
        {
            if (_window != null)
            {
                return;
            }
            Type t = typeof(T);
            UIWindowResourceInfo info = t.GetCustomAttribute<UIWindowResourceInfo>();
            if (info == null)
            {
                Debug.LogError("UIWindowWrapper cannot Find UIWindowResourceInfo: " + t.Name);
                return;
            }
            IUIWindow window = await this.GetSystem<IUISystem>().LoadWindowAsync(info.key);
            if (window == null)
            {
                return;
            }
            _window = window;
        }

        public void Load()
        {
            Type t = typeof(T);
            UIWindowResourceInfo info = t.GetCustomAttribute<UIWindowResourceInfo>();
            if (info == null)
            {
                Debug.LogError("UIWindowWrapper cannot Find UIWindowResourceInfo: " + t.Name);
                return;
            }
            IUIWindow window = this.GetSystem<IUISystem>().LoadWindow(info.key);
            if (window == null)
            {
                return;
            }
            _window = window;
        }

        public virtual void SetParam(IUIWindowWrapperParam param)
        {

        }
    }
}