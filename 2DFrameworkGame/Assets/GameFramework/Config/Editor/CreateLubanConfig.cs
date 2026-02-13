using System.Collections;
using System.Collections.Generic;
using System;
using UnityEditor;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace GameFramework.Config
{
    public class CreateLubanConfig
    {
        [MenuItem("LubanConfig/CreateConfig")]
        private static void _CreateLubanConfig()
        {
            string path = $"{Application.dataPath}/../LubanConfig/gen.bat";
            if (!File.Exists(path))
            {
                UnityEngine.Debug.Log("Luban gen.bat File Doesn't Exist!");
                return;
            }
            try
            {
                Process process = new Process();
                FileInfo fileInfo = new FileInfo(path);
                process.StartInfo.WorkingDirectory = fileInfo.Directory.FullName;
                process.StartInfo.FileName = fileInfo.Name;
                process.StartInfo.CreateNoWindow = false;
                process.Start();
                process.WaitForExit();
                process.Close();
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }
    }
}