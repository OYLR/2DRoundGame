using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;
using System.Threading.Tasks;
using GameFramework.Resource;
using System;
using System.Reflection;
using System.Linq;

namespace GameFramework.UI
{
    public interface IUISystem : ISystem
    {
        public Camera UICamera
        {
            get;
        }

        public IUIWindow LoadWindow(string key);
        public Task<IUIWindow> LoadWindowAsync(string key);
        public GameObject LoadWidget(string key, Transform parent, Canvas canvas = null);
        public Task<GameObject> LoadWidgetAsync(string key, Transform parent, Canvas canvas = null);
        public bool IsWindowActive(string name);
        public IUIWindowWrapper GetWindowWrapperInstance(string wrapperName);
        public Type GetWrapperType(string wrapperName);
    }

    public class UISystem : AbstractSystem, IUISystem
    {
        public Camera UICamera
        {
            get
            {
                if (_uiCanera == null)
                {
                    _uiCanera = GameObject.Find("UICamera").GetComponent<Camera>();
                }
                return _uiCanera;
            }
        }

        public Transform UIRoot
        {
            get
            {
                if (_uiRoot == null)
                {
                    _uiRoot = GameObject.Find("UIRoot").transform;
                }
                return _uiRoot;
            }
        }
        private Camera _uiCanera;
        private Transform _uiRoot;
        private List<IUIWindow> _windowList;
        private List<IUIWindow> _activeWindowList;
        private Dictionary<string, IUIWindow> _windowDic;
        private Dictionary<string, IUIWindow> _activeWindowDic;
        private Dictionary<int, List<IUIWindow>> _updateDepthDic;
        private Dictionary<string, IUIWindowWrapper> _windowWrapperCache;
        private const string WRAPPER_NAMESPACE_SUFFIX = "GameLogic.UI.";

        protected override void OnInit()
        {
            _windowList = new List<IUIWindow>();
            _activeWindowList = new List<IUIWindow>();
            _windowDic = new Dictionary<string, IUIWindow>();
            _activeWindowDic = new Dictionary<string, IUIWindow>();
            _updateDepthDic = new Dictionary<int, List<IUIWindow>>();
            _windowWrapperCache = new Dictionary<string, IUIWindowWrapper>();
            
            this.RegisterEvent<ShowUIWindowEvent>(_OnShowUIWindowEvent);
            this.RegisterEvent<HideUIWindowEvent>(_OnHideUIWindowEvent);
            this.RegisterEvent<DestroyUIWindowEvent>(_OnDestroyUIWindowEvent);
        }

        protected override void OnDeinit()
        {
            // 取消注册事件
            this.UnRegisterEvent<ShowUIWindowEvent>(_OnShowUIWindowEvent);
            this.UnRegisterEvent<HideUIWindowEvent>(_OnHideUIWindowEvent);
            this.UnRegisterEvent<DestroyUIWindowEvent>(_OnDestroyUIWindowEvent);
            
            // 清理所有窗口
            _windowList?.Clear();
            _activeWindowList?.Clear();
            _windowDic?.Clear();
            _activeWindowDic?.Clear();
            _updateDepthDic?.Clear();
            _windowWrapperCache?.Clear();
            
            // 清理 UI 引用
            _uiCanera = null;
            _uiRoot = null;
            
            Debug.Log("UISystem: 已卸载。");
        }

        public IUIWindow LoadWindow(string key)
        {
            GameObject windowObj = this.GetUtility<IResourceUtility>().Instantiate(key, UIRoot);
            if (windowObj == null)
            {
                Debug.LogError("Cannot instantiate window: " + key);
                return null;
            }
            if (!windowObj.TryGetComponent<IUIWindow>(out var window))
            {
                Debug.LogError("Cannot find IUIWindow component in " + windowObj.name);
                return null;
            }
            window.InitWindow();
            windowObj.gameObject.SetActive(false);
            _windowList.Add(window);
            _windowDic[window.Name] = window;
            return window;
        }

        public async Task<IUIWindow> LoadWindowAsync(string key)
        {
            GameObject windowObj = await this.GetUtility<IResourceUtility>().InstantiateAsync(key, UIRoot);
            if (windowObj == null)
            {
                Debug.LogError("Cannot instantiate window: " + key);
                return null;
            }
            if (!windowObj.TryGetComponent<IUIWindow>(out var window))
            {
                Debug.LogError("Cannot find IUIWindow component in " + windowObj.name);
                return null;
            }
            window.InitWindow();
            windowObj.gameObject.SetActive(false);
            _windowList.Add(window);
            _windowDic[window.Name] = window;
            return window;
        }

        public GameObject LoadWidget(string key, Transform parent, Canvas canvas = null)
        {
            GameObject widgetObj = this.GetUtility<IResourceUtility>().Instantiate(key, parent);
            _AfterLoadWidgetObj(widgetObj, key, parent, canvas);
            return widgetObj;
        }

        public async Task<GameObject> LoadWidgetAsync(string key, Transform parent, Canvas canvas = null)
        {
            GameObject widgetObj = await this.GetUtility<IResourceUtility>().InstantiateAsync(key, parent);
            _AfterLoadWidgetObj(widgetObj, key, parent, canvas);
            return widgetObj;
        }

        private bool _AfterLoadWidgetObj(GameObject widgetObj, string key, Transform parent, Canvas canvas)
        {
            if (widgetObj == null)
            {
                Debug.LogError("Cannot instantiate widget: " + key);
                return false;
            }
            if (!widgetObj.TryGetComponent<IUIWidget>(out var uiWidget))
            {
                uiWidget = widgetObj.AddComponent<UIWidget>();
            }
            IUIWindow parentWindow = widgetObj.GetComponentInParent<IUIWindow>();
            if (parentWindow == null)
            {
                Debug.LogError("Cannot find parent IUIWindow for widget: " + widgetObj.name);
                return false;
            }
            if (canvas == null)
            {
                canvas = widgetObj.GetComponentInParent<Canvas>();
            }
            if (canvas == null)
            {
                Debug.LogError("Cannot find Canvas for widget: " + widgetObj.name);
                return false;
            }
            uiWidget.InitWidget(parentWindow, canvas);
            return true;
        }

        public bool IsWindowActive(string name)
        {
            if (_activeWindowDic.TryGetValue(name, out var window))
            {
                return true;
            }
            return false;
        }

        public Type GetWrapperType(string wrapperName)
        {
            string warpperFullName = WRAPPER_NAMESPACE_SUFFIX + wrapperName;
            var type = Type.GetType(warpperFullName);
            if (typeof(IUIWindowWrapper).IsAssignableFrom(type))
            {
                return type;
            }
            else
            {
                return null;
            }
        }

        public IUIWindowWrapper GetWindowWrapperInstance(string wrapperName)
        {
            if (_windowWrapperCache.TryGetValue(wrapperName, out var wrapperInstance))
            {
                return wrapperInstance;
            }
            Type type = GetWrapperType(wrapperName);
            if (type == null)
            {
                Debug.LogError("Cannot find type: " + wrapperName);
                return null;
            }
            Type baseType = type;
            MethodInfo method = null;
            while (baseType != null)
            {
                var baseGetInstanceMethod = baseType.GetMethod("GetInstance", BindingFlags.Public | BindingFlags.Static);
                if (baseGetInstanceMethod != null)
                {
                    method = baseGetInstanceMethod;
                    break;
                }
                baseType = baseType.BaseType;
            }
            if (method == null)
            {
                Debug.LogError("Cannot find GetInstance method in " + wrapperName);
                return null;
            }
            wrapperInstance = (IUIWindowWrapper)method.Invoke(null, null);
            _windowWrapperCache[wrapperName] = wrapperInstance;
            return wrapperInstance;
        }

        private void _UpdateDepth()
        {
            var e = new EWindowLayer();
            int enumCount = System.Enum.GetNames(e.GetType()).Length;
            _updateDepthDic.Clear();
            for (int i = 0; i < _activeWindowList.Count; i++)
            {
                IUIWindow window = _activeWindowList[i];
                int windowLayer = (int)window.Layer;
                if (!_updateDepthDic.TryGetValue(windowLayer, out var windowList))
                {
                    windowList = new();
                    _updateDepthDic.Add(windowLayer, windowList);
                }
                windowList.Add(window);
            }
            int baseDepth = 0;
            for (int i = 0; i < enumCount; i++)
            {
                List<IUIWindow> windowList = _updateDepthDic.GetValueOrDefault(i);
                if (windowList == null)
                {
                    continue;
                }
                for (int j = 0; j < windowList.Count; j++)
                {
                    windowList[j].UpdateDepth(baseDepth);
                    baseDepth += 1000;
                }
            }
        }

        private void _OnShowUIWindowEvent(ShowUIWindowEvent eventParam)
        {
            _activeWindowList.Add(eventParam.window);
            _activeWindowDic[eventParam.window.Name] = eventParam.window;
            _UpdateDepth();
        }

        private void _OnHideUIWindowEvent(HideUIWindowEvent eventParam)
        {
            _activeWindowList.Remove(eventParam.window);
            _activeWindowDic.Remove(eventParam.window.Name);
            _UpdateDepth();
        }

        private void _OnDestroyUIWindowEvent(DestroyUIWindowEvent eventParam)
        {
            _windowList.Remove(eventParam.window);
            _windowDic.Remove(eventParam.window.Name);
            if (_activeWindowList.Contains(eventParam.window))
            {
                _activeWindowList.Remove(eventParam.window);
                _activeWindowDic.Remove(eventParam.window.Name);
                _UpdateDepth();
            }
        }
    }
}