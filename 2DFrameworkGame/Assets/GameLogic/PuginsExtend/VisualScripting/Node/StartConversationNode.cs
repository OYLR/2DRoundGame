using System;
using System.Threading.Tasks;
using GameCreator.Runtime.Common;
using UnityEngine;
using PixelCrushers.DialogueSystem;
using UniRx;
using QFramework;

namespace GameLogic.PuginsExtend.VisualScripting.Node
{
    public interface IStartConversationNode : IController
    {
        public Task StartConversation(string conversationName, bool waitConversationEnd);
    }

    public class StartConversationNode : MonoBehaviour, IStartConversationNode
    {
        private bool _isConversationEnd = true;

        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }

        public async Task StartConversation(string conversationName, bool waitConversationEnd)
        {
            _isConversationEnd = false;
            DialogueManager.StartConversation(conversationName, this.transform);
            if (waitConversationEnd)
            {
                await Observable.EveryUpdate()
                    .Where(_ => _isConversationEnd)
                    .First()
                    .ToTask();
            }
        }

        private void OnConversationEnd()
        {
            _isConversationEnd = true;
        }
    }
}