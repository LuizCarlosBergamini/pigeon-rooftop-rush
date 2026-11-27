using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Gatilho no fim de cada bloco (Aula 2). Quando o pombo passa por ele, o
    /// SpawnManager gera um novo bloco à frente e devolve este ao pool pouco depois.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class TileEndBehaviour : MonoBehaviour
    {
        public CitySegment segment;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.attachedRigidbody == null) return;
            if (!other.attachedRigidbody.TryGetComponent<PigeonFlightController>(out _)) return;
            if (SpawnManager.Instance != null && segment != null)
                SpawnManager.Instance.OnTileEnd(segment);
        }
    }
}
