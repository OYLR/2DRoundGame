using System;
using System.Threading.Tasks;
using GameCreator.Runtime.Common;
using UnityEngine;
using GameLogic.PuginsExtend.VisualScripting.Node;
using System.Reflection;
using GameFramework.UI;
using QFramework;
using UniRx;
using GameFramework;

namespace GameCreator.Runtime.VisualScripting
{
    [Title("Wait UI Window Hide")]
    [Description("Wait a UI window to hide with the specified name")]

    [Category("UI/Wait UI Window Hide")]

    [Parameter(
        "Window Name",
        "Name of the window to wait for hiding"
    )]

    [Keywords("UI", "Window", "Hide", "Wait")]
    [Image(typeof(IconUIImage), ColorTheme.Type.Custom)]

    [Serializable]
    public class InstructionWaitUIWindowHide : Instruction
    {
        [SerializeField] private PropertyGetString m_WindowName = GetStringString.Create;

        protected override async Task Run(Args args)
        {
            IUISystem uiSystem = Framework.Interface.GetSystem<IUISystem>();
            await Observable.EveryUpdate()
                .Where(_ => !uiSystem.IsWindowActive(m_WindowName.Get(args)))
                .First()
                .ToTask();
        }

        public override string Title =>
            $"Wait UI Window {m_WindowName.ToString()} Hide";
    }
}
