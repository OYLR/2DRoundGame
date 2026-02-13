using GameFramework;
using GameLogic.Battle;
using GameLogic.Buff;
using GameLogic.Character;
using GameLogic.Equipment;
using GameLogic.Input;
using GameLogic.Item;
using GameLogic.Skill;
using GameLogic.AI;
using QFramework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GameLogic
{
    public class Logic : Architecture<Logic>
    {
        protected override void Init()
        {
            RegisterUtility<ILogicUtility>(new LogicUtility());
            RegisterUtility<ICharacterUtility>(new CharacterUtility());
            RegisterUtility<IBattleUtility>(new BattleUtility());
            RegisterSystem<IInputSystem>(new InputSystem());
            RegisterSystem<IEquipmentSystem>(new EquipmentSystem());
            RegisterSystem<ICharacterSystem>(new CharacterSystem());
            RegisterSystem<IBattleGridSystem>(new BattleGridSystem());
            RegisterSystem<IBattleSystem>(new BattleSystem());
            RegisterSystem<IBattlePerformSystem>(new BattlePerformSystem());
            RegisterSystem<IBattlePlayerGridSystem>(new BattlePlayerGridSystem());
            RegisterSystem<IBuffSystem>(new BuffSystem());
            RegisterSystem<IItemSystem>(new ItemSystem());
            RegisterSystem<ISkillSystem>(new SkillSystem());
            RegisterSystem<IAISystem>(new AISystem());
        }
    }
}