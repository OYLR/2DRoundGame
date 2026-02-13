using UnityEngine;
using QFramework;

namespace GameFramework.UI
{
    public interface IUIWidget : IController
    {
        public void InitWidget(IUIWindow window, Canvas canvas);
    }

    public class UIWidget : MonoBehaviour, IUIWidget
    {
        private IUIWindow _window;
        private UICanvasGroup _canvasGroup;

        public IArchitecture GetArchitecture()
        {
            return Framework.Interface;
        }

        public void InitWidget(IUIWindow window, Canvas canvas)
        {
            _window = window;
            if (!TryGetComponent(out _canvasGroup))
            {
                _canvasGroup = gameObject.AddComponent<UICanvasGroup>();
            }
            _canvasGroup.Init(canvas);
            _canvasGroup.UpdateDepth();
            window.AddChildUICanvasGroup(_canvasGroup);
        }

        private void OnDestroy()
        {
            if (_window != null && _canvasGroup != null)
            {
                _window.RemoveChildUICanvasGroup(_canvasGroup);
            }            
        }
    }
}