using System;
using System.Collections.Generic;
using UnityEngine;

namespace PigeonRush
{
    /// <summary>Objetos que querem saber quando saem/voltam do pool.</summary>
    public interface IPoolable
    {
        void OnSpawned();
        void OnDespawned();
    }

    /// <summary>
    /// Pool de objetos genérico. Em vez de Instantiate/Destroy a cada bloco
    /// (como nas Aulas 2 e 3), reaproveitamos objetos desativados, evitando picos
    /// de Garbage Collector no celular.
    /// </summary>
    public class ObjectPool
    {
        private readonly Func<GameObject> factory;
        private readonly Transform parent;
        private readonly Stack<GameObject> inactive = new Stack<GameObject>();
        private readonly List<IPoolable> poolableBuffer = new List<IPoolable>();

        public string Name { get; }
        public int CountCreated { get; private set; }
        public int CountInactive => inactive.Count;
        public int CountActive => CountCreated - CountInactive;

        public ObjectPool(string name, Func<GameObject> factory, Transform parent, int prewarm = 0)
        {
            Name = name;
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
            this.parent = parent;
            for (int i = 0; i < prewarm; i++)
            {
                GameObject go = Create();
                go.SetActive(false);
                inactive.Push(go);
            }
        }

        public GameObject Get()
        {
            GameObject go = null;
            while (inactive.Count > 0 && go == null)
                go = inactive.Pop(); // ignora objetos destruídos externamente
            if (go == null) go = Create();

            var pooled = go.GetComponent<PooledObject>();
            if (pooled != null) pooled.InPool = false;

            go.SetActive(true);
            go.GetComponentsInChildren(true, poolableBuffer);
            foreach (var p in poolableBuffer) p.OnSpawned();
            return go;
        }

        public void Release(GameObject go)
        {
            if (go == null) return;
            var pooled = go.GetComponent<PooledObject>();
            if (pooled != null)
            {
                if (pooled.InPool) return; // já devolvido
                pooled.InPool = true;
            }

            go.GetComponentsInChildren(true, poolableBuffer);
            foreach (var p in poolableBuffer) p.OnDespawned();

            go.SetActive(false);
            if (parent != null && go.transform.parent != parent) go.transform.SetParent(parent, false);
            inactive.Push(go);
        }

        private GameObject Create()
        {
            GameObject go = factory();
            if (parent != null) go.transform.SetParent(parent, false);
            var pooled = go.GetComponent<PooledObject>();
            if (pooled == null) pooled = go.AddComponent<PooledObject>();
            pooled.Pool = this;
            CountCreated++;
            return go;
        }
    }

    /// <summary>Marca a qual pool o objeto pertence, para devolvê-lo sem saber a chave.</summary>
    public class PooledObject : MonoBehaviour
    {
        public ObjectPool Pool { get; set; }
        public bool InPool { get; set; }

        public void ReturnToPool()
        {
            if (Pool != null) Pool.Release(gameObject);
            else gameObject.SetActive(false);
        }
    }
}
