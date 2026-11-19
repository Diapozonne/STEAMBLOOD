using UnityEngine;

namespace Steamblood
{
    public class Spawner : MonoBehaviour
    {
        public int spawnCount = 3;
        public GameObject enemyPrefab;
        public float radius = 6f;
        public bool spawnOnStart;

        void Start()
        {
            if (spawnOnStart)
                Spawn();
        }

        public void Spawn()
        {
            if (enemyPrefab == null || spawnCount <= 0)
                return;
            for (int i = 0; i < spawnCount; i++)
            {
                Vector2 ring = Random.insideUnitCircle * radius;
                Vector3 point = transform.position + new Vector3(ring.x, 0f, ring.y);
                Instantiate(enemyPrefab, point, Quaternion.identity);
            }
        }
    }
}
