using UnityEngine;
using QFramework;
using FMODUnity;
using System.Collections.Generic;
using FMOD.Studio;
using FMOD;
using GameFramework.Resource;

namespace GameFramework.Audio
{
    public interface IAudioSystem : ISystem
    {
        public void PlayAudio(string audioName);

        public IAudioItem CreateAudioItem(string audioName);
    }

    public interface IAudioItem
    {
        public bool Start();

        public bool Stop(bool immediateCutOff);

        public bool Pause();

        public bool SetVolume(float volume);

        public bool Release();
    }

    public class AudioSystem : AbstractSystem, IAudioSystem
    {
        private Dictionary<string, string> _eventMapper;

        protected override void OnInit()
        {
            _LoadFMODEventMapper();
        }

        protected override void OnDeinit()
        {
            // 清理 FMOD 事件映射
            _eventMapper?.Clear();
            _eventMapper = null;
            
            UnityEngine.Debug.Log("AudioSystem: 已卸载。");
        }

        public void PlayAudio(string audioName)
        {
            if (!_eventMapper.TryGetValue(audioName, out string fmodEventPath))
            {
                UnityEngine.Debug.LogError($"AudioSystem cannot find FMOD event for audio: {audioName}");
                return;
            }
            RuntimeManager.PlayOneShot(fmodEventPath);
        }

        public IAudioItem CreateAudioItem(string audioName)
        {
            if (!_eventMapper.TryGetValue(audioName, out string fmodEventPath))
            {
                UnityEngine.Debug.LogError($"AudioSystem cannot find FMOD event for audio: {audioName}");
                return null;
            }
            var instance = new AudioItem(RuntimeManager.CreateInstance(fmodEventPath));
            return instance;
        }

        private void _LoadFMODEventMapper()
        {
            _eventMapper = new Dictionary<string, string>();
            TextAsset eventMapperAsset = this.GetUtility<IResourceUtility>().GetTextAsset("FMODEventMapper.txt");
            if (eventMapperAsset == null)
            {
                UnityEngine.Debug.LogError("AudioSystem cannot find FMODEventMapper.txt!");
                return;
            }
            string[] lines = eventMapperAsset.text.Split('\n');
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] parts = line.Split('\t');
                if (parts.Length != 2)
                {
                    UnityEngine.Debug.LogError("FMODEventMapper.txt content error: " + line);
                    continue;
                }
                _eventMapper[parts[0]] = parts[1].TrimEnd('\r');
            }
        }

        public class AudioItem : IAudioItem
        {
            private EventInstance _instance;

            public AudioItem(EventInstance instance)
            {
                _instance = instance;
            }

            public bool Start()
            {
                if (_instance.isValid())
                {
                    return _instance.start() == RESULT.OK;
                }
                return false;
            }

            public bool Stop(bool immediateCutOff)
            {
                if (_instance.isValid())
                {
                    if (immediateCutOff)
                    {
                        return _instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE) == RESULT.OK;
                    }
                    return _instance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT) == RESULT.OK;
                }
                return false;
            }

            public bool Pause()
            {
                if (_instance.isValid())
                {
                    return _instance.setPaused(true) == RESULT.OK;
                }
                return false;
            }

            public bool SetVolume(float volume)
            {
                if (_instance.isValid())
                {
                    return _instance.setVolume(volume) == RESULT.OK;
                }
                return false;
            }

            public bool Release()
            {
                if (_instance.isValid())
                {
                    return _instance.release() == RESULT.OK;
                }

                return false;
            }
        }
    }
}