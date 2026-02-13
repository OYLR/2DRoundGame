using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using QFramework;

namespace GameFramework.UI
{
    public interface IUICanvasGroup : IController
    {
        public void Init(Canvas parentCanvas);
        public void UpdateDepth();
    }

    public class UICanvasGroup : MonoBehaviour, IUICanvasGroup
    {
        private Canvas _parentCanvas;
        private Dictionary<Canvas, int> _canvasDepth = new();
        private Dictionary<SortingGroup, int> _sortingGroupDepth = new();
        private Dictionary<SpriteMask, int[]> _spriteMaskDepth = new();
        private Dictionary<MeshRenderer, int> _meshRendererDepth = new();
        private Dictionary<SpriteRenderer, int> m_spriteRendererDepth = new();

        public IArchitecture GetArchitecture()
        {
            return Framework.Interface;
        }

        public void Init(Canvas parentCanvas)
        {
            _parentCanvas = parentCanvas;
            _canvasDepth.Clear();
            _sortingGroupDepth.Clear();
            _spriteMaskDepth.Clear();
            _meshRendererDepth.Clear();
            m_spriteRendererDepth.Clear();
            Canvas[] canvasList = gameObject.GetComponentsInChildren<Canvas>(true);
            for (int i = 0; i < canvasList.Length; i++)
            {
                _canvasDepth.Add(canvasList[i], canvasList[i].sortingOrder);
            }
            SortingGroup[] sortingGroupList = gameObject.GetComponentsInChildren<SortingGroup>(true);
            for (int i = 0; i < sortingGroupList.Length; i++)
            {
                _sortingGroupDepth.Add(sortingGroupList[i], sortingGroupList[i].sortingOrder);
            }
            SpriteMask[] spriteMaskList = gameObject.GetComponentsInChildren<SpriteMask>(true);
            for (int i = 0; i < spriteMaskList.Length; i++)
            {
                _spriteMaskDepth.Add(spriteMaskList[i], new int[3] { spriteMaskList[i].sortingOrder, spriteMaskList[i].frontSortingOrder, spriteMaskList[i].backSortingOrder });
            }
            MeshRenderer[] meshRendererList = gameObject.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < meshRendererList.Length; i++)
            {
                _meshRendererDepth.Add(meshRendererList[i], meshRendererList[i].sortingOrder);
            }
            SpriteRenderer[] spriteRendererList = gameObject.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < spriteRendererList.Length; i++)
            {
                m_spriteRendererDepth.Add(spriteRendererList[i], spriteRendererList[i].sortingOrder);
            }
        }

        public void UpdateDepth()
        {
            if (_parentCanvas == null)
            {
                return;
            }
            foreach (var pair in _canvasDepth)
            {
                pair.Key.sortingOrder = pair.Value + _parentCanvas.sortingOrder;
            }
            foreach (var pair in _sortingGroupDepth)
            {
                pair.Key.sortingOrder = pair.Value + _parentCanvas.sortingOrder;
            }
            foreach (var pair in _spriteMaskDepth)
            {
                pair.Key.sortingOrder = pair.Value[0] + _parentCanvas.sortingOrder;
                pair.Key.frontSortingOrder = pair.Value[1] + _parentCanvas.sortingOrder;
                pair.Key.backSortingOrder = pair.Value[2] + _parentCanvas.sortingOrder;
            }
            foreach (var pair in _meshRendererDepth)
            {
                pair.Key.sortingOrder = pair.Value + _parentCanvas.sortingOrder;
            }
            foreach (var pair in m_spriteRendererDepth)
            {
                pair.Key.sortingOrder = pair.Value + _parentCanvas.sortingOrder;
            }
        }
    }

}