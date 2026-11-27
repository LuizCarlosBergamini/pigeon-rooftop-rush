using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Gera a cidade infinita. Mesma ideia do GameManager das Aulas 2 e 3
    /// (SpawnNextTile + Next Spawn Point + pontos de obstáculo), mas com pooling:
    /// blocos, obstáculos, comida, ventos e power-ups são reaproveitados.
    /// </summary>
    public class SpawnManager : MonoBehaviour
    {
        public static SpawnManager Instance { get; private set; }

        [SerializeField] private GameMaterials materials;
        [SerializeField] private PigeonFlightController pigeon;
        [SerializeField] private DifficultyManager difficulty;

        [Header("Blocos")]
        [SerializeField, Range(3, 12)] private int initialSegments = 6;
        [Tooltip("Blocos iniciais sem obstáculos para o jogador se acostumar.")]
        [SerializeField] private int safeSegments = 2;
        [SerializeField] private float startOffset = -20f;
        [SerializeField] private float recycleDelay = 1f;

        [Header("Chances por bloco")]
        [Range(0f, 1f)] public float windChance = 0.35f;
        [Range(0f, 1f)] public float powerupChance = 0.14f;
        [Tooltip("Distância mínima para aparecer turbulência.")]
        public float turbulenceMinDistance = 250f;
        [Tooltip("0 = semente aleatória.")]
        public int seed;

        private readonly LinkedList<CitySegment> activeSegments = new LinkedList<CitySegment>();
        private readonly Dictionary<ObstacleKind, ObjectPool> obstaclePools = new Dictionary<ObstacleKind, ObjectPool>();
        private readonly Dictionary<WindKind, ObjectPool> windPools = new Dictionary<WindKind, ObjectPool>();
        private readonly Dictionary<PowerupType, ObjectPool> powerupPools = new Dictionary<PowerupType, ObjectPool>();
        private readonly List<Bounds> occupied = new List<Bounds>();
        private static readonly float[] Slots = { 8f, 20f, 32f };

        private WorldFactory factory;
        private ObjectPool segmentPool;
        private ObjectPool foodPool;
        private System.Random rng;
        private Vector3 nextTileLocation;
        private float worldStartZ;
        private int segmentsSpawned;

        public int ActiveSegmentCount => activeSegments.Count;
        public IEnumerable<CitySegment> ActiveSegments => activeSegments;
        public int SegmentsSpawned => segmentsSpawned;
        public int SegmentObjectsCreated => segmentPool != null ? segmentPool.CountCreated : 0;
        public int InitialSegments => initialSegments;

        /// <summary>Total de objetos instanciados por todos os pools (para testes de pooling).</summary>
        public int TotalObjectsCreated
        {
            get
            {
                int total = segmentPool.CountCreated + foodPool.CountCreated;
                foreach (var p in obstaclePools.Values) total += p.CountCreated;
                foreach (var p in windPools.Values) total += p.CountCreated;
                foreach (var p in powerupPools.Values) total += p.CountCreated;
                return total;
            }
        }

        private void Awake()
        {
            Instance = this;
            if (pigeon == null) pigeon = FindAnyObjectByType<PigeonFlightController>();
            if (difficulty == null) difficulty = FindAnyObjectByType<DifficultyManager>();
            // A biblioteca fica em Resources para garantir que os materiais entrem no build.
            if (materials == null) materials = Resources.Load<GameMaterials>("GameMaterials");
            if (materials == null)
            {
                Debug.LogError("[PigeonRush] GameMaterials não encontrado: a cidade ficará sem materiais.");
                materials = ScriptableObject.CreateInstance<GameMaterials>();
            }

            rng = seed != 0 ? new System.Random(seed) : new System.Random();
            factory = new WorldFactory(materials);

            var poolRoot = new GameObject("Pools").transform;
            poolRoot.SetParent(transform, false);

            segmentPool = new ObjectPool("Segments", factory.CreateSegment, poolRoot, initialSegments + 2);
            foodPool = new ObjectPool("Food", factory.CreateFood, poolRoot, 24);
            foreach (ObstacleKind kind in Enum.GetValues(typeof(ObstacleKind)))
            {
                ObstacleKind k = kind;
                obstaclePools[k] = new ObjectPool("Obstacle " + k, () => factory.CreateObstacle(k), poolRoot, 3);
            }
            foreach (WindKind kind in Enum.GetValues(typeof(WindKind)))
            {
                WindKind k = kind;
                windPools[k] = new ObjectPool("Wind " + k, () => factory.CreateWind(k), poolRoot, 1);
            }
            foreach (PowerupType type in Enum.GetValues(typeof(PowerupType)))
            {
                if (type == PowerupType.None) continue;
                PowerupType t = type;
                powerupPools[t] = new ObjectPool("Powerup " + t, () => factory.CreatePowerup(t), poolRoot, 1);
            }
        }

        private void Start()
        {
            worldStartZ = (pigeon != null ? pigeon.transform.position.z : 0f) + startOffset;
            nextTileLocation = new Vector3(0f, 0f, worldStartZ);
            for (int i = 0; i < initialSegments; i++)
                SpawnNextTile();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (pigeon == null) return;
            // Rede de segurança: se o gatilho de fim de bloco não disparar, recicla por distância.
            float z = pigeon.transform.position.z;
            foreach (var seg in activeSegments)
            {
                if (!seg.Passed && seg.EndZ < z - 2f)
                {
                    OnTileEnd(seg);
                    break; // a lista mudou
                }
            }
        }

        /// <summary>Chamado pelo TileEndBehaviour quando o pombo atravessa o fim de um bloco.</summary>
        public void OnTileEnd(CitySegment segment)
        {
            if (segment == null || segment.Passed) return;
            segment.Passed = true;
            SpawnNextTile();
            StartCoroutine(RecycleLater(segment, recycleDelay));
        }

        private IEnumerator RecycleLater(CitySegment segment, float delay)
        {
            yield return new WaitForSeconds(delay);
            Recycle(segment);
        }

        /// <summary>Gera um bloco no próximo ponto de spawn (SpawnNextTile da Aula 2).</summary>
        public CitySegment SpawnNextTile()
        {
            var go = segmentPool.Get();
            go.transform.SetPositionAndRotation(nextTileLocation, Quaternion.identity);
            var seg = go.GetComponent<CitySegment>();
            seg.Index = segmentsSpawned++;

            float distanceAtSegment = nextTileLocation.z - worldStartZ + startOffset;
            var zone = difficulty != null ? difficulty.ZoneForDistance(distanceAtSegment) : DifficultyManager.DefaultZones()[0];
            seg.Setup(zone, rng);

            if (seg.Index >= safeSegments)
                Populate(seg, zone, distanceAtSegment);

            activeSegments.AddLast(seg);
            nextTileLocation = seg.nextSpawnPoint.position;
            return seg;
        }

        private void Recycle(CitySegment seg)
        {
            if (seg == null) return;
            foreach (var item in seg.Contents)
            {
                if (item == null) continue;
                var pooled = item.GetComponent<PooledObject>();
                if (pooled != null) pooled.ReturnToPool();
            }
            seg.Contents.Clear();
            activeSegments.Remove(seg);
            segmentPool.Release(seg.gameObject);
        }

        private void Populate(CitySegment seg, DifficultyManager.ZoneDefinition zone, float distance)
        {
            occupied.Clear();
            Vector3 origin = seg.transform.position;

            // Obstáculos nos "pontos de spawn" do bloco (como os ObstacleSpawn da Aula 3).
            int count = difficulty != null ? difficulty.ObstaclesForDistance(distance) : 1;
            var slots = new List<float>(Slots);
            for (int i = 0; i < count && slots.Count > 0; i++)
            {
                int s = rng.Next(slots.Count);
                float z = slots[s] + ObstacleBehaviour.Range(rng, -2f, 2f);
                slots.RemoveAt(s);

                ObstacleKind kind = difficulty != null ? difficulty.PickObstacle(zone, rng) : (ObstacleKind)rng.Next(7);
                var obstacle = obstaclePools[kind].Get().GetComponent<ObstacleBehaviour>();
                obstacle.transform.SetParent(seg.transform, true);
                obstacle.Place(origin + new Vector3(0f, 0f, z), rng);
                seg.Contents.Add(obstacle.gameObject);
                RegisterBounds(obstacle.gameObject);
            }

            // Trilha de migalhas.
            float trailZ = ObstacleBehaviour.Range(rng, 2f, 30f);
            float x = ObstacleBehaviour.Range(rng, -6f, 6f);
            float y = ObstacleBehaviour.Range(rng, 2.5f, 12f);
            float dx = ObstacleBehaviour.Range(rng, -0.6f, 0.6f);
            float dy = ObstacleBehaviour.Range(rng, -0.4f, 0.4f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = origin + new Vector3(Mathf.Clamp(x + dx * i, -7f, 7f), Mathf.Clamp(y + dy * i, 1.5f, 15f), trailZ + i * 2.2f);
                if (IsOccupied(p, 1.2f)) continue;
                var food = foodPool.Get();
                food.transform.SetParent(seg.transform, true);
                food.transform.position = p;
                seg.Contents.Add(food);
            }

            // Corrente de ar.
            if (rng.NextDouble() < windChance)
            {
                WindKind kind = PickWind(distance);
                var wind = windPools[kind].Get();
                wind.transform.SetParent(seg.transform, true);
                wind.transform.position = origin + new Vector3(ObstacleBehaviour.Range(rng, -4.5f, 4.5f), 0f, ObstacleBehaviour.Range(rng, 12f, 28f));
                seg.Contents.Add(wind);
            }

            // Power-up.
            if (seg.Index >= safeSegments + 2 && rng.NextDouble() < powerupChance)
            {
                var type = (PowerupType)(1 + rng.Next(4));
                Vector3 p = origin + new Vector3(ObstacleBehaviour.Range(rng, -6f, 6f), ObstacleBehaviour.Range(rng, 3f, 11f), ObstacleBehaviour.Range(rng, 4f, 36f));
                if (!IsOccupied(p, 1.5f))
                {
                    var power = powerupPools[type].Get();
                    power.transform.SetParent(seg.transform, true);
                    power.transform.position = p;
                    seg.Contents.Add(power);
                }
            }
        }

        private WindKind PickWind(float distance)
        {
            double r = rng.NextDouble();
            bool allowTurbulence = distance >= turbulenceMinDistance;
            if (allowTurbulence && r < 0.25) return WindKind.Turbulence;
            return rng.NextDouble() < 0.6 ? WindKind.Updraft : WindKind.Tailwind;
        }

        private void RegisterBounds(GameObject go)
        {
            Physics.SyncTransforms();
            foreach (var c in go.GetComponentsInChildren<Collider>())
            {
                Bounds b = c.bounds;
                b.Expand(new Vector3(0f, 0f, go.GetComponent<ObstacleMover>() != null ? 2f : 0.5f));
                if (go.GetComponent<ObstacleMover>() != null) b.Expand(new Vector3(12f, 0f, 0f));
                occupied.Add(b);
            }
        }

        private bool IsOccupied(Vector3 p, float radius)
        {
            foreach (var b in occupied)
            {
                if (b.SqrDistance(p) < radius * radius) return true;
            }
            return false;
        }
    }
}
