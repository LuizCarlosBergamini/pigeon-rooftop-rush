using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Corrente de ar. Azul = ascendente (sobe e recupera energia),
    /// verde = favorável (mais velocidade, quase sem gasto),
    /// vermelha = turbulência (empurrões e gasto extra).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class WindZone : MonoBehaviour
    {
        public WindKind Kind = WindKind.Updraft;
        public float Strength = 7f;

        [Tooltip("Pequenos riscos que mostram a direção do vento.")]
        public Transform[] streaks;
        public Vector3 size = new Vector3(5f, 14f, 14f);

        private Vector3[] streakSeeds;

        private void Awake()
        {
            var box = GetComponent<BoxCollider>();
            box.isTrigger = true;
            CacheSeeds();
        }

        private void CacheSeeds()
        {
            if (streaks == null) return;
            streakSeeds = new Vector3[streaks.Length];
            for (int i = 0; i < streaks.Length; i++)
                streakSeeds[i] = new Vector3(Random.value, Random.value, Random.value);
        }

        private void OnTriggerStay(Collider other)
        {
            Rigidbody body = other.attachedRigidbody;
            if (body == null) return;
            if (body.TryGetComponent(out PigeonFlightController flight))
                flight.ApplyWind(Kind, Strength);
        }

        private void Update()
        {
            if (streaks == null || streakSeeds == null || streakSeeds.Length != streaks.Length) return;
            float t = Time.time;
            for (int i = 0; i < streaks.Length; i++)
            {
                Vector3 s = streakSeeds[i];
                Vector3 local;
                switch (Kind)
                {
                    case WindKind.Updraft:
                        local = new Vector3(s.x - 0.5f, Mathf.Repeat(s.y + t * 0.35f, 1f), s.z - 0.5f);
                        break;
                    case WindKind.Tailwind:
                        local = new Vector3(s.x - 0.5f, s.y, Mathf.Repeat(s.z + t * 0.5f, 1f) - 0.5f);
                        break;
                    default:
                        local = new Vector3(
                            s.x - 0.5f + Mathf.Sin(t * 7f + i) * 0.08f,
                            s.y + Mathf.Cos(t * 6f + i * 2f) * 0.06f,
                            s.z - 0.5f + Mathf.Sin(t * 5f + i * 3f) * 0.08f);
                        break;
                }
                streaks[i].localPosition = Vector3.Scale(local, size);
            }
        }
    }
}
