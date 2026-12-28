using UnityEngine;

namespace IronlineClash.Weapons
{
    /// <summary>
    /// Editable weapon stats stored as a ScriptableObject asset.
    /// Change damage, ammo, fire rate, or blast radius right in the Unity Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponData", menuName = "Ironline Clash/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        public string weaponName = "Weapon";

        [Header("Ammo & Firing")]
        [Min(1)] public int maxAmmo = 10;
        [Min(0.1f)] public float fireRate = 1f; // Shots per second.
        public bool holdToFire = false;

        [Header("Damage & Physics")]
        [Min(0f)] public float damage = 10f;
        [Min(0f)] public float projectileSpeed = 40f;
        [Min(0f)] public float blastRadius = 0f; // 0 = direct hit only.
        [Min(0f)] public float armDelay = 0f;    // Used by mines.
        [Min(0.1f)] public float lifetime = 4f;
    }
}
