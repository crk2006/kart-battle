using UnityEngine;

namespace IronlineClash.Weapons
{
    /// <summary>
    /// Forward-firing rocket launcher (50 damage, small blast radius, 3 ammo by default).
    /// </summary>
    public class RocketWeapon : Weapon
    {
        [SerializeField] private Projectile rocketPrefab;
        [SerializeField] private GameObject explosionPrefab;

        protected override void OnFire()
        {
            if (rocketPrefab == null || FirePoint == null) return;

            Projectile rocket = Instantiate(rocketPrefab, FirePoint.position, FirePoint.rotation);
            rocket.Initialize(Owner, data.damage, data.projectileSpeed, data.blastRadius, data.lifetime, explosionPrefab);
        }
    }
}
