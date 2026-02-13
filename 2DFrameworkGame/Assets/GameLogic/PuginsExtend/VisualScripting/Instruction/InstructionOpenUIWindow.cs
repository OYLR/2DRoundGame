using System;
using System.Threading.Tasks;
using GameCreator.Runtime.Common;
using UnityEngine;
using GameLogic.PuginsExtend.VisualScripting.Node;
using System.Reflection;
using GameFramework.UI;

namespace GameCreator.Runtime.VisualScripting
{
    [Title("Open UI Window")]
    [Description("Open a UI window with the specified name and parameters")]

    [Category("UI/Open UI Window")]

    [Parameter(
        "Window Name",
        "Name of the window to open"
    )]

    [Keywords("UI", "Window", "Open")]
    [Image(typeof(IconUIImage), ColorTheme.Type.Custom)]

    [Serializable]
    public class InstructionOpenUIWindow : Instruction
    {
        [SerializeField] private OpenUIWindowNode m_Node;
        [SerializeField] private PropertyGetBool m_IsAsync = new PropertyGetBool(true);

        protected override async Task Run(Args args)
        {
            await m_Node.OpenWindow(m_IsAsync.Get(args));
        }

        public override string Title =>
            $"Open UI Window";
    }
}
