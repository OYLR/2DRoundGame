using System;
using System.Threading.Tasks;
using GameCreator.Runtime.Common;
using UnityEngine;
using GameLogic.PuginsExtend.VisualScripting.Node;
using System.Reflection;
using GameFramework.UI;
using QFramework;
using GameFramework;
using GameFramework.Audio;

namespace GameCreator.Runtime.VisualScripting
{
    [Title("Play Audio")]
    [Description("Play an audio clip with the specified name")]

    [Category("Audio/Play Audio")]

    [Parameter(
        "Audio Name",
        "Name of the audio to play"
    )]

    [Keywords("Audio", "Play")]
    [Image(typeof(IconMusicNote), ColorTheme.Type.Custom)]

    [Serializable]
    public class InstructionPlayAudio : Instruction
    {
        [SerializeField]
        private PropertyGetString m_AudioName = new PropertyGetString("");

        protected override Task Run(Args args)
        {
            string audioName = m_AudioName.Get(args);
            Framework.Interface.GetSystem<IAudioSystem>().PlayAudio(audioName);
            return DefaultResult;
        }

        public override string Title =>
            $"Play Audio {this.m_AudioName.ToString()}";
    }
}
