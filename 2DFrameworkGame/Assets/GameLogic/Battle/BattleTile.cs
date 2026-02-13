using UnityEngine;
using QFramework;
using GameFramework.Util;

namespace GameLogic.Battle
{
    [System.Flags]
    public enum HighlightType
    {
        None = 0,           // 无高亮
        Move = 1 << 0,      // 移动高亮 (1)
        SkillCenter = 1 << 1,    // 技能中心位置高亮 (2)
        SkillRange = 1 << 2      // 技能覆盖范围高亮 (4)
    }

    public interface IBattleTile : IController
    {
        Vector2Int Position { get; }
        Vector3 WorldPosition { get; }

        void SetHighlight(HighlightType highlightType);
        void AddHighlight(HighlightType highlightType);
        void RemoveHighlight(HighlightType highlightType);
        bool IsHighlighted { get; }
        HighlightType CurrentHighlightType { get; }
    }

    /// <summary>
    /// 战场格子数据（挂载在地板GameObject上）
    /// </summary>
    public class BattleTile : MonoBehaviour, IBattleTile
    {
        /// <summary>
        /// 格子坐标
        /// </summary>
        public Vector2Int Position => _position;
        public Vector3 WorldPosition => transform.position;
        public bool IsHighlighted { get; private set; }
        public HighlightType CurrentHighlightType { get; private set; }

        [SerializeField]
        private Vector2Int _position;

        [Header("高亮显示")]
        [SerializeField]
        [Tooltip("移动高亮显示对象")]
        private InterfaceReference<IBattleTileMoveHighlight> _moveHighlightObject;
        
        [SerializeField]
        [Tooltip("技能中心位置高亮显示对象")]
        private InterfaceReference<IBattleTileSkillCenterHighlight> _skillCenterHighlightObject;
        
        [SerializeField]
        [Tooltip("技能覆盖范围高亮显示对象")]
        private InterfaceReference<IBattleTileSkillRangeHighlight> _skillRangeHighlightObject;
        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }

        /// <summary>
        /// 设置高亮显示
        /// </summary>
        public void SetHighlight(HighlightType highlightType)
        {
            // 先关闭所有高亮
            if (_moveHighlightObject != null)
            {
                _moveHighlightObject.Value.gameObject.SetActive(false);
            }
            if (_skillCenterHighlightObject != null)
            {
                _skillCenterHighlightObject.Value.gameObject.SetActive(false);
            }
            if (_skillRangeHighlightObject != null)
            {
                _skillRangeHighlightObject.Value.gameObject.SetActive(false);
            }

            CurrentHighlightType = highlightType;
            IsHighlighted = highlightType != HighlightType.None;

            // 激活对应的高亮
            switch (highlightType)
            {
                case HighlightType.Move:
                    if (_moveHighlightObject != null)
                    {
                        _moveHighlightObject.Value.gameObject.SetActive(true);
                    }
                    break;
                case HighlightType.SkillCenter:
                    if (_skillCenterHighlightObject != null)
                    {
                        _skillCenterHighlightObject.Value.gameObject.SetActive(true);
                    }
                    break;
                case HighlightType.SkillRange:
                    if (_skillRangeHighlightObject != null)
                    {
                        _skillRangeHighlightObject.Value.gameObject.SetActive(true);
                    }
                    break;
            }
        }

        /// <summary>
        /// 添加高亮显示（叠加模式，不会移除其他高亮）
        /// </summary>
        public void AddHighlight(HighlightType highlightType)
        {
            if (highlightType == HighlightType.None)
            {
                return;
            }

            IsHighlighted = true;
            CurrentHighlightType |= highlightType;

            // 激活对应的高亮
            switch (highlightType)
            {
                case HighlightType.Move:
                    if (_moveHighlightObject != null)
                    {
                        _moveHighlightObject.Value.gameObject.SetActive(true);
                    }
                    break;
                case HighlightType.SkillCenter:
                    if (_skillCenterHighlightObject != null)
                    {
                        _skillCenterHighlightObject.Value.gameObject.SetActive(true);
                    }
                    break;
                case HighlightType.SkillRange:
                    if (_skillRangeHighlightObject != null)
                    {
                        _skillRangeHighlightObject.Value.gameObject.SetActive(true);
                    }
                    break;
            }
        }

        /// <summary>
        /// 移除高亮显示（叠加模式，不会影响其他高亮）
        /// </summary>
        public void RemoveHighlight(HighlightType highlightType)
        {
            if (highlightType == HighlightType.None)
            {
                return;
            }

            CurrentHighlightType &= ~highlightType;
            IsHighlighted = CurrentHighlightType != HighlightType.None;

            // 关闭对应的高亮
            switch (highlightType)
            {
                case HighlightType.Move:
                    if (_moveHighlightObject != null)
                    {
                        _moveHighlightObject.Value.gameObject.SetActive(false);
                    }
                    break;
                case HighlightType.SkillCenter:
                    if (_skillCenterHighlightObject != null)
                    {
                        _skillCenterHighlightObject.Value.gameObject.SetActive(false);
                    }
                    break;
                case HighlightType.SkillRange:
                    if (_skillRangeHighlightObject != null)
                    {
                        _skillRangeHighlightObject.Value.gameObject.SetActive(false);
                    }
                    break;
            }
        }

        private void Awake()
        {
            // 初始化时关闭所有高亮
            SetHighlight(HighlightType.None);
        }
    }
}
