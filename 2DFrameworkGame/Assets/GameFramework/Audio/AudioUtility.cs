using UnityEngine;
using QFramework;
using GameFramework.Resource;

namespace GameFramework.Audio
{
    public interface IAudioUtility : IUtility
    {
        public void PlayAudio(string audioName);

        public IAudioItem CreateAudioItem(string audioName, MonoBehaviour script);
    }

    public class AudioUtility : IAudioUtility
    {
        public void PlayAudio(string audioName)
        {
            Framework.Interface.GetSystem<IAudioSystem>().PlayAudio(audioName);
        }

        public IAudioItem CreateAudioItem(string audioName, MonoBehaviour script)
        {
            if (!script.TryGetComponent<IResourceLoader>(out var loader))
            {
                loader = script.gameObject.AddComponent<ResourceLoader>();
            }
            return loader.GetAudioItem(audioName);

        }
    }

    public static class AudioUtilityExtensions
    {
        public static IAudioItem CreateAudioItem(this MonoBehaviour script, string audioName)
        {
            return Framework.Interface.GetUtility<IAudioUtility>().CreateAudioItem(audioName, script);
        }
    }
}