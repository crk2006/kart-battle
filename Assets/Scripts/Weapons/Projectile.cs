using System.Collections.Generic;
using IronlineClash.Combat;
using UnityEngine;

namespace IronlineClash.Weapons
{
    /// <summary>
    /// Moves bullets and rockets forward using swept raycasts so fast shots never tunnel.
    /// Applies direct damage when blastRadius <= 0, or area damage when blastRadius > 0.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private LayerMask hitMask = ~0;

        private GameObject _owner;
        private float _damage;
        private float _speed;
        private float _blastRadius;
        private float _lifeRemaining;
        private GameObject _explosionPrefab;
        private bool _detonated;

        public void Initialize(
            GameObject owner,
            float damage,
            float speed,
            float blastRadius,
            float lifetime,
            GameObject explosionPrefab)
        {
            _owner = owner;
            _damage = damage;
            _speed = speed;
            _blastRadius = blastRadius;
            _lifeRemaining = lifetime;
            _explosionPrefab = explosionPrefab;
        }

        private void Update()
        {
            if (_detonated) return;

            float dt = Time.deltaTime;
            _lifeRemaining -= dt;
            if (_lifeRemaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            float stepDist = _speed * dt;
            Vector3 start = transform.position;
            Vector3 dir = transform.forward;

            // Swept raycast prevents fast bullets from skipping through thin targets.
            if (Physics.Raycast(start, dir, out RaycastHit hit, stepDist, hitMask, QueryTriggerInteraction.Ignore))
            {
                if (_owner == null || (hit.collider.gameObject != _owner && !hit.collider.transform.IsChildOf(_owner.transform)))
                {
                    transform.position = hit.point;
                    Impact(hit.collider);
                    return;
                }
            }

            transform.position = start + dir * stepDist;
        }

        private void Impact(Collider directHit)
        {
            _detonated = true;

            if (_blastRadius > 0f)
            {
                SpawnExplosion(_blastRadius);
                ApplyBlastDamage(transform.position, _blastRadius, _damage, _owner);
            }
            else if (directHit != null)
            {
                IDamageable target = directHit.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    target.TakeDamage(_damage, _owner);
                }
            }

            Destroy(gameObject);
        }

        private void SpawnExplosion(float radius)
        {
            if (_explosionPrefab == null) return;

            GameObject fx = Instantiate(_explosionPrefab, transform.position, Quaternion.identity);
            ExplosionVisual visual = fx.GetComponent<ExplosionVisual>();
            if (visual != null) visual.Configure(radius);
        }

        /// <summary>
        /// Deals damage once per unique IDamageable inside the explosion sphere.
        /// </summary>
        public static void ApplyBlastDamage(Vector3 center, float radius, float damage, GameObject attacker, bool allowSelfDamage = false)
        {
            Collider[] hits = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore);
            HashSet<IDamageable> damaged = new HashSet<IDamageable>();

            for (int i = 0; i < hits.Length; i++)
            {
                IDamageable target = hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || damaged.Contains(target)) continue;

                Component targetComp = target as Component;
                if (!allowSelfDamage && attacker != null && targetComp != null)
                {
                    if (targetComp.gameObject == attacker || targetComp.transform.IsChildOf(attacker.transform))
                    {
                        continue;
                    }
                }

                damaged.Add(target);
                target.TakeDamage(damage, attacker);
            }
        }
    }
}
