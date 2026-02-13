using System;
using System.Collections.Generic;
using GameLogic.Buff;
using GameLogic.Equipment;
using QFramework;
using Unity.VisualScripting.Antlr3.Runtime.Misc;
using UnityEngine;

namespace GameLogic.Character
{
    public interface ICharacterSystem : ISystem
    {
        List<ICharacterRuntimeData> GetAllCharacters();
        int CreateCharacter(int characterId, int level, int exp, bool isTeammate);
        bool TryGetCharacter(int characterInstanceId, out ICharacterRuntimeData character);
        bool TryGetTeammateByCharacterId(int characterId, out ICharacterRuntimeData character);
        void AddExp(int characterInstanceId, int deltaExp);
        void RegisterStatsModifierProvider(int characterInstanceId, StatsModifierProviderBase provider);
        void UnregisterStatsModifierProvider(int characterInstanceId, StatsModifierProviderBase provider);
        void SetHp(int characterInstanceId, int hp);
        void SetMp(int characterInstanceId, int mp);
        void SetStamina(int characterInstanceId, int stamina);
        void AddHp(int characterInstanceId, int deltaHp);
        void DecHp(int characterInstanceId, int deltaHp);
        void AddMp(int characterInstanceId, int deltaMp);
        void DecMp(int characterInstanceId, int deltaMp);
        void AddStamina(int characterInstanceId, int deltaStamina);
        void DecStamina(int characterInstanceId, int deltaStamina);
    }

    public partial class CharacterSystem : AbstractSystem, ICharacterSystem
    {
        private Dictionary<int, RuntimeData> _characters;
        private Dictionary<int, RuntimeData> _teammates;
        private int _nextInstanceId;

        protected override void OnInit()
        {
            _characters = new Dictionary<int, RuntimeData>();
            _teammates = new Dictionary<int, RuntimeData>();
            _nextInstanceId = 0;

            // 监听角色数据变化事件，重算属性
            this.RegisterEvent<NotifyUpdateFinalStatsEvent>(_OnUpdateFinalStats);
            this.RegisterEvent<UpdateEquipmentStatsEvent>(_OnUpdateEquipmentStatsEvent);
        }

        protected override void OnDeinit()
        {
            // 取消注册事件
            this.UnRegisterEvent<NotifyUpdateFinalStatsEvent>(_OnUpdateFinalStats);
            this.UnRegisterEvent<UpdateEquipmentStatsEvent>(_OnUpdateEquipmentStatsEvent);

            // 清理角色数据
            _characters?.Clear();
            _characters = null;

            this.GetUtility<ILogicUtility>().Log("CharacterSystem", "CharacterSystem", "已卸载。");
        }

        private void _OnUpdateFinalStats(NotifyUpdateFinalStatsEvent e)
        {
            var characterData = e.characterData as RuntimeData;
            characterData.RecalculateFinalStats();
        }

        private void _OnUpdateEquipmentStatsEvent(UpdateEquipmentStatsEvent e)
        {
            if (!_characters.TryGetValue(e.characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"_OnUpdateEquipmentStatsEvent 失败，找不到角色实例 ID={e.characterInstanceId}。");
                return;
            }
            character.EquipmentStatsProvider.UpdateModifierAndSendEvent();
        }

        public List<ICharacterRuntimeData> GetAllCharacters()
        {
            return new List<ICharacterRuntimeData>(_characters.Values);
        }

        public int CreateCharacter(int characterId, int level, int exp, bool isTeammate)
        {
            int id = _nextInstanceId++;
            var character = new RuntimeData(id, characterId, level, exp, isTeammate);
            _characters.Add(id, character);
            if (isTeammate)
            {
                _teammates.Add(characterId, character);
            }
            return id;
        }

        public bool TryGetCharacter(int characterInstanceId, out ICharacterRuntimeData character)
        {
            _characters.TryGetValue(characterInstanceId, out var runtimeData);
            character = runtimeData;
            return runtimeData != null;
        }

        public bool TryGetTeammateByCharacterId(int characterId, out ICharacterRuntimeData character)
        {
            _teammates.TryGetValue(characterId, out var runtimeData);
            character = runtimeData;
            return runtimeData != null;
        }

        public void AddExp(int characterInstanceId, int deltaExp)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"AddExp 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            int prevLevel = character.Level;
            character.AddExp(deltaExp);
            int curLevel = character.Level;
            if (curLevel > prevLevel)
            {
                // 升级需要刷新基础属性
                character.BaseStatsProvider.UpdateModifierAndSendEvent();
            }
        }

        public void RegisterStatsModifierProvider(int characterInstanceId, StatsModifierProviderBase provider)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"RegisterStatsModifierProvider 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            character.RegisterStatsModifierProvider(provider);
        }

        public void UnregisterStatsModifierProvider(int characterInstanceId, StatsModifierProviderBase provider)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"UnregisterStatsModifierProvider 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            character.UnregisterStatsModifierProvider(provider);
        }

        public void SetHp(int characterInstanceId, int hp)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"SetHp 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            character.SetHp(hp);
        }

        public void SetMp(int characterInstanceId, int mp)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"SetMp 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            character.SetMp(mp);
        }

        public void SetStamina(int characterInstanceId, int stamina)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"SetStamina 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            character.SetStamina(stamina);
        }

        public void AddHp(int characterInstanceId, int deltaHp)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"AddHp 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            character.SetHp(character.Hp + deltaHp);
        }

        public void DecHp(int characterInstanceId, int deltaHp)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"DecHp 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            int prevHp = character.Hp;
            character.SetHp(character.Hp - deltaHp);
            this.SendEvent(new CharacterDecHpEvent
            {
                characterInstanceId = characterInstanceId,
                prevHp = prevHp,
                curHp = character.Hp,
            });

            if (character.Hp <= 0)
            {
                // 触发角色死亡事件
                this.SendEvent(new CharacterDeadEvent
                {
                    characterInstanceId = characterInstanceId,
                });
            }
        }

        public void AddMp(int characterInstanceId, int deltaMp)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"AddMp 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            character.SetMp(character.Mp + deltaMp);
        }

        public void DecMp(int characterInstanceId, int deltaMp)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"DecMp 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            character.SetMp(character.Mp - deltaMp);
        }

        public void AddStamina(int characterInstanceId, int deltaStamina)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"AddStamina 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            character.SetStamina(character.Stamina + deltaStamina);
        }

        public void DecStamina(int characterInstanceId, int deltaStamina)
        {
            if (!_characters.TryGetValue(characterInstanceId, out var character))
            {
                Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterSystem", "CharacterSystem", $"DecStamina 失败，找不到角色实例 ID={characterInstanceId}。");
                return;
            }
            character.SetStamina(character.Stamina - deltaStamina);
        }
    }
}
