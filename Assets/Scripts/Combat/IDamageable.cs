using UnityEngine;

namespace IronlineClash.Combat
{
    /// <summary>
    /// Shared damage contract implemented by anything that can take hits
    /// (player karts, dummy targets, and later networked karts).
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(float amount, GameObject attacker);
    }
}
