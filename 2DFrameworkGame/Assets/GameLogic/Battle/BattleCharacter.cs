using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using GameLogic;
using GameLogic.Character;
using GameLogic.Skill;
using GameLogic.Battle;
using GameLogic.Item;
using QFramework;
using TMPro;

namespace GameLogic.Battle
{
    public interface IBattleCharacter : IController
    {
        void InitBattleCharacter(int characterId);
        public void NotifyPerformFinished();
    }

    public class BattleCharacter : MonoBehaviour, IBattleCharacter
    {
        private const string ANIM_PARAM_IS_WALKING = "isWalking";
        private const string ANIM_PARAM_X = "x";
        private const string ANIM_PARAM_Y = "y";

        [SerializeField]
        private float _moveSpeed = 5f;
        [SerializeField]
        private Animator _animator;
        [SerializeField]
        private TextMeshPro _text;

        private int _characterId;
        private Coroutine _moveCoroutine;
        private int _pendingPerformId;

        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }

        public void InitBattleCharacter(int characterId)
        {
            _characterId = characterId;
        }

        private void Awake()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            _pendingPerformId = -1;
        }

        public void OnEnable()
        {
            this.RegisterEvent<CharacterMovedPerformEvent>(_OnCharacterMovedPerform);
            this.RegisterEvent<SkillUsedPerformEvent>(_OnSkillUsedPerform);
            this.RegisterEvent<CharacterDecHpPerformEvent>(_OnCharacterDecHpPerform);
            this.RegisterEvent<CharacterDeadPerformEvent>(_OnCharacterDeadPerform);
        }

        public void OnDisable()
        {
            this.UnRegisterEvent<CharacterMovedPerformEvent>(_OnCharacterMovedPerform);
            this.UnRegisterEvent<SkillUsedPerformEvent>(_OnSkillUsedPerform);
            this.UnRegisterEvent<CharacterDecHpPerformEvent>(_OnCharacterDecHpPerform);
            this.UnRegisterEvent<CharacterDeadPerformEvent>(_OnCharacterDeadPerform);

            if (_moveCoroutine != null)
            {
                StopCoroutine(_moveCoroutine);
                _moveCoroutine = null;
            }

            _SetWalking(false);
            _SetFacing(0, 0);

            _pendingPerformId = -1;
        }

        private void _OnCharacterMovedPerform(CharacterMovedPerformEvent e)
        {
            if (e.characterInstanceId != _characterId)
            {
                return;
            }

            if (_moveCoroutine != null)
            {
                StopCoroutine(_moveCoroutine);
                _moveCoroutine = null;
            }

            _moveCoroutine = StartCoroutine(_MoveAlongPath(e.path, e.to, e.performId));
        }

        private void _OnSkillUsedPerform(SkillUsedPerformEvent e)
        {
            if (e.casterInstanceId != _characterId)
            {
                return;
            }

            // 由 Animator 状态机的 StateMachineBehaviour 在动画结束时回调 NotifySkillPerformFinished。
            _pendingPerformId = e.performId;

            if (_animator == null || string.IsNullOrEmpty(e.config.AnimatorParamName))
            {
                NotifyPerformFinished();
                return;
            }

            _SetUseSkill(e.config, e.direction);
        }

        private void _OnCharacterDecHpPerform(CharacterDecHpPerformEvent e)
        {
            if (e.characterInstanceId != _characterId)
            {
                return;
            }

            _pendingPerformId = e.performId;

            _SetHurt(e.prevHp - e.curHp);
        }

        private void _OnCharacterDeadPerform(CharacterDeadPerformEvent e)
        {
            if (e.characterInstanceId != _characterId)
            {
                return;
            }

            _pendingPerformId = e.performId;

            _SetDead();
        }

        private IEnumerator _MoveAlongPath(List<Vector2Int> path, Vector2Int to, int performId)
        {
            var gridSystem = this.GetSystem<IBattleGridSystem>();

            if (_moveSpeed <= 0f)
            {
                transform.position = gridSystem.GetTileWorldPosition(to);
                this.SendCommand(new FinishBattlePerformCommand(performId));
                _moveCoroutine = null;
                yield break;
            }

            if (path == null || path.Count == 0)
            {
                _SetWalking(true);
                yield return _MoveToWorldPosition(gridSystem.GetTileWorldPosition(to));
                _SetWalking(false);
                _SetFacing(0, 0);
                this.SendCommand(new FinishBattlePerformCommand(performId));
                _moveCoroutine = null;
                yield break;
            }

            // turningPoints 通常包含起点与终点；这里按段移动，并在移动前更新面向
            _SetWalking(true);
            for (int i = 1; i < path.Count; i++)
            {
                var delta = path[i] - path[i - 1];
                _SetFacingFromDelta(delta);

                var waypoint = gridSystem.GetTileWorldPosition(path[i]);
                yield return _MoveToWorldPosition(waypoint);
            }

            // 防御性处理：若 path 的末尾不是 to，再补一段
            if (path[path.Count - 1] != to)
            {
                var delta = to - path[path.Count - 1];
                _SetFacingFromDelta(delta);
                yield return _MoveToWorldPosition(gridSystem.GetTileWorldPosition(to));
            }

            _SetWalking(false);

            this.SendCommand(new FinishBattlePerformCommand(performId));
            _moveCoroutine = null;
        }

        private IEnumerator _MoveToWorldPosition(Vector3 target)
        {
            const float EPSILON_SQR = 0.0001f;

            while ((transform.position - target).sqrMagnitude > EPSILON_SQR)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, _moveSpeed * Time.deltaTime);
                yield return null;
            }
        }

        private void _SetWalking(bool isWalking)
        {
            if (_animator == null)
            {
                return;
            }

            _animator.SetBool(ANIM_PARAM_IS_WALKING, isWalking);
        }

        private void _SetFacing(int x, int y)
        {
            if (_animator == null)
            {
                return;
            }

            _animator.SetFloat(ANIM_PARAM_X, x);
            _animator.SetFloat(ANIM_PARAM_Y, y);
        }

        private void _SetFacingFromDelta(Vector2Int delta)
        {
            int x = _ToDir(delta.x);
            int y = _ToDir(delta.y);

            // 保险：若出现对角线，强制选主轴
            if (x != 0 && y != 0)
            {
                if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                {
                    y = 0;
                }
                else
                {
                    x = 0;
                }
            }

            _SetFacing(x, y);
        }

        private int _ToDir(int v)
        {
            if (v > 0) return 1;
            if (v < 0) return -1;
            return 0;
        }

        private void _SetUseSkill(cfg.skill.Skill config, EDirection direction)
        {
            if (_animator == null)
            {
                return;
            }

            var dir = this.GetUtility<IBattleUtility>().DirectionToVector2Int(direction);
            _SetFacing(dir.x, dir.y);

            _animator.SetTrigger(config.AnimatorParamName);
        }

        private void _SetHurt(int damage)
        {
            if (_animator == null)
            {
                return;
            }

            _animator.SetTrigger("hurt");
            _text.text = $"<color=#FF0000>-{damage}</color>";
            _text.gameObject.SetActive(false);
            _text.gameObject.SetActive(true);
        }

        private void _SetDead()
        {
            if (_animator == null)
            {
                return;
            }

            _animator.SetTrigger("dead");
        }

        public void NotifyPerformFinished()
        {
            if (_pendingPerformId < 0)
            {
                return;
            }

            int performId = _pendingPerformId;
            _pendingPerformId = -1;

            this.SendCommand(new FinishBattlePerformCommand(performId));
        }
    }
}