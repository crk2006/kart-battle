using System;
using UnityEngine;

namespace IronlineClash.Weapons
{
    /// <summary>
    /// Abstract base class for all weapons. Handles ammo, cooldowns, and data lookup.
    /// Concrete weapons only implement OnFire().
    /// </summary>
    public abstract class Weapon : MonoBehaviour
    {
        [SerializeField] protected WeaponData data;

        public WeaponData Data => data;
        public string WeaponName => data != null ? data.weaponName : name;
        public int CurrentAmmo { get; private set; }
        public int MaxAmmo => data != null ? data.maxAmmo : 0;
        public float CooldownRemaining => _cooldown;
        public bool CanFire => data != null && CurrentAmmo > 0 && _cooldown <= 0f;

        public event Action<int, int> OnAmmoChanged;

        protected GameObject Owner { get; private set; }
        protected Transform FirePoint { get; private set; }
        protected Transform DropPoint { get; private set; }

        private float _cooldown;

        public void Initialize(GameObject owner, Transform firePoint, Transform dropPoint)
        {
            Owner = owner;
            FirePoint = firePoint;
            DropPoint = dropPoint;
            ResetAmmo();
        }

        protected virtual void Update()
        {
            if (_cooldown > 0f)
            {
                _cooldown = Mathf.Max(0f, _cooldown - Time.deltaTime);
            }
        }

        /// <summary>
        /// Attempts to fire using hold or press state from WeaponLoadout.
        /// </summary>
        public bool TryFire(bool fireHeld, bool firePressedThisFrame)
        {
            if (data == null) return false;

            bool wantsFire = data.holdToFire ? fireHeld : firePressedThisFrame;
            if (!wantsFire || !CanFire) return false;

            CurrentAmmo--;
            _cooldown = 1f / Mathf.Max(0.1f, data.fireRate);
            OnFire();
            OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);
            return true;
        }

        public void ResetAmmo()
        {
            CurrentAmmo = MaxAmmo;
            _cooldown = 0f;
            OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);
        }

        protected abstract void OnFire();
    }
}
