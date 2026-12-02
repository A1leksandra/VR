using System.Collections.Generic;
using UnityEngine;

namespace CPRTrainer
{
    /// <summary>
    /// Створює екземпляри префабів з коду (Instantiate).
    /// Space — створити випадковий предмет перед камерою (він падає під дією гравітації),
    /// Backspace — видалити останній створений предмет.
    /// </summary>
    public class ItemSpawner : MonoBehaviour
    {
        [Tooltip("Префаби, з яких випадково обирається предмет (FirstAidKit, AED...)")]
        [SerializeField] private GameObject[] prefabs;

        [Tooltip("Звідки створювати предмети. Якщо порожньо — береться Main Camera")]
        [SerializeField] private Transform spawnOrigin;

        [Tooltip("Відстань перед камерою, м")]
        [SerializeField] private float spawnDistance = 1.2f;

        [SerializeField] private KeyCode spawnKey = KeyCode.Space;
        [SerializeField] private KeyCode removeKey = KeyCode.Backspace;

        // Стек: останній створений предмет видаляється першим.
        private readonly Stack<GameObject> spawned = new Stack<GameObject>();

        private void Update()
        {
            if (Input.GetKeyDown(spawnKey))
            {
                Spawn();
            }

            if (Input.GetKeyDown(removeKey))
            {
                RemoveLast();
            }
        }

        private void Spawn()
        {
            if (prefabs == null || prefabs.Length == 0)
            {
                Debug.LogWarning("[ItemSpawner] Список префабів порожній — додайте префаби в Inspector.");
                return;
            }

            Transform origin = spawnOrigin != null ? spawnOrigin : Camera.main.transform;

            Vector3 position = origin.position + origin.forward * spawnDistance;
            // Предмет повертаємо лише навколо вертикалі, щоб він падав «рівно».
            Quaternion rotation = Quaternion.Euler(0f, origin.eulerAngles.y, 0f);

            GameObject prefab = prefabs[Random.Range(0, prefabs.Length)];
            GameObject item = Instantiate(prefab, position, rotation);
            item.name = prefab.name; // без суфікса "(Clone)" — так охайніше в логах
            spawned.Push(item);

            Debug.Log($"[ItemSpawner] Створено {item.name}");
        }

        private void RemoveLast()
        {
            // Пропускаємо предмети, які вже могли бути знищені іншим способом.
            while (spawned.Count > 0)
            {
                GameObject item = spawned.Pop();
                if (item != null)
                {
                    Debug.Log($"[ItemSpawner] Видалено {item.name}");
                    Destroy(item);
                    return;
                }
            }
        }
    }
}
