using UnityEngine;
using System;

namespace GameFramework.Util
{
    [Serializable]
    public class InterfaceReference<TInterface> where TInterface : class
    {
        [SerializeField]
        private UnityEngine.Object _target;

        public TInterface Value => _target as TInterface;

        public UnityEngine.Object Target => _target;

        public InterfaceReference() { }

        public InterfaceReference(TInterface target)
        {
            _target = target as UnityEngine.Object;
        }

        public static implicit operator TInterface(InterfaceReference<TInterface> reference)
        {
            return reference?.Value;
        }
    }
}