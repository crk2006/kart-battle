using UnityEngine;

namespace IronlineClash.Weapons
{
    /// <summary>
    /// Drops a proximity mine behind the kart (40 damage, arms after 1 second by default).
    /// </summary>
    public class MineWeapon : Weapon
    {
        [SerializeField] private LandMine minePrefab;
        [SerializeField] private GameObject explosionPrefab;

        protected override void OnFire()
        {
            if (minePrefab == null || DropPoint == null) return;

            Vector3 spawnPos = DropPoint.position;
            // Snap gently onto the floor directly beneath DropPoint.
            if (Physics.Raycast(spawnPos + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                spawnPos.y = hit.point.y + 0.12f;
            }

            LandMine mine = Instantiate(minePrefab, spawnPos, Quaternion.identity);
            mine.Initialize(Owner, data.damage, data.armDelay, data.blastRadius, data.lifetime, explosionPrefab);
        }
    }
}
