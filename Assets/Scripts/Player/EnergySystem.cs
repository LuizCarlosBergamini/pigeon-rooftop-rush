using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Energia do pombo. Bater asas e subir gastam; planar quase não gasta;
    /// frear no ar, correntes ascendentes e comida recuperam.
    /// </summary>
    public class EnergySystem : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxEnergy = 100f;

        [Header("Custos (por segundo, exceto bater asas)")]
        [Tooltip("Gasto passivo voando normalmente.")]
        public float passiveDrain = 1.2f;
        [Tooltip("Gasto enquanto plana.")]
        public float glideDrain = 0.25f;
        [Tooltip("Gasto extra subindo com a inclinação máxima.")]
        public float climbDrain = 4f;
        [Tooltip("Custo de cada batida de asas (tap).")]
        public float flapCost = 5f;
        [Tooltip("Recuperação enquanto freia/paira no ar.")]
        public float brakeRegen = 6f;

        private bool warnedEmpty;

        public float Current { get; private set; }
        public float Max => maxEnergy;
        public float Normalized => maxEnergy > 0f ? Current / maxEnergy : 0f;
        public bool IsEmpty => Current <= 0.01f;

        private void Awake()
        {
            Current = maxEnergy;
        }

        private void Start()
        {
            EventBus.RaiseEnergy(Current, maxEnergy);
        }

        /// <summary>Gasta a energia se houver o suficiente.</summary>
        public bool TrySpend(float amount)
        {
            if (amount <= 0f) return true;
            if (Current < amount) return false;
            Change(-amount);
            return true;
        }

        public void Drain(float amount)
        {
            if (amount > 0f) Change(-amount);
        }

        public void Restore(float amount)
        {
            if (amount > 0f) Change(amount);
        }

        public void ResetEnergy()
        {
            Current = maxEnergy;
            warnedEmpty = false;
            EventBus.RaiseEnergy(Current, maxEnergy);
        }

        private void Change(float delta)
        {
            Current = Mathf.Clamp(Current + delta, 0f, maxEnergy);
            if (IsEmpty && !warnedEmpty)
            {
                warnedEmpty = true;
                EventBus.RaiseToast("Sem energia! Pegue migalhas ou entre numa corrente azul.");
            }
            else if (Current > maxEnergy * 0.2f)
            {
                warnedEmpty = false;
            }
            EventBus.RaiseEnergy(Current, maxEnergy);
        }
    }
}
