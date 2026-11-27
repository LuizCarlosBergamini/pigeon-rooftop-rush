using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Power-ups temporários: Escudo, Super Planador, Pena Dourada e Migalhas Magnéticas.
    /// </summary>
    public class PowerupManager : MonoBehaviour
    {
        [SerializeField] private PigeonFlightController pigeon;
        [SerializeField] private GameObject shieldVisual;

        [Header("Durações (s)")]
        public float shieldDuration = 12f;
        public float superGliderDuration = 6f;
        public float goldenFeatherDuration = 10f;
        public float magnetDuration = 8f;

        [Header("Ímã")]
        public float magnetRadius = 10f;
        public float magnetSpeed = 22f;

        private readonly Dictionary<PowerupType, float> timers = new Dictionary<PowerupType, float>();
        private readonly List<PowerupType> keys = new List<PowerupType>();
        private readonly List<Collectible> foodBuffer = new List<Collectible>();

        private void Awake()
        {
            if (pigeon == null) pigeon = FindAnyObjectByType<PigeonFlightController>();
            if (shieldVisual != null) shieldVisual.SetActive(false);
        }

        public static string DisplayName(PowerupType type)
        {
            switch (type)
            {
                case PowerupType.Shield: return "Escudo";
                case PowerupType.SuperGlider: return "Super Planador";
                case PowerupType.GoldenFeather: return "Pena Dourada (x2)";
                case PowerupType.MagneticCrumbs: return "Migalhas Magnéticas";
                default: return "";
            }
        }

        public float Duration(PowerupType type)
        {
            switch (type)
            {
                case PowerupType.Shield: return shieldDuration;
                case PowerupType.SuperGlider: return superGliderDuration;
                case PowerupType.GoldenFeather: return goldenFeatherDuration;
                case PowerupType.MagneticCrumbs: return magnetDuration;
                default: return 0f;
            }
        }

        public bool IsActive(PowerupType type) => timers.TryGetValue(type, out float t) && t > 0f;

        public float Remaining(PowerupType type) => timers.TryGetValue(type, out float t) ? Mathf.Max(0f, t) : 0f;

        public void Activate(PowerupType type)
        {
            if (type == PowerupType.None) return;
            timers[type] = Duration(type);
            if (type == PowerupType.Shield && shieldVisual != null) shieldVisual.SetActive(true);
            EventBus.RaiseToast(DisplayName(type) + "!");
            EventBus.RaisePowerup(type, timers[type]);
        }

        /// <summary>Gasta o escudo, se houver. Retorna verdadeiro se absorveu o impacto.</summary>
        public bool ConsumeShield()
        {
            if (!IsActive(PowerupType.Shield)) return false;
            timers[PowerupType.Shield] = 0f;
            if (shieldVisual != null) shieldVisual.SetActive(false);
            EventBus.RaisePowerup(PowerupType.Shield, 0f);
            return true;
        }

        /// <summary>Texto curto com os power-ups ativos, para a HUD.</summary>
        public string ActiveSummary()
        {
            var sb = new StringBuilder();
            foreach (var kv in timers)
            {
                if (kv.Value <= 0f) continue;
                if (sb.Length > 0) sb.Append("   ");
                sb.Append(DisplayName(kv.Key)).Append(' ').Append(Mathf.CeilToInt(kv.Value)).Append('s');
            }
            return sb.ToString();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            keys.Clear();
            keys.AddRange(timers.Keys);
            foreach (var k in keys)
            {
                float before = timers[k];
                if (before <= 0f) continue;
                float after = before - Time.deltaTime;
                timers[k] = after;
                if (after <= 0f)
                {
                    if (k == PowerupType.Shield && shieldVisual != null) shieldVisual.SetActive(false);
                    EventBus.RaisePowerup(k, 0f);
                }
            }

            if (IsActive(PowerupType.MagneticCrumbs) && pigeon != null)
            {
                Vector3 p = pigeon.transform.position;
                foodBuffer.Clear();
                foodBuffer.AddRange(Collectible.ActiveFood);
                foreach (var food in foodBuffer)
                {
                    if (food == null) continue;
                    Vector3 to = food.transform.position - p;
                    if (to.z > -1f && to.sqrMagnitude < magnetRadius * magnetRadius)
                        food.PullTowards(p, magnetSpeed + pigeon.ForwardSpeed);
                }
            }
        }
    }
}
