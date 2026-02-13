using UnityEngine;
using QFramework;

namespace GameLogic.UI
{
    public interface IUIWindowController : IController
    {
        
    }

    public class UIWindowController : MonoBehaviour, IUIWindowController
    {
        public IArchitecture GetArchitecture()
        {
            return Logic.Interface;
        }
    }
}