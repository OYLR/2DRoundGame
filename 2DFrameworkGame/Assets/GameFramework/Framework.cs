using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;
using GameFramework.Config;
using GameFramework.Resource;
using GameFramework.UI;
using GameFramework.Util;
using GameFramework.Audio;

namespace GameFramework
{
    public class Framework : Architecture<Framework>
    {
        protected override void Init()
        {
            RegisterUtility<IGameObjectUtility>(new GameObjectUtility());
            RegisterUtility<IResourceUtility>(new ResourceUtility());
            RegisterUtility<IAudioUtility>(new AudioUtility());
            RegisterSystem<IConfigSystem>(new ConfigSystem());
            RegisterSystem<IResourceSystem>(new ResourceSystem());
            RegisterSystem<IGameObjectPoolSystem>(new GameObjectPoolSystem());
            RegisterSystem<IUISystem>(new UISystem());
            RegisterSystem<IAudioSystem>(new AudioSystem());
        }
    }
}
