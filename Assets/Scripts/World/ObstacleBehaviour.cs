using System;
using UnityEngine;

namespace PigeonRush
{
    public enum ObstacleKind { PowerLines, Billboard, Antenna, Building, Tree, Drone, Bird }

    /// <summary>
    /// ObstÃ¡culo da cidade. Quando o pombo atravessa o gatilho, o CollisionHandler
    /// decide entre consumir o escudo ou terminar a corrida (Aula 3).
    /// </summary>
    public class ObstacleBehaviour : MonoBehaviour, IPoolable
    {
        public ObstacleKind Kind;
        public string DisplayName = "obstÃ¡culo";

        /// <summary>Ajuste aleatÃ³rio especÃ­fico de cada tipo (altura, posiÃ§Ã£o etc.).</summary>
        public Action<ObstacleBehaviour, System.Random> Configure;

        /// <summary>PeÃ§as ajustÃ¡veis usadas pelo Configure.</summary>
        public Transform PartA;
        public Transform PartB;
        public BoxCollider ExtraCollider;

        private Collider[] colliders;
        private ObstacleMover mover;

        private void CacheColliders()
        {
            // Só os gatilhos: as peças visuais não têm colisor ativo.
            var list = new System.Collections.Generic.List<Collider>();
            foreach (var c in GetComponentsInChildren<Collider>(true))
                if (c != null && c.isTrigger) list.Add(c);
            colliders = list.ToArray();
        }

        public void OnSpawned()
        {
            if (colliders == null) CacheColliders();
            foreach (var c in colliders) if (c != null) c.enabled = true;
        }

        public void OnDespawned() { }

        /// <summary>Posiciona o obstÃ¡culo na cidade e sorteia suas variaÃ§Ãµes.</summary>
        public void Place(Vector3 position, System.Random rng)
        {
            transform.position = position;
            transform.rotation = Quaternion.identity;
            Configure?.Invoke(this, rng);
            if (mover == null) mover = GetComponent<ObstacleMover>();
            if (mover != null) mover.ResetBase();
        }

        /// <summary>Desliga os colisores (apÃ³s o escudo absorver o impacto).</summary>
        public void Disarm()
        {
            if (colliders == null) CacheColliders();
            foreach (var c in colliders) if (c != null) c.enabled = false;
        }

        public static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }
    }

    /// <summary>Movimento de drones (vai e vem) e pÃ¡ssaros (vÃªm na direÃ§Ã£o do jogador).</summary>
    public class ObstacleMover : MonoBehaviour
    {
        public enum Mode { SideToSide, Oncoming }

        public Mode mode;
        public float amplitude = 4f;
        public float frequency = 0.8f;
        public float speed = 5f;
        public float corridorHalfWidth = 7f;

        private Vector3 basePosition;
        private float phase;

        public void ResetBase()
        {
            basePosition = transform.position;
            phase = UnityEngine.Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused) return;
            phase += Time.deltaTime * frequency * Mathf.PI * 2f;

            if (mode == Mode.SideToSide)
            {
                float x = Mathf.Clamp(basePosition.x + Mathf.Sin(phase) * amplitude, -corridorHalfWidth, corridorHalfWidth);
                transform.position = new Vector3(x, basePosition.y + Mathf.Sin(phase * 2f) * 0.3f, basePosition.z);
            }
            else
            {
                basePosition.z -= speed * Time.deltaTime;
                transform.position = new Vector3(basePosition.x, basePosition.y + Mathf.Sin(phase) * 0.8f, basePosition.z);
            }
        }
    }

    /// <summary>Gira continuamente (hÃ©lices de drone, coletÃ¡veis).</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 degreesPerSecond = new Vector3(0f, 720f, 0f);

        private void Update()
        {
            transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }

    /// <summary>Bate as asas de um pÃ¡ssaro decorativo.</summary>
    public class WingFlapper : MonoBehaviour
    {
        public Transform left;
        public Transform right;
        public float speed = 9f;
        public float angle = 40f;

        private void Update()
        {
            float a = Mathf.Sin(Time.time * speed) * angle;
            if (left != null) left.localRotation = Quaternion.Euler(0f, 0f, a);
            if (right != null) right.localRotation = Quaternion.Euler(0f, 0f, -a);
        }
    }
}
