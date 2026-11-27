using System.Collections.Generic;
using UnityEngine;

namespace PigeonRush
{
    public enum CollectibleKind { Food, Powerup }

    /// <summary>Migalhas (energia + pontos) e power-ups espalhados pela rota.</summary>
    public class Collectible : MonoBehaviour, IPoolable
    {
        /// <summary>Comida ativa na cena (para o power-up Migalhas Magnéticas).</summary>
        public static readonly List<Collectible> ActiveFood = new List<Collectible>();

        public CollectibleKind Kind = CollectibleKind.Food;
        public PowerupType Powerup = PowerupType.None;
        public float EnergyValue = 18f;

        [Tooltip("Parte visual que flutua e gira.")]
        public Transform visual;

        private float bobPhase;

        private void OnEnable()
        {
            if (Kind == CollectibleKind.Food && !ActiveFood.Contains(this)) ActiveFood.Add(this);
            bobPhase = Random.value * 6.28f;
        }

        private void OnDisable()
        {
            ActiveFood.Remove(this);
        }

        public void OnSpawned() { }
        public void OnDespawned() { }

        private void Update()
        {
            if (visual == null) return;
            bobPhase += Time.deltaTime * 3f;
            visual.localPosition = new Vector3(0f, Mathf.Sin(bobPhase) * 0.2f, 0f);
            visual.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
        }

        /// <summary>Puxa o coletável em direção a um ponto (ímã).</summary>
        public void PullTowards(Vector3 target, float speed)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        }

        public void Consume()
        {
            var pooled = GetComponent<PooledObject>();
            if (pooled != null) pooled.ReturnToPool();
            else gameObject.SetActive(false);
        }
    }
}
