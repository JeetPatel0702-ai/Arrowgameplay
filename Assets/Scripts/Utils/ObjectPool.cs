using System.Collections.Generic;
using UnityEngine;

namespace ArrowEscape.Utils
{
    /// <summary>
    /// Generic object pool for performance-critical objects like particles and arrows.
    /// Pre-instantiates objects and recycles them to avoid GC spikes.
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly T prefab;
        private readonly Transform parent;
        private readonly Queue<T> pool = new Queue<T>();
        private readonly List<T> activeObjects = new List<T>();
        private readonly int maxSize;

        public int ActiveCount => activeObjects.Count;
        public int PooledCount => pool.Count;

        public ObjectPool(T prefab, Transform parent, int initialSize, int maxSize = 100)
        {
            this.prefab  = prefab;
            this.parent  = parent;
            this.maxSize = maxSize;

            for (int i = 0; i < initialSize; i++)
            {
                T obj = Object.Instantiate(prefab, parent);
                obj.gameObject.SetActive(false);
                pool.Enqueue(obj);
            }
        }

        /// <summary>
        /// Get an object from the pool or instantiate a new one.
        /// </summary>
        public T Get()
        {
            T obj;
            if (pool.Count > 0)
            {
                obj = pool.Dequeue();
            }
            else
            {
                obj = Object.Instantiate(prefab, parent);
            }

            obj.gameObject.SetActive(true);
            activeObjects.Add(obj);
            return obj;
        }

        /// <summary>
        /// Get an object and place it at the given position.
        /// </summary>
        public T Get(Vector3 position, Quaternion rotation)
        {
            T obj = Get();
            obj.transform.position = position;
            obj.transform.rotation = rotation;
            return obj;
        }

        /// <summary>
        /// Return an object to the pool.
        /// </summary>
        public void Return(T obj)
        {
            if (obj == null) return;

            obj.gameObject.SetActive(false);
            obj.transform.SetParent(parent);
            activeObjects.Remove(obj);

            if (pool.Count < maxSize)
                pool.Enqueue(obj);
            else
                Object.Destroy(obj.gameObject);
        }

        /// <summary>
        /// Return all active objects to the pool.
        /// </summary>
        public void ReturnAll()
        {
            for (int i = activeObjects.Count - 1; i >= 0; i--)
            {
                Return(activeObjects[i]);
            }
        }

        /// <summary>
        /// Destroy all pooled and active objects.
        /// </summary>
        public void Clear()
        {
            ReturnAll();
            while (pool.Count > 0)
            {
                var obj = pool.Dequeue();
                if (obj != null) Object.Destroy(obj.gameObject);
            }
        }
    }

    /// <summary>
    /// Non-generic MonoBehaviour version for use in Unity Inspector.
    /// </summary>
    public class GameObjectPool : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private int initialSize = 10;
        [SerializeField] private int maxSize = 50;

        private Queue<GameObject> pool = new Queue<GameObject>();

        private void Awake()
        {
            for (int i = 0; i < initialSize; i++)
            {
                GameObject obj = Instantiate(prefab, transform);
                obj.SetActive(false);
                pool.Enqueue(obj);
            }
        }

        public GameObject Get()
        {
            GameObject obj;
            if (pool.Count > 0)
            {
                obj = pool.Dequeue();
            }
            else
            {
                obj = Instantiate(prefab, transform);
            }
            obj.SetActive(true);
            return obj;
        }

        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            var obj = Get();
            obj.transform.position = position;
            obj.transform.rotation = rotation;
            return obj;
        }

        public void Return(GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            obj.transform.SetParent(transform);
            if (pool.Count < maxSize)
                pool.Enqueue(obj);
            else
                Destroy(obj);
        }
    }
}
