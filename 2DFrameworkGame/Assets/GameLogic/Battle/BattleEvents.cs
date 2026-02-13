using System.Collections.Generic;
using UnityEngine;

namespace GameLogic.Battle
{
    public struct RoundStartedEvent
    {
        public int roundNumber;
    }

    public struct RoundEndedEvent
    {
        public int roundNumber;
    }

    public struct ActionStartedEvent
    {
        public int characterInstanceId;
    }

    public struct ActionEndedEvent
    {
        public int characterInstanceId;
    }

    public struct InitCharacterOnGridEvent
    {
        public int characterId;
        public Vector2Int position;
    }

    public struct BattleEndedEvent
    {
        public bool playerWin;
    }

    public struct CharacterMovedEvent
    {
        public int characterInstanceId;
        public Vector2Int from;
        public Vector2Int to;
        public int distance;
        public List<Vector2Int> path;
    }

    public struct PlayerSelectMoveGridEvent
    {
        public Vector2Int position;
    }

    public struct PlayerChangeMoveModeEvent
    {
        public bool isMoveMode;
    }

    public struct PlayerChangeSkillCastModeEvent
    {
        public bool isSkillCastMode;
    }

    public struct PlayerHoverSkillCenterGridEvent
    {
        public Vector2Int? position;  // null 表示鼠标离开高亮区域
    }

    public struct PlayerSelectSkillCenterGridEvent
    {
        public Vector2Int position;
    }

    public struct CharacterMovedPerformEvent
    {
        public int performId;
        public int characterInstanceId;
        public Vector2Int from;
        public Vector2Int to;
        public int distance;
        public List<Vector2Int> path;
    }

    public struct CharacterMovedPerformEndEvent
    {
    }

    public struct SkillUsedPerformEvent
    {
        public int performId;
        public int casterInstanceId;
        public cfg.skill.Skill config;
        public Vector2Int position;
        public EDirection direction;
    }

    public struct CharacterDecHpPerformEvent
    {
        public int performId;
        public int characterInstanceId;
        public int prevHp;
        public int curHp;
    }

    public struct CharacterDeadPerformEvent
    {
        public int performId;
        public int characterInstanceId;
    }

    public struct ActionStartedPerformEvent
    {
        public int performId;
        public int characterInstanceId;
    }

    public struct BattleEndedPerformEvent
    {
        public int performId;
        public bool playerWin;
    }
}
