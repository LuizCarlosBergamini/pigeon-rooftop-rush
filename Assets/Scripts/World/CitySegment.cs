using System.Collections.Generic;
using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Bloco da cidade (equivalente ao Basic Tile das Aulas 2 e 3): rua, calçadas e
    /// prédios laterais, com um filho "Next Spawn Point" que marca onde o próximo
    /// bloco começa e um gatilho de fim de bloco (TileEndBehaviour).
    /// </summary>
    public class CitySegment : MonoBehaviour, IPoolable
    {
        public const float Length = 40f;

        public Transform nextSpawnPoint;
        public Renderer ground;
        public List<Transform> sideBuildings = new List<Transform>();
        public List<Renderer> buildingRenderers = new List<Renderer>();
        public List<Renderer> windowRenderers = new List<Renderer>();

        /// <summary>Objetos (obstáculos, comida, ventos) que pertencem a este bloco.</summary>
        public readonly List<GameObject> Contents = new List<GameObject>();

        public bool Passed { get; set; }
        public int Index { get; set; }
        public float StartZ => transform.position.z;
        public float EndZ => transform.position.z + Length;

        private static MaterialPropertyBlock block;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public void OnSpawned()
        {
            Passed = false;
        }

        public void OnDespawned()
        {
            Contents.Clear();
        }

        /// <summary>Sorteia alturas dos prédios e aplica as cores da zona da cidade.</summary>
        public void Setup(DifficultyManager.ZoneDefinition zone, System.Random rng)
        {
            if (block == null) block = new MaterialPropertyBlock();

            foreach (var b in sideBuildings)
            {
                Vector3 s = b.localScale;
                s.y = ObstacleBehaviour.Range(rng, zone.minBuildingHeight, zone.maxBuildingHeight);
                b.localScale = s;
            }

            for (int i = 0; i < buildingRenderers.Count; i++)
            {
                Color c = zone.buildingColors.Length > 0 ? zone.buildingColors[rng.Next(zone.buildingColors.Length)] : Color.gray;
                float v = ObstacleBehaviour.Range(rng, 0.85f, 1.1f);
                block.Clear();
                block.SetColor(BaseColorId, c * v);
                buildingRenderers[i].SetPropertyBlock(block);
            }

            foreach (var w in windowRenderers)
            {
                block.Clear();
                block.SetColor(BaseColorId, zone.windowColor);
                block.SetColor(EmissionColorId, zone.windowColor * zone.windowGlow);
                w.SetPropertyBlock(block);
            }

            if (ground != null)
            {
                block.Clear();
                block.SetColor(BaseColorId, zone.groundColor);
                ground.SetPropertyBlock(block);
            }
        }
    }
}
