using UnityEngine;
using QFramework;
using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.Config;

namespace GameLogic.Character
{
    interface ICharacterUtility : IUtility
    {
        public int GetCharacterMaxLevel(int characterId);

        /// <summary>
        /// 获取角色在指定等级拥有的技能ID列表
        /// </summary>
        /// <param name="characterId">角色ID</param>
        /// <param name="level">等级</param>
        /// <returns>技能ID列表，如果没有找到则返回空列表</returns>
        List<int> GetCharacterSkills(int characterId, int level);

        /// <summary>
        /// 计算最终伤害值
        /// </summary>
        /// <param name="attackInfo">攻击信息</param>
        /// <returns>最终伤害值</returns>
        int CalculateDamage(AttackInfo attackInfo);
    }

    public class CharacterUtility : ICharacterUtility
    {
        private readonly Dictionary<int, int> _characterMaxLevelMap = new Dictionary<int, int>();
        private readonly Dictionary<(int, int), List<int>> _characterSkillMap = new Dictionary<(int, int), List<int>>();

        public CharacterUtility()
        {
            _InitCharacterMaxLevels();
            _InitCharacterSkills();
        }

        private void _InitCharacterMaxLevels()
        {
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var tbCharacterLevelStats = tables.TbCharacterLevelStats;
            foreach (var data in tbCharacterLevelStats.DataList)
            {
                if (_characterMaxLevelMap.TryGetValue(data.Id, out var maxLevel))
                {
                    if (data.Level > maxLevel)
                    {
                        _characterMaxLevelMap[data.Id] = data.Level;
                    }
                }
                else
                {
                    _characterMaxLevelMap[data.Id] = data.Level;
                }
            }
        }

        private void _InitCharacterSkills()
        {
            var tables = Framework.Interface.GetSystem<IConfigSystem>().GetTables();
            var tbCharacterLevelSkills = tables.TbCharacterLevelSkills;
            
            // 先找出所有角色ID和它们的最大等级（从技能表中）
            var characterMaxLevels = new Dictionary<int, int>();
            foreach (var skillData in tbCharacterLevelSkills.DataList)
            {
                if (characterMaxLevels.TryGetValue(skillData.Id, out var maxLevel))
                {
                    if (skillData.Level > maxLevel)
                    {
                        characterMaxLevels[skillData.Id] = skillData.Level;
                    }
                }
                else
                {
                    characterMaxLevels[skillData.Id] = skillData.Level;
                }
            }
            
            // 为每个角色的每个等级构建技能列表
            foreach (var characterPair in characterMaxLevels)
            {
                int characterId = characterPair.Key;
                int maxLevel = characterPair.Value;
                
                var currentSkills = new HashSet<int>();
                
                for (int level = 1; level <= maxLevel; level++)
                {
                    // 获取该等级的技能变化
                    var levelData = tbCharacterLevelSkills.Get(characterId, level);
                    if (levelData != null)
                    {
                        // 添加新获得的技能
                        foreach (var gainSkillId in levelData.GainSkillIds)
                        {
                            currentSkills.Add(gainSkillId);
                        }
                        
                        // 移除失去的技能
                        foreach (var loseSkillId in levelData.LoseSkillIds)
                        {
                            currentSkills.Remove(loseSkillId);
                        }
                    }
                    
                    // 保存当前等级的技能列表（即使为空也保存）
                    _characterSkillMap[(characterId, level)] = new List<int>(currentSkills);
                }
            }
        }

        public int GetCharacterMaxLevel(int characterId)
        {
            if (_characterMaxLevelMap.TryGetValue(characterId, out var maxLevel))
            {
                return maxLevel;
            }

            Logic.Interface.GetUtility<ILogicUtility>().LogError("CharacterUtility", "ConfigSystem", $"Character ID {characterId} 没找到。");
            return 1;
        }

        /// <summary>
        /// 获取角色在指定等级拥有的技能ID列表
        /// </summary>
        /// <param name="characterId">角色ID</param>
        /// <param name="level">等级</param>
        /// <returns>技能ID列表，如果没有找到则返回空列表</returns>
        public List<int> GetCharacterSkills(int characterId, int level)
        {
            if (_characterSkillMap.TryGetValue((characterId, level), out var skills))
            {
                return skills;
            }

            // 如果没有找到技能列表，返回空列表（而不是报错，因为某些角色/等级可能没有技能）
            return new List<int>();
        }

        /// <summary>
        /// 计算最终伤害值
        /// 公式：基础伤害 + 攻击力 - 防御力 * 0.5
        /// </summary>
        /// <param name="attackInfo">攻击信息</param>
        /// <returns>最终伤害值</returns>
        public int CalculateDamage(AttackInfo attackInfo)
        {
            if (attackInfo == null)
            {
                var logicUtility = Logic.Interface.GetUtility<ILogicUtility>();
                logicUtility.LogWarning("CombatUtility", "Logic", "AttackInfo 为 null，返回默认伤害值 0");
                return 0;
            }

            if (attackInfo.AttackerData == null || attackInfo.TargetData == null)
            {
                return 0;
            }

            // 根据伤害类型获取对应的攻击力和防御力
            int attackValue = attackInfo.DamageType == cfg.AttackType.Physical
                ? attackInfo.AttackerData.FinalStats.PhysicalAttack
                : attackInfo.AttackerData.FinalStats.MagicAttack;

            int defenseValue = attackInfo.DamageType == cfg.AttackType.Physical
                ? attackInfo.TargetData.FinalStats.PhysicalDefense
                : attackInfo.TargetData.FinalStats.MagicDefense;

            // 简单的伤害公式：基础伤害 + 攻击力 - 防御力 * 0.5
            int finalDamage = attackInfo.BaseDamage + attackValue - (int)(defenseValue * 0.5f);

            // 至少造成 1 点伤害
            return Mathf.Max(1, finalDamage);
        }
    }
}