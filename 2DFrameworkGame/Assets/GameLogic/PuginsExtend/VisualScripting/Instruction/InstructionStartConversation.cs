using System;
using System.Threading.Tasks;
using GameCreator.Runtime.Common;
using UnityEngine;
using GameLogic.PuginsExtend.VisualScripting.Node;
using GameCreator.Runtime.Dialogue;

namespace GameCreator.Runtime.VisualScripting
{
    [Title("Start Conversation")]
    [Description("Starts a conversation with the specified name")]

    [Category("Dialogue System/Start Conversation")]

    [Parameter(
        "Conversation Name",
        "Name of the conversation to start"
    )]
    [Parameter(
        "Node",
        "The node that starts the conversation"
    )]
    [Parameter(
        "Wait Conversation End",
        "Whether to wait for the conversation to end before continuing execution"
    )]

    [Keywords("Conversation", "DialogueSystem", "Start")]
    [Image(typeof(IconNodeText), ColorTheme.Type.Custom)]

    [Serializable]
    public class InstructionStartConversation : Instruction
    {
        [SerializeField] private PropertyGetString m_ConversationName = GetStringString.Create;
        [SerializeField] private StartConversationNode m_Node;
        [SerializeField] private PropertyGetBool m_WaitConversationEnd = new PropertyGetBool(false);

        protected override async Task Run(Args args)
        {
            await m_Node.StartConversation(m_ConversationName.Get(args), m_WaitConversationEnd.Get(args));
        }

        public override string Title =>
            $"Start Conversation {this.m_ConversationName.ToString()}";
    }
}
