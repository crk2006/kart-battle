using System;
using IronlineClash.Kart;
using UnityEngine;

namespace IronlineClash.Weapons
{
    /// <summary>
    /// Manages the kart's 3 weapon slots (1: Machine Gun, 2: Rocket, 3: Mine).
    /// Reads KartInputReader only when useLocalInput is true for easy Phase 3 Netcode ownership.
    /// </summary>
    public class WeaponLoadout : MonoBehaviour
    {
        [SerializeField] private KartInputReader inputReader;
        [SerializeField] private bool useLocalInput = true;
        [SerializeField] private Transform firePoint;
        [SerializeField] private Transform dropPoint;
        [SerializeField] private Weapon[] weapons;

        public Weapon[] Weapons => weapons;
        public int ActiveIndex { get; private set; }
        public Weapon ActiveWeapon => (weapons != null && ActiveIndex >= 0 && ActiveIndex < weapons.Length) ? weapons[ActiveIndex] : null;

        public event Action<int, Weapon> OnWeaponChanged;

        private void Awake()
        {
            if (inputReader == null) inputReader = GetComponent<KartInputReader>();

            if (weapons != null)
            {
                for (int i = 0; i < weapons.Length; i++)
                {
                    if (weapons[i] != null)
                    {
                        weapons[i].Initialize(gameObject, firePoint, dropPoint);
                    }
                }
            }
        }

        private void Start()
        {
            SelectWeapon(0);
        }

        private void Update()
        {
            if (!useLocalInput || inputReader == null) return;

            if (inputReader.RequestedWeaponSlot >= 0)
            {
                SelectWeapon(inputReader.RequestedWeaponSlot);
            }

            Weapon active = ActiveWeapon;
            if (active != null)
            {
                active.TryFire(inputReader.FireHeld, inputReader.FirePressedThisFrame);
            }
        }

        public void SelectWeapon(int index)
        {
            if (weapons == null || weapons.Length == 0) return;
            if (index < 0 || index >= weapons.Length) return;

            ActiveIndex = index;
            OnWeaponChanged?.Invoke(ActiveIndex, weapons[ActiveIndex]);
        }

        public void ResetAllAmmo()
        {
            if (weapons == null) return;
            for (int i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] != null) weapons[i].ResetAmmo();
            }
        }
    }
}
