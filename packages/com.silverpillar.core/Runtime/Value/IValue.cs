using UnityEngine;

namespace SilverPillar.Core
{
    public interface IValue<T>
    {
        public bool Set(T value);
        public T Get();
        public bool SetGameObject(GameObject gameObj);
        public GameObject GetGameObject();

        public IValue<T> Clone();
    }
}
