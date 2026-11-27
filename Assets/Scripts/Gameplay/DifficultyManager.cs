using System;
using System.Collections.Generic;
using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Controla a velocidade crescente, a quantidade de obstáculos por bloco e a
    /// progressão das zonas da cidade: Centro → Bairro residencial → Parque →
    /// Zona industrial → Centro noturno (e recomeça o ciclo, mais rápido).
    /// </summary>
    public class DifficultyManager : MonoBehaviour
    {
        [Serializable]
        public class ZoneDefinition
        {
            public string name;
            public Color skyColor;
            public Color fogColor;
            public Color groundColor;
            public Color[] buildingColors;
            public Color windowColor;
            public float windowGlow;
            public float lightIntensity = 1.1f;
            public Color lightColor = Color.white;
            public float minBuildingHeight = 10f;
            public float maxBuildingHeight = 30f;
            [Tooltip("Peso de cada obstáculo: Fios, Outdoor, Antena, Prédio, Árvore, Drone, Pássaro")]
            public float[] obstacleWeights = { 1, 1, 1, 1, 1, 1, 1 };
        }

        [Header("Velocidade")]
        public float baseSpeed = 12f;
        public float maxSpeed = 30f;
        [Tooltip("Ganho de velocidade por segundo de voo.")]
        public float speedGainPerSecond = 0.12f;

        [Header("Densidade")]
        [Tooltip("A cada quantos metros entra mais um obstáculo por bloco.")]
        public float metersPerExtraObstacle = 350f;
        public int maxObstaclesPerSegment = 3;

        [Header("Zonas")]
        public float zoneLength = 500f;
        public List<ZoneDefinition> zones = new List<ZoneDefinition>();

        [SerializeField] private PigeonFlightController pigeon;
        [SerializeField] private Light sun;
        [SerializeField] private Camera mainCamera;

        private int currentZoneIndex = -1;

        public float Elapsed { get; private set; }
        public float CurrentSpeed => Mathf.Min(maxSpeed, baseSpeed + speedGainPerSecond * Elapsed);
        public ZoneDefinition CurrentZone => ZoneForDistance(pigeon != null ? pigeon.DistanceTravelled : 0f);
        public int CurrentZoneIndex => Mathf.Max(0, currentZoneIndex);

        private void Awake()
        {
            if (zones == null || zones.Count == 0) zones = DefaultZones();
            if (pigeon == null) pigeon = FindAnyObjectByType<PigeonFlightController>();
            if (mainCamera == null) mainCamera = Camera.main;
            if (sun == null)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { sun = l; break; }
            }
        }

        private void Start()
        {
            ApplyAmbience(ZoneForDistance(0f), 1f);
            UpdateZone(true);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPlaying)
                Elapsed += Time.deltaTime;

            UpdateZone(false);
            ApplyAmbience(CurrentZone, 1f - Mathf.Exp(-1.5f * Time.deltaTime));
        }

        public int ZoneIndexForDistance(float meters)
        {
            if (zones.Count == 0) return 0;
            return Mathf.FloorToInt(Mathf.Max(0f, meters) / zoneLength) % zones.Count;
        }

        public ZoneDefinition ZoneForDistance(float meters)
        {
            if (zones == null || zones.Count == 0) zones = DefaultZones();
            return zones[ZoneIndexForDistance(meters)];
        }

        public int ObstaclesForDistance(float meters)
        {
            return Mathf.Clamp(1 + Mathf.FloorToInt(Mathf.Max(0f, meters) / metersPerExtraObstacle), 1, maxObstaclesPerSegment);
        }

        /// <summary>Sorteia um tipo de obstáculo usando os pesos da zona.</summary>
        public ObstacleKind PickObstacle(ZoneDefinition zone, System.Random rng)
        {
            float[] w = zone.obstacleWeights;
            int count = Enum.GetValues(typeof(ObstacleKind)).Length;
            float total = 0f;
            for (int i = 0; i < count && i < w.Length; i++) total += Mathf.Max(0f, w[i]);
            if (total <= 0f) return (ObstacleKind)rng.Next(count);

            float roll = (float)rng.NextDouble() * total;
            for (int i = 0; i < count && i < w.Length; i++)
            {
                roll -= Mathf.Max(0f, w[i]);
                if (roll <= 0f) return (ObstacleKind)i;
            }
            return ObstacleKind.Building;
        }

        private void UpdateZone(bool force)
        {
            float d = pigeon != null ? pigeon.DistanceTravelled : 0f;
            int index = ZoneIndexForDistance(d);
            if (index == currentZoneIndex && !force) return;
            currentZoneIndex = index;
            EventBus.RaiseZone(zones[index].name);
            if (!force) EventBus.RaiseToast("Nova zona: " + zones[index].name);
        }

        private void ApplyAmbience(ZoneDefinition zone, float t)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 150f;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, zone.fogColor, t);
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, zone.skyColor * 0.6f, t);
            if (mainCamera != null)
            {
                mainCamera.clearFlags = CameraClearFlags.SolidColor;
                mainCamera.backgroundColor = Color.Lerp(mainCamera.backgroundColor, zone.skyColor, t);
            }
            if (sun != null)
            {
                sun.intensity = Mathf.Lerp(sun.intensity, zone.lightIntensity, t);
                sun.color = Color.Lerp(sun.color, zone.lightColor, t);
            }
        }

        public static List<ZoneDefinition> DefaultZones()
        {
            return new List<ZoneDefinition>
            {
                new ZoneDefinition
                {
                    name = "Centro",
                    skyColor = new Color(0.55f, 0.75f, 0.95f), fogColor = new Color(0.7f, 0.82f, 0.95f),
                    groundColor = new Color(0.28f, 0.28f, 0.3f),
                    buildingColors = new[] { new Color(0.75f, 0.72f, 0.68f), new Color(0.6f, 0.65f, 0.72f), new Color(0.82f, 0.78f, 0.7f) },
                    windowColor = new Color(0.45f, 0.6f, 0.75f), windowGlow = 0f,
                    lightIntensity = 1.2f, lightColor = new Color(1f, 0.97f, 0.9f),
                    minBuildingHeight = 16f, maxBuildingHeight = 34f,
                    obstacleWeights = new float[] { 1.2f, 1.2f, 1f, 1.2f, 0.4f, 0.8f, 0.6f }
                },
                new ZoneDefinition
                {
                    name = "Bairro residencial",
                    skyColor = new Color(0.62f, 0.8f, 0.98f), fogColor = new Color(0.78f, 0.88f, 0.98f),
                    groundColor = new Color(0.32f, 0.3f, 0.3f),
                    buildingColors = new[] { new Color(0.9f, 0.7f, 0.55f), new Color(0.95f, 0.88f, 0.65f), new Color(0.7f, 0.82f, 0.7f) },
                    windowColor = new Color(0.55f, 0.65f, 0.7f), windowGlow = 0f,
                    lightIntensity = 1.25f, lightColor = new Color(1f, 0.95f, 0.85f),
                    minBuildingHeight = 7f, maxBuildingHeight = 16f,
                    obstacleWeights = new float[] { 1.6f, 0.8f, 0.8f, 0.8f, 1.2f, 0.8f, 0.8f }
                },
                new ZoneDefinition
                {
                    name = "Parque",
                    skyColor = new Color(0.6f, 0.85f, 0.95f), fogColor = new Color(0.75f, 0.9f, 0.85f),
                    groundColor = new Color(0.3f, 0.55f, 0.28f),
                    buildingColors = new[] { new Color(0.45f, 0.6f, 0.4f), new Color(0.55f, 0.5f, 0.4f) },
                    windowColor = new Color(0.4f, 0.5f, 0.4f), windowGlow = 0f,
                    lightIntensity = 1.3f, lightColor = new Color(1f, 1f, 0.9f),
                    minBuildingHeight = 4f, maxBuildingHeight = 9f,
                    obstacleWeights = new float[] { 0.5f, 0.6f, 0.3f, 0.3f, 2.5f, 1f, 1.5f }
                },
                new ZoneDefinition
                {
                    name = "Zona industrial",
                    skyColor = new Color(0.7f, 0.68f, 0.6f), fogColor = new Color(0.72f, 0.68f, 0.6f),
                    groundColor = new Color(0.25f, 0.24f, 0.22f),
                    buildingColors = new[] { new Color(0.5f, 0.45f, 0.4f), new Color(0.6f, 0.4f, 0.3f), new Color(0.45f, 0.48f, 0.5f) },
                    windowColor = new Color(0.35f, 0.38f, 0.35f), windowGlow = 0f,
                    lightIntensity = 1f, lightColor = new Color(1f, 0.88f, 0.75f),
                    minBuildingHeight = 10f, maxBuildingHeight = 22f,
                    obstacleWeights = new float[] { 1.5f, 0.6f, 2f, 1.2f, 0.2f, 1.2f, 0.5f }
                },
                new ZoneDefinition
                {
                    name = "Centro noturno",
                    skyColor = new Color(0.06f, 0.07f, 0.16f), fogColor = new Color(0.08f, 0.09f, 0.18f),
                    groundColor = new Color(0.12f, 0.12f, 0.15f),
                    buildingColors = new[] { new Color(0.22f, 0.22f, 0.3f), new Color(0.18f, 0.2f, 0.25f) },
                    windowColor = new Color(1f, 0.85f, 0.45f), windowGlow = 1.6f,
                    lightIntensity = 0.45f, lightColor = new Color(0.6f, 0.65f, 1f),
                    minBuildingHeight = 16f, maxBuildingHeight = 36f,
                    obstacleWeights = new float[] { 1f, 1.5f, 1f, 1.2f, 0.3f, 1.5f, 0.6f }
                },
            };
        }
    }
}
