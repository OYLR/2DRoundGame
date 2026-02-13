using System;
using System.Threading.Tasks;
using GameCreator.Runtime.Common;
using UnityEngine;
using GameLogic.PuginsExtend.VisualScripting.Node;
using System.Reflection;
using GameFramework.UI;
using QFramework;

namespace GameCreator.Runtime.VisualScripting
{
    [Title("Hide UI Window")]
    [Description("Hide a UI window with the specified name")]

    [Category("UI/Hide UI Window")]

    [Parameter(
        "Window Name",
        "Name of the window to hide"
    )]

    [Keywords("UI", "Window", "Hide")]
    [Image(typeof(IconUIImage), ColorTheme.Type.Custom)]

    [Serializable]
    public class InstructionHideUIWindow : Instruction
    {
        [SerializeField] private HideUIWindowNode m_Node;

        protected override Task Run(Args args)
        {
            m_Node.HideWindow();
            return DefaultResult;
        }

        public override string Title =>
            $"Hide UI Window";
    }
}
