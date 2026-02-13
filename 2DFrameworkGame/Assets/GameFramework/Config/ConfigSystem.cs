using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using QFramework;
using Luban;

namespace GameFramework.Config
{
    interface IConfigSystem : ISystem
    {
        cfg.Tables GetTables();
    }

    public class ConfigSystem : AbstractSystem, IConfigSystem
    {
        private cfg.Tables _tables;

        protected override void OnInit()
        {
            _tables = new cfg.Tables(LoadByteBuf);
        }

        protected override void OnDeinit()
        {
            // 清理配置表引用
            _tables = null;
            
            Debug.Log("ConfigSystem: 已卸载。");
        }

        public cfg.Tables GetTables()
        {
            return _tables;
        }

        private static ByteBuf LoadByteBuf(string file)
        {
            var textAsset = Resources.Load<TextAsset>($"Config/{file}");
            if (textAsset == null)
            {
                throw new FileNotFoundException(
                    $"Cannot load Luban config bytes from Resources. " +
                    $"Expected TextAsset at Resources path: Config/{file} (e.g. Assets/Resources/Config/{file}.bytes)");
            }
            return new ByteBuf(textAsset.bytes);
        }
    }
}