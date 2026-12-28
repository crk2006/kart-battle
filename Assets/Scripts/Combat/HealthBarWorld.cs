using UnityEngine;

namespace IronlineClash.Combat
{
    /// <summary>
    /// Simple placeholder world-space health bar floating above targets (like the DummyKart).
    /// </summary>
    public class HealthBarWorld : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private Transform fillBar;
        [SerializeField] private Renderer fillRenderer;
        [SerializeField] private float fullWidth = 1.8f;

        private Camera _mainCam;
        private MaterialPropertyBlock _propBlock;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            if (health == null) health = GetComponentInParent<Health>();
            _propBlock = new MaterialPropertyBlock();
            _mainCam = Camera.main;
        }

        private void OnEnable()
        {
            if (health != null) health.OnHealthChanged += UpdateBar;
        }

        private void OnDisable()
        {
            if (health != null) health.OnHealthChanged -= UpdateBar;
        }

        private void Start()
        {
            if (health != null) UpdateBar(health.CurrentHealth, health.MaxHealth);
        }

        private void LateUpdate()
        {
            if (_mainCam == null) _mainCam = Camera.main;
            if (_mainCam != null)
            {
                transform.forward = _mainCam.transform.forward;
            }
        }

        private void UpdateBar(float current, float max)
        {
            if (fillBar == null) return;

            float pct = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            Vector3 scale = fillBar.localScale;
            scale.x = Mathf.Max(0.001f, fullWidth * pct);
            fillBar.localScale = scale;

            // Keep left edge anchored so the bar drains left-to-right.
            Vector3 pos = fillBar.localPosition;
            pos.x = -(fullWidth - scale.x) * 0.5f;
            fillBar.localPosition = pos;

            if (fillRenderer != null)
            {
                Color color = pct > 0.5f
                    ? new Color(0.22f, 0.85f, 0.35f)
                    : (pct > 0.25f ? new Color(1f, 0.78f, 0.15f) : new Color(0.95f, 0.22f, 0.18f));
                _propBlock.SetColor(BaseColorId, color);
                _propBlock.SetColor(ColorId, color);
                fillRenderer.SetPropertyBlock(_propBlock);
            }
        }
    }
}
