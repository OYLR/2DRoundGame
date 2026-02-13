using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using QFramework;
using System.Threading.Tasks;

namespace GameFramework.Resource
{
    interface IResourceUtility : IUtility
    {
        public GameObject Instantiate(string key, Transform parent = null, bool isFromPool = false);
        public Task<GameObject> InstantiateAsync(string key, Transform parent = null, bool isFromPool = false);
        public void DestroyGameObject(GameObject obj);
        public TextAsset GetTextAsset(string key);
        public Sprite GetSprite(string key, MonoBehaviour script);
        public Task<Sprite> GetSpriteAsync(string key, MonoBehaviour script);
        public Texture GetTexture(string key, MonoBehaviour script);
        public Task<Texture> GetTextureAsync(string key, MonoBehaviour script);
    }

    public class ResourceUtility : IResourceUtility
    {
        public GameObject Instantiate(string key, Transform parent = null, bool isFromPool = false)
        {
            GameObject obj = Framework.Interface.GetSystem<IGameObjectPoolSystem>().GetGameObject(key, isFromPool);
            if (obj != null)
            {
                obj.transform.SetParent(parent);
            }
            obj.transform.localPosition = Vector3.zero;
            obj.transform.localRotation = Quaternion.identity;
            obj.transform.localScale = Vector3.one;
            return obj;
        }

        public async Task<GameObject> InstantiateAsync(string key, Transform parent = null, bool isFromPool = false)
        {
            GameObject obj = await Framework.Interface.GetSystem<IGameObjectPoolSystem>().GetGameObjectAsync(key, isFromPool);
            if (obj != null)
            {
                obj.transform.SetParent(parent);
            }
            obj.transform.localPosition = Vector3.zero;
            obj.transform.localRotation = Quaternion.identity;
            obj.transform.localScale = Vector3.one;
            return obj;
        }

        public void DestroyGameObject(GameObject obj)
        {
            Framework.Interface.GetSystem<IGameObjectPoolSystem>().ReleaseGameObject(obj);
        }

        public TextAsset GetTextAsset(string key)
        {
            return Framework.Interface.GetSystem<IResourceSystem>().Load<TextAsset>(key);
        }

        public Sprite GetSprite(string key, MonoBehaviour script)
        {
            if (!script.TryGetComponent<IResourceLoader>(out var loader))
            {
                loader = script.gameObject.AddComponent<ResourceLoader>();
            }
            return loader.GetSprite(key);
        }

        public async Task<Sprite> GetSpriteAsync(string key, MonoBehaviour script)
        {
            if (!script.TryGetComponent<IResourceLoader>(out var loader))
            {
                loader = script.gameObject.AddComponent<ResourceLoader>();
            }
            return await loader.GetSpriteAsync(key);
        }

        public Texture GetTexture(string key, MonoBehaviour script)
        {
            if (!script.TryGetComponent<IResourceLoader>(out var loader))
            {
                loader = script.gameObject.AddComponent<ResourceLoader>();
            }
            return loader.GetTexture(key);
        }

        public async Task<Texture> GetTextureAsync(string key, MonoBehaviour script)
        {
            if (!script.TryGetComponent<IResourceLoader>(out var loader))
            {
                loader = script.gameObject.AddComponent<ResourceLoader>();
            }
            return await loader.GetTextureAsync(key);
        }
    }

    public static class ResourceUtilityExtensions
    {
        public static Sprite GetSprite(this MonoBehaviour script, string key)
        {
            return Framework.Interface.GetUtility<IResourceUtility>().GetSprite(key, script);
        }

        public static Task<Sprite> GetSpriteAsync(this MonoBehaviour script, string key)
        {
            return Framework.Interface.GetUtility<IResourceUtility>().GetSpriteAsync(key, script);
        }

        public static Texture GetTexture(this MonoBehaviour script, string key)
        {
            return Framework.Interface.GetUtility<IResourceUtility>().GetTexture(key, script);
        }

        public static Task<Texture> GetTextureAsync(this MonoBehaviour script, string key)
        {
            return Framework.Interface.GetUtility<IResourceUtility>().GetTextureAsync(key, script);
        }
    }
}
