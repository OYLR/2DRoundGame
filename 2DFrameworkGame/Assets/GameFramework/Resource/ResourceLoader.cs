using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;
using System.Threading.Tasks;
using GameFramework.Audio;

namespace GameFramework.Resource
{
    public interface IResourceLoader : IController
    {
        public Sprite GetSprite(string key);

        public Task<Sprite> GetSpriteAsync(string key);

        public Texture GetTexture(string key);

        public Task<Texture> GetTextureAsync(string key);

        public IAudioItem GetAudioItem(string audioName);
    }

    public class ResourceLoader : MonoBehaviour, IResourceLoader
    {
        private List<string> _resourceKeys = new List<string>();
        private List<IAudioItem> _audioItems = new List<IAudioItem>();

        public IArchitecture GetArchitecture()
        {
            return Framework.Interface;
        }

        public Sprite GetSprite(string key)
        {
            Sprite sprite = this.GetSystem<IResourceSystem>().Load<Sprite>(key);
            if (sprite != null)
            {
                _resourceKeys.Add(key);
            }
            return sprite;
        }

        public async Task<Sprite> GetSpriteAsync(string key)
        {
            Sprite sprite = await this.GetSystem<IResourceSystem>().LoadAsync<Sprite>(key);
            if (sprite != null)
            {
                _resourceKeys.Add(key);
            }
            return sprite;
        }

        public Texture GetTexture(string key)
        {
            Texture texture = this.GetSystem<IResourceSystem>().Load<Texture>(key);
            if (texture != null)
            {
                _resourceKeys.Add(key);
            }
            return texture;
        }

        public async Task<Texture> GetTextureAsync(string key)
        {
            Texture texture = await this.GetSystem<IResourceSystem>().LoadAsync<Texture>(key);
            if (texture != null)
            {
                _resourceKeys.Add(key);
            }
            return texture;
        }

        public IAudioItem GetAudioItem(string audioName)
        {
            IAudioItem audioItem = this.GetSystem<IAudioSystem>().CreateAudioItem(audioName);
            if (audioItem != null)
            {
                _audioItems.Add(audioItem);
            }
            return audioItem;
        }

        private void OnDestroy()
        {
            var resourceSystem = this.GetSystem<IResourceSystem>();
            for (int i = 0; i < _resourceKeys.Count; i++)
            {
                resourceSystem.Release(_resourceKeys[i]);
            }
            _resourceKeys.Clear();

            for (int i = 0; i < _audioItems.Count; i++)
            {
                _audioItems[i].Release();
            }
            _audioItems.Clear();
        }
    }
}