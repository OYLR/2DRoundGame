using UnityEngine;
using GameLogic;
using GameLogic.Character;
using GameLogic.Skill;
using GameLogic.Battle;
using GameLogic.Item;
public class Test : MonoBehaviour
{
    public void Awake()
    {
        Logic.Interface.GetSystem<ICharacterSystem>().CreateCharacter(1, 1, 0, true);
        Logic.Interface.GetSystem<IBattleSystem>().StartBattle(1);
    }
}
