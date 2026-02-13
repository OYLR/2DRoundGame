using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System.IO;
using UnityEditor.ProjectWindowCallback;
using System.Text.RegularExpressions;
using System;
using System.Text;
using GameFramework.Util;

namespace GameFramework.UI
{
    public class EditorCreateLuaFile
    {
        [MenuItem("Assets/Create/Framework/Create UIWindow Script", false, 80)]
        public static void CreateLuaObject()
        {
            Texture2D Icon = EditorGUIUtility.IconContent("TextAsset Icon").image as Texture2D;
            ProjectWindowUtil.StartNameEditingIfProjectWindowExists(0,
                ScriptableObject.CreateInstance<CreateUIWindowScriptAsset>(),
                AssetFileUtil.GetAssetSelectPathOrFallback() + "/NewUIWindow.cs", Icon,
                "Assets/GameFramework/UI/Editor/UIWindow.cs.txt");
        }
    }

    class CreateUIWindowScriptAsset : EndNameEditAction
    {
        public override void Action(int instanceId, string pathName, string resourceFile)
        {
            string fileName = Path.GetFileNameWithoutExtension(pathName);
            UnityEngine.Object window = CreateScriptAssetFromTemplate(pathName, resourceFile, fileName);
            ProjectWindowUtil.ShowCreatedAsset(window);
            string wrapperName = Path.GetDirectoryName(pathName) + "/" + Path.GetFileNameWithoutExtension(pathName) + "Wrapper.cs";
            string wrapperTemplateName = Path.GetDirectoryName(resourceFile) + "/UIWindowWrapper.cs.txt";
            UnityEngine.Object wrapper = CreateScriptAssetFromTemplate(wrapperName, wrapperTemplateName, fileName);
            ProjectWindowUtil.ShowCreatedAsset(wrapper);
            string controllerName = Path.GetDirectoryName(pathName) + "/" + Path.GetFileNameWithoutExtension(pathName) + "Controller.cs";
            string controllerTemplateName = Path.GetDirectoryName(resourceFile) + "/UIWindowController.cs.txt";
            UnityEngine.Object controller = CreateScriptAssetFromTemplate(controllerName, controllerTemplateName, fileName);
            ProjectWindowUtil.ShowCreatedAsset(controller);
        }

        internal static UnityEngine.Object CreateScriptAssetFromTemplate(string pathName, string resourceFile, string replaceStr)
        {
            string fullPath = Path.GetFullPath(pathName);
            StreamReader streamReader = new StreamReader(resourceFile);
            string text = streamReader.ReadToEnd();
            streamReader.Close();
            text = Regex.Replace(text, "#SCRIPTNAME#", replaceStr);
            bool encoderShouldEmitUTF8Identifier = false;
            bool throwOnInvalidBytes = false;
            UTF8Encoding encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier, throwOnInvalidBytes);
            bool append = false;
            StreamWriter streamWriter = new StreamWriter(fullPath, append, encoding);
            streamWriter.Write(text);
            streamWriter.Close();
            AssetDatabase.ImportAsset(pathName);
            return AssetDatabase.LoadAssetAtPath(pathName, typeof(UnityEngine.Object));
        }
    }
}