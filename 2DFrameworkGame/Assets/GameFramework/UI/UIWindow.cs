using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;
using UniRx;
using System;
using GameFramework.Resource;
using GameFramework.Util;

namespace GameFramework.UI
{
    public class UIWindowResourceInfo : Attribute
    {
        public string key;

        public UIWindowResourceInfo(string key)
        {
            this.key = key;
        }
    }

    public enum EWindowLayer
    {
        Persistent,
        Normal,
        Top,
    }

    public interface IUIWindow : IController
    {
        public EWindowLayer Layer { get; }
        public Canvas Canvas
        {
            get;
        }

        public string Name
        {
            get;
        }

        public void InitWindow();

        public void Show();

        public void Hide();

        public void AddChildUICanvasGroup(IUICanvasGroup group);

        public void RemoveChildUICanvasGroup(IUICanvasGroup group);

        public void UpdateDepth(int baseDepth);
    }

    public class UIWindow : SingletonBase, IUIWindow
    {
        public EWindowLayer Layer => _layer;
        private EWindowLayer _layer;
        public Canvas Canvas
        {
            get;
            private set;
        }
        public string Name
        {
            get
            {
                return GetType().Name;
            }
        }

        private IUICanvasGroup _uiCanvasGroup;
        private List<IUICanvasGroup> _childUICanvasGroup = new();
        private IDisposable _destroyTimer;
        private const int UI_DESTROY_AFTER_DISABLE_TIME = 5;

        public void InitWindow()
        {
            if (!gameObject.TryGetComponent<Canvas>(out var canvas))
            {
                canvas = gameObject.AddComponent<Canvas>();
            }
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = this.GetSystem<IUISystem>().UICamera;
            Canvas = canvas;
            if (!gameObject.TryGetComponent<IUICanvasGroup>(out var canvasGroup))
            {
                canvasGroup = gameObject.AddComponent<UICanvasGroup>();
            }
            _uiCanvasGroup = canvasGroup;
            canvasGroup.Init(canvas);
        }

        protected virtual void OnDestroy()
        {
            // 清理定时器防止内存泄漏
            if (_destroyTimer != null)
            {
                _destroyTimer.Dispose();
                _destroyTimer = null;
            }
            this.SendCommand(new DestroyUIWindowCommand(this));
        }

        public IArchitecture GetArchitecture()
        {
            return Framework.Interface;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            this.SendCommand(new ShowUIWindowCommand(this));
            if (_destroyTimer != null)
            {
                _destroyTimer.Dispose();
                _destroyTimer = null;
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            this.SendCommand(new HideUIWindowCommand(this));
            if (_destroyTimer == null)
            {
                _destroyTimer = Observable.Timer(TimeSpan.FromSeconds(UI_DESTROY_AFTER_DISABLE_TIME)).Subscribe(_ =>
                {
                    this.GetUtility<IResourceUtility>().DestroyGameObject(gameObject);
                });
            }
        }

        public void AddChildUICanvasGroup(IUICanvasGroup group)
        {
            _childUICanvasGroup.Add(group);
        }

        public void RemoveChildUICanvasGroup(IUICanvasGroup group)
        {
            _childUICanvasGroup.Remove(group);
        }

        public void UpdateDepth(int baseDepth)
        {
            Canvas.sortingOrder = baseDepth;
            _uiCanvasGroup.UpdateDepth();
            for (int i = 0; i < _childUICanvasGroup.Count; i++)
            {
                _childUICanvasGroup[i].UpdateDepth();
            }
        }
    }

    public class ShowUIWindowCommand : AbstractCommand
    {
        private readonly UIWindow _window;

        public ShowUIWindowCommand(UIWindow window)
        {
            _window = window;
        }

        protected override void OnExecute()
        {
            this.SendEvent(new ShowUIWindowEvent() { window = _window });
        }
    }


    public struct ShowUIWindowEvent
    {
        public UIWindow window;
    }

    public class HideUIWindowCommand : AbstractCommand
    {
        private readonly UIWindow _window;

        public HideUIWindowCommand(UIWindow window)
        {
            _window = window;
        }

        protected override void OnExecute()
        {
            this.SendEvent(new HideUIWindowEvent() { window = _window });
        }
    }

    public struct HideUIWindowEvent
    {
        public UIWindow window;
    }

    public class DestroyUIWindowCommand : AbstractCommand
    {
        private readonly UIWindow _window;

        public DestroyUIWindowCommand(UIWindow window)
        {
            _window = window;
        }

        protected override void OnExecute()
        {
            this.SendEvent(new DestroyUIWindowEvent() { window = _window });
        }
    }

    public struct DestroyUIWindowEvent
    {
        public UIWindow window;
    }
}