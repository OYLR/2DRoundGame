using GameLogic.Character;
using UnityEngine;

namespace GameLogic.Buff
{
    public class CharacterStatPermyriadBuffBehaviour : BuffBehaviorBase
    {
        public override void OnAdded(BuffInstance context)
        {
            context.BuffStatsProvider = new LubanBuffStatsProvider(context.CharacterData, context.BuffConfig);
            Logic.Interface.SendCommand(new RegisterStatsModifierProviderCommand(
                characterInstanceId: context.CharacterData.InstanceId,
                statsModifierProvider: context.BuffStatsProvider
            ));
        }

        public override void OnExpired(BuffInstance context)
        {
            _RemoveStatProvider(context);
        }

        public override void OnRemoved(BuffInstance context)
        {
            _RemoveStatProvider(context);
        }
        
        private void _RemoveStatProvider(BuffInstance context)
        {
            if (context.BuffStatsProvider == null)
            {
                return;
            }
            Logic.Interface.SendCommand(new UnregisterStatsModifierProviderCommand(
                characterInstanceId: context.CharacterData.InstanceId,
                statsModifierProvider: context.BuffStatsProvider
            ));
            context.BuffStatsProvider = null;
        }
    }   
}