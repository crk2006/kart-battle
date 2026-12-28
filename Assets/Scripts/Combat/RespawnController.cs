using System.Collections;
using IronlineClash.Kart;
using IronlineClash.Weapons;
using UnityEngine;

namespace IronlineClash.Combat
{
    /// <summary>
    /// Handles death explosion visual, disabling controls/hitboxes, and respawning
    /// at a random SpawnManager point after respawnDelay seconds (default 3s).
    /// Works identically on PlayerKart and DummyKart.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class RespawnController : MonoBehaviour
    {
        [Header("Respawn Settings")]
        [SerializeField] private float respawnDelay = 3f;
        [SerializeField] private float deathExplosionRadius = 4.5f;
        [SerializeField] private SpawnManager spawnManager;
        [SerializeField] private GameObject explosionPrefab;

        [Header("Optional Components")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Collider[] hitColliders;
        [SerializeField] private KartController kartController;
        [SerializeField] private WeaponLoadout weaponLoadout;
        [SerializeField] private Rigidbody body;

        public bool IsRespawning { get; private set; }
        public float RespawnTimer { get; private set; }

        private Health _health;
        private Vector3 _initialPosition;
        private Quaternion _initialRotation;

        private void Awake()
        {
            _health = GetComponent<Health>();
            if (kartController == null) kartController = GetComponent<KartController>();
            if (weaponLoadout == null) weaponLoadout = GetComponent<WeaponLoadout>();
            if (body == null) body = GetComponent<Rigidbody>();
            if (hitColliders == null || hitColliders.Length == 0)
            {
                hitColliders = GetComponents<Collider>();
            }
            if (spawnManager == null)
            {
#if UNITY_6000_0_OR_NEWER
                spawnManager = FindFirstObjectByType<SpawnManager>();
#else
                spawnManager = FindObjectOfType<SpawnManager>();
#endif
            }

            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
        }

        private void OnEnable()
        {
            _health.OnDied += HandleDeath;
        }

        private void OnDisable()
        {
            _health.OnDied -= HandleDeath;
        }

        private void HandleDeath(GameObject attacker)
        {
            if (IsRespawning) return;
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            IsRespawning = true;
            RespawnTimer = respawnDelay;

            SpawnExplosion();
            SetActiveState(false);

            while (RespawnTimer > 0f)
            {
                RespawnTimer -= Time.deltaTime;
                yield return null;
            }

            Transform spawn = spawnManager != null ? spawnManager.GetRandomSpawnPoint() : null;
            Vector3 targetPos = spawn != null ? spawn.position : _initialPosition;
            Quaternion targetRot = spawn != null ? spawn.rotation : _initialRotation;

            SetActiveState(true);

            if (kartController != null)
            {
                kartController.ResetKart(targetPos, targetRot);
            }
            else
            {
                transform.SetPositionAndRotation(targetPos, targetRot);
                if (body != null && !body.isKinematic)
                {
#if UNITY_6000_0_OR_NEWER
                    body.linearVelocity = Vector3.zero;
#else
                    body.velocity = Vector3.zero;
#endif
                    body.angularVelocity = Vector3.zero;
                }
            }

            _health.ResetHealth();
            if (weaponLoadout != null) weaponLoadout.ResetAllAmmo();

            IsRespawning = false;
            RespawnTimer = 0f;
        }

        private void SetActiveState(bool active)
        {
            if (visualRoot != null) visualRoot.SetActive(active);

            if (hitColliders != null)
            {
                for (int i = 0; i < hitColliders.Length; i++)
                {
                    if (hitColliders[i] != null) hitColliders[i].enabled = active;
                }
            }

            if (kartController != null)
            {
                if (!active) kartController.SetInput(0f, 0f, false);
                kartController.enabled = active;
            }

            if (weaponLoadout != null)
            {
                weaponLoadout.enabled = active;
            }

            if (body != null && kartController != null)
            {
                if (!active)
                {
#if UNITY_6000_0_OR_NEWER
                    body.linearVelocity = Vector3.zero;
#else
                    body.velocity = Vector3.zero;
#endif
                    body.angularVelocity = Vector3.zero;
                }
                body.isKinematic = !active;
            }
            else if (body != null && !body.isKinematic)
            {
#if UNITY_6000_0_OR_NEWER
                body.linearVelocity = Vector3.zero;
#else
                body.velocity = Vector3.zero;
#endif
                body.angularVelocity = Vector3.zero;
            }
        }

        private void SpawnExplosion()
        {
            if (explosionPrefab == null) return;

            GameObject fx = Instantiate(explosionPrefab, transform.position + Vector3.up * 0.6f, Quaternion.identity);
            ExplosionVisual visual = fx.GetComponent<ExplosionVisual>();
            if (visual != null) visual.Configure(deathExplosionRadius);
        }
    }
}
