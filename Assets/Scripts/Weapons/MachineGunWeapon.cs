using UnityEngine;

namespace IronlineClash.Weapons
{
    /// <summary>
    /// Rapid-fire machine gun (hold Space, 8 damage per hit, 30 ammo by default).
    /// </summary>
    public class MachineGunWeapon : Weapon
    {
        [SerializeField] private Projectile bulletPrefab;
        [SerializeField] private float spreadDegrees = 1.2f;

        protected override void OnFire()
        {
            if (bulletPrefab == null || FirePoint == null) return;

            float yawJitter = Random.Range(-spreadDegrees, spreadDegrees);
            float pitchJitter = Random.Range(-spreadDegrees * 0.5f, spreadDegrees * 0.5f);
            Quaternion rot = FirePoint.rotation * Quaternion.Euler(pitchJitter, yawJitter, 0f);

            Projectile bullet = Instantiate(bulletPrefab, FirePoint.position, rot);
            bullet.Initialize(Owner, data.damage, data.projectileSpeed, 0f, data.lifetime, null);
        }
    }
}
