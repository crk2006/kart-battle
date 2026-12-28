using IronlineClash.Combat;
using UnityEngine;

namespace IronlineClash.Weapons
{
    /// <summary>
    /// Dropped proximity mine that arms after armDelay seconds (default 1.0s).
    /// Pulses red once armed and explodes for blast damage when any kart enters range.
    /// </summary>
    public class LandMine : MonoBehaviour
    {
        [SerializeField] private float triggerRadius = 1.8f;
        [SerializeField] private Renderer lightRenderer;

        private GameObject _owner;
        private float _damage;
        private float _armTimer;
        private float _blastRadius;
        private float _lifeRemaining;
        private GameObject _explosionPrefab;
        private bool _armed;
        private bool _detonated;
        private MaterialPropertyBlock _propBlock;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            if (lightRenderer == null) lightRenderer = GetComponentInChildren<Renderer>();
            _propBlock = new MaterialPropertyBlock();
        }

        public void Initialize(
            GameObject owner,
            float damage,
            float armDelay,
            float blastRadius,
            float lifetime,
            GameObject explosionPrefab)
        {
            _owner = owner;
            _damage = damage;
            _armTimer = armDelay;
            _blastRadius = blastRadius;
            _lifeRemaining = lifetime;
            _explosionPrefab = explosionPrefab;
            _armed = armDelay <= 0f;
            SetIndicatorColor(_armed ? Color.red : new Color(0.95f, 0.72f, 0.1f));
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

            if (!_armed)
            {
                _armTimer -= dt;
                if (_armTimer <= 0f)
                {
                    _armed = true;
                }
                else
                {
                    return;
                }
            }

            // Pulse red beacon while armed.
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 12f);
            SetIndicatorColor(Color.Lerp(new Color(0.5f, 0.05f, 0.05f), new Color(1f, 0.15f, 0.1f), pulse));

            // Proximity check for any alive IDamageable (including self once armed).
            Collider[] nearby = Physics.OverlapSphere(transform.position, triggerRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nearby.Length; i++)
            {
                IDamageable target = nearby[i].GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    Detonate();
                    return;
                }
            }
        }

        private void Detonate()
        {
            _detonated = true;

            if (_explosionPrefab != null)
            {
                GameObject fx = Instantiate(_explosionPrefab, transform.position + Vector3.up * 0.35f, Quaternion.identity);
                ExplosionVisual visual = fx.GetComponent<ExplosionVisual>();
                if (visual != null) visual.Configure(_blastRadius);
            }

            // allowSelfDamage = true so players can also test self-damage, death & respawn.
            Projectile.ApplyBlastDamage(transform.position, _blastRadius, _damage, _owner, allowSelfDamage: true);
            Destroy(gameObject);
        }

        private void SetIndicatorColor(Color color)
        {
            if (lightRenderer == null) return;
            _propBlock.SetColor(BaseColorId, color);
            _propBlock.SetColor(ColorId, color);
            lightRenderer.SetPropertyBlock(_propBlock);
        }
    }
}
