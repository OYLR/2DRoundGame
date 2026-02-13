using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GameFramework.Util
{
    public interface IClassObjectPool
    {
        public void Release();
    }

    public class ClassObjectPool<T> where T : IClassObjectPool, new()
    {
        private Queue<T> _queue = new Queue<T>();

        public T New()
        {
            if (_queue.Count > 0)
            {
                return _queue.Dequeue();
            }
            else
            {
                return new T();
            }
        }

        public void Release(T v)
        {
            v.Release();
            _queue.Enqueue(v);
        }
    }
}