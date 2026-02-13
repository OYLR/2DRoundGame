using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.IO;
using GameFramework.Audio;

namespace GameFramework.Resource
{
    public class CollectResources
    {
        private const string META_EXT = ".meta";

        [MenuItem("Resources/Collect", false, 1)]
        private static void _CollectResources()
        {
            string path = $"{Application.dataPath}/Resources";
            string filePath = path + "/Resources.txt";
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
            FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Read);
            StreamWriter sw = new StreamWriter(fs);
            HashSet<string> keySet = new();
            path = path.Replace("/", "\\");
            _SearchDirectory(path, sw, keySet, path);
            sw.Close();
            fs.Close();
            AssetDatabase.Refresh();
        }

        [MenuItem("Resources/Collect All Resources", false, 100)]
        private static void _CollectAllResources()
        {
            FMODEventMapperGenerator.GenerateFMODEventsMapper();
            _CollectResources();
        }

        private static void _SearchDirectory(string path, StreamWriter sw, HashSet<string> keySet, string rootPath)
        {
            string[] files = Directory.GetFiles(path);
            for (int i = 0; i < files.Length; i++)
            {
                string fullPath = files[i];
                string directory = Path.GetDirectoryName(fullPath);
                string fileName = Path.GetFileNameWithoutExtension(fullPath);
                string fullFileName = Path.GetFileName(fullPath);
                string ext = Path.GetExtension(fullPath);
                if (ext != META_EXT)
                {
                    if (keySet.Contains(fullFileName))
                    {
                        Debug.LogError("CollectResource failed, key is duplicated: " + fullPath);
                    }
                    else
                    {
                        directory = directory.Replace(rootPath, "");
                        directory = directory.Trim('\\');
                        if (!string.IsNullOrEmpty(directory))
                        {
                            directory += "\\";
                        }
                        directory = directory.Replace("\\", "/");
                        sw.WriteLine(string.Format("{0}\t{1}\t{2}", fileName, ext, directory));
                        keySet.Add(fullFileName);
                    }
                }
            }
            string[] directories = Directory.GetDirectories(path);
            for (int i = 0; i < directories.Length; i++)
            {
                _SearchDirectory(directories[i], sw, keySet, rootPath);
            }
        }
    }
}