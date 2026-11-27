using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Câmera em terceira pessoa que segue o pombo (Aula 1), com campo de visão que
    /// abre com a velocidade e um leve tremor em colisões e turbulência.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private PigeonFlightController target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.4f, -7.5f);
        [SerializeField] private float lookAhead = 6f;
        [SerializeField] private float followSharpness = 8f;
        [SerializeField] private float baseFov = 62f;
        [SerializeField] private float maxFovBonus = 14f;

        private Camera cam;
        private float shake;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (target == null) target = FindAnyObjectByType<PigeonFlightController>();
        }

        private void OnEnable()
        {
            EventBus.PlayerHit += OnPlayerHit;
        }

        private void OnDisable()
        {
            EventBus.PlayerHit -= OnPlayerHit;
        }

        private void OnPlayerHit(string _) => shake = 0.5f;

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 t = target.transform.position;
            // A câmera acompanha a altura e a lateral com atraso, mas a frente sem atraso.
            Vector3 desired = new Vector3(t.x * 0.6f, t.y * 0.85f, t.z) + offset;
            Vector3 pos = transform.position;
            float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            pos.x = Mathf.Lerp(pos.x, desired.x, k);
            pos.y = Mathf.Lerp(pos.y, desired.y, k);
            pos.z = desired.z;

            if (target.InTurbulence || shake > 0f)
            {
                float amount = Mathf.Max(shake, 0.04f);
                pos += Random.insideUnitSphere * amount * 0.3f;
                shake = Mathf.Max(0f, shake - Time.deltaTime);
            }

            transform.position = pos;
            transform.LookAt(t + Vector3.forward * lookAhead + Vector3.up * 0.5f);

            if (cam != null)
            {
                float speed01 = Mathf.InverseLerp(10f, 40f, target.ForwardSpeed);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov + maxFovBonus * speed01, k);
            }
        }
    }
}
