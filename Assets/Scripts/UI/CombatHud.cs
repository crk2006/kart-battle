using IronlineClash.Combat;
using IronlineClash.Weapons;
using UnityEngine;

namespace IronlineClash.UI
{
    /// <summary>
    /// Lightweight Phase 2 on-screen HUD (health bar, weapon slots/ammo, respawn timer).
    /// Uses OnGUI so it works immediately with zero font/TMP setup.
    /// </summary>
    public class CombatHud : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private RespawnController respawnController;
        [SerializeField] private WeaponLoadout weaponLoadout;

        private Texture2D _pixel;
        private GUIStyle _labelStyle;
        private GUIStyle _bigStyle;

        private void Awake()
        {
            if (health == null) health = GetComponent<Health>();
            if (respawnController == null) respawnController = GetComponent<RespawnController>();
            if (weaponLoadout == null) weaponLoadout = GetComponent<WeaponLoadout>();

            _pixel = new Texture2D(1, 1);
            _pixel.SetPixel(0, 0, Color.white);
            _pixel.Apply();
        }

        private void OnDestroy()
        {
            if (_pixel != null) Destroy(_pixel);
        }

        private void EnsureStyles()
        {
            if (_labelStyle != null) return;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };

            _bigStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.45f, 0.25f) }
            };
        }

        private void OnGUI()
        {
            EnsureStyles();
            DrawHealthBar();
            DrawWeapons();
            DrawControls();

            if (respawnController != null && respawnController.IsRespawning)
            {
                Rect msgRect = new Rect(0f, Screen.height * 0.36f, Screen.width, 60f);
                DrawRect(new Rect(Screen.width * 0.5f - 230f, msgRect.y + 4f, 460f, 52f), new Color(0.08f, 0.09f, 0.12f, 0.82f));
                GUI.Label(msgRect, $"DESTROYED — RESPAWNING IN {respawnController.RespawnTimer:0.0}s", _bigStyle);
            }
        }

        private void DrawHealthBar()
        {
            if (health == null) return;

            float x = 20f;
            float y = Screen.height - 62f;
            float w = 260f;
            float h = 28f;

            DrawRect(new Rect(x - 4f, y - 4f, w + 8f, h + 8f), new Color(0.08f, 0.10f, 0.14f, 0.8f));
            DrawRect(new Rect(x, y, w, h), new Color(0.20f, 0.22f, 0.26f, 0.9f));

            float pct = health.NormalizedHealth;
            Color barColor = pct > 0.5f
                ? new Color(0.22f, 0.82f, 0.35f)
                : (pct > 0.25f ? new Color(1f, 0.75f, 0.12f) : new Color(0.95f, 0.22f, 0.18f));
            DrawRect(new Rect(x, y, w * pct, h), barColor);

            GUI.Label(new Rect(x + 10f, y + 4f, w - 20f, h), $"HP  {Mathf.CeilToInt(health.CurrentHealth)} / {Mathf.CeilToInt(health.MaxHealth)}", _labelStyle);
        }

        private void DrawWeapons()
        {
            if (weaponLoadout == null || weaponLoadout.Weapons == null) return;

            float slotW = 152f;
            float slotH = 44f;
            float gap = 8f;
            float startX = 20f;
            float y = Screen.height - 118f;

            for (int i = 0; i < weaponLoadout.Weapons.Length; i++)
            {
                Weapon weapon = weaponLoadout.Weapons[i];
                if (weapon == null) continue;

                bool selected = i == weaponLoadout.ActiveIndex;
                Color bg = selected ? new Color(0.95f, 0.48f, 0.14f, 0.92f) : new Color(0.08f, 0.10f, 0.14f, 0.76f);
                Rect rect = new Rect(startX + i * (slotW + gap), y, slotW, slotH);
                DrawRect(rect, bg);

                string text = $"[{i + 1}] {weapon.WeaponName}\n{weapon.CurrentAmmo} / {weapon.MaxAmmo}";
                GUI.Label(new Rect(rect.x + 8f, rect.y + 3f, rect.width - 12f, rect.height - 4f), text, _labelStyle);
            }
        }

        private void DrawControls()
        {
            DrawRect(new Rect(16f, 16f, 360f, 30f), new Color(0.08f, 0.10f, 0.14f, 0.72f));
            GUI.Label(new Rect(24f, 20f, 348f, 24f), "WASD Drive  |  Shift Drift  |  1/2/3 Weapon  |  Space Fire", _labelStyle);
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _pixel);
            GUI.color = prev;
        }
    }
}
