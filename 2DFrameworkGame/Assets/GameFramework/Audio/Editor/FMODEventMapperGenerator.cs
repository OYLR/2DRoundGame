using UnityEngine;
using UnityEditor;
using FMODUnity;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GameFramework.Audio
{
    public class FMODEventMapperGenerator
    {
        [MenuItem("Resources/Generate FMOD Events Mapper", false, 2)]
        public static void GenerateFMODEventsMapper()
        {
            Dictionary<string, string> eventsMapper = new Dictionary<string, string>(500);

            foreach (var e in EventManager.Events)
            {
                string[] eventPath = e.Path.TrimEnd().Split('/');
                string eventName = eventPath[^1];
                if (eventsMapper.TryGetValue(eventName, out string name))
                {
                    Debug.LogError($"FMOD 存在重复的事件名: {e.Path}, {name}");
                }
                else
                {
                    eventsMapper.Add(eventName, e.Path);
                }
            }

            string path = Application.dataPath + "/Resources/FMODEventMapper.txt";
            _GenerateMapper(path, eventsMapper);
            Debug.Log($"生成EventMapper 完成 -> {path}");
        }

        private static void _GenerateMapper(string filePath, Dictionary<string, string> data)
        {
            FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Read);
            StreamWriter sw = new StreamWriter(fs);
            foreach (var kv in data)
            {
                sw.WriteLine($"{kv.Key}\t{kv.Value}");
            }
            sw.Close();
            fs.Close();
            AssetDatabase.Refresh();
        }
    }
}