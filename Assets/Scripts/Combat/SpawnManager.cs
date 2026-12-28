using UnityEngine;

namespace IronlineClash.Combat
{
    /// <summary>
    /// Holds arena spawn points and returns a random one for respawns.
    /// </summary>
    public class SpawnManager : MonoBehaviour
    {
        [SerializeField] private Transform[] spawnPoints;

        private int _lastIndex = -1;

        public Transform GetRandomSpawnPoint()
        {
            if (spawnPoints == null || spawnPoints.Length == 0) return transform;
            if (spawnPoints.Length == 1) return spawnPoints[0];

            // Avoid picking the exact same spawn twice in a row when possible.
            int index = Random.Range(0, spawnPoints.Length);
            if (index == _lastIndex)
            {
                index = (index + 1) % spawnPoints.Length;
            }
            _lastIndex = index;
            return spawnPoints[index];
        }
    }
}
