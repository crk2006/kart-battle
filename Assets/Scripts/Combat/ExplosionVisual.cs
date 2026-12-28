using UnityEngine;

namespace IronlineClash.Combat
{
    /// <summary>
    /// Lightweight placeholder explosion sphere for Phase 2 (no particle pack needed yet).
    /// </summary>
    public class ExplosionVisual : MonoBehaviour
    {
        [SerializeField] private float startScale = 0.6f;
        [SerializeField] private float endScale = 7f;
        [SerializeField] private float duration = 0.45f;

        private float _elapsed;
        private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public void Configure(float radius)
        {
            endScale = Mathf.Max(2f, radius * 2f);
        }

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _propBlock = new MaterialPropertyBlock();
            transform.localScale = Vector3.one * startScale;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, duration));

            // Ease out quickly for a punchy flash.
            float eased = 1f - (1f - t) * (1f - t);
            float scale = Mathf.Lerp(startScale, endScale, eased);
            transform.localScale = Vector3.one * scale;

            if (_renderer != null)
            {
                Color color = Color.Lerp(new Color(1f, 0.85f, 0.25f), new Color(0.85f, 0.2f, 0.05f), t);
                _propBlock.SetColor(BaseColorId, color);
                _propBlock.SetColor(ColorId, color);
                _renderer.SetPropertyBlock(_propBlock);
            }

            if (_elapsed >= duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
