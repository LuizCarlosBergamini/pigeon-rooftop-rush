using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Fábrica procedural: monta blocos da cidade, obstáculos, comida, power-ups e
    /// correntes de ar a partir de primitivas. Os objetos criados aqui são
    /// guardados nos pools do SpawnManager e reaproveitados.
    /// </summary>
    public class WorldFactory
    {
        private readonly GameMaterials m;

        public WorldFactory(GameMaterials materials)
        {
            m = materials;
        }

        // ------------------------------------------------------------ utilitários

        public static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, Vector3? euler = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                // Em Play o objeto pode nascer dentro de um callback de física: Destroy adiado.
                col.enabled = false;
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public static GameObject Empty(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        private static BoxCollider TriggerBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = center;
            box.size = size;
            return box;
        }

        // ------------------------------------------------------------ pombo

        /// <summary>Monta o modelo do pombo. Retorna as asas para animação.</summary>
        public static void BuildPigeonModel(Transform parent, GameMaterials m, out Transform leftWing, out Transform rightWing)
        {
            Part("Body", PrimitiveType.Sphere, parent, Vector3.zero, new Vector3(0.62f, 0.55f, 0.95f), m.pigeonBody);
            Part("Neck", PrimitiveType.Sphere, parent, new Vector3(0f, 0.18f, 0.33f), new Vector3(0.42f, 0.4f, 0.4f), m.pigeonNeck);
            Part("Head", PrimitiveType.Sphere, parent, new Vector3(0f, 0.36f, 0.5f), new Vector3(0.36f, 0.34f, 0.38f), m.pigeonHead);
            Part("Beak", PrimitiveType.Cube, parent, new Vector3(0f, 0.32f, 0.72f), new Vector3(0.08f, 0.07f, 0.16f), m.beak);
            Part("EyeL", PrimitiveType.Sphere, parent, new Vector3(-0.14f, 0.42f, 0.6f), Vector3.one * 0.07f, m.eye);
            Part("EyeR", PrimitiveType.Sphere, parent, new Vector3(0.14f, 0.42f, 0.6f), Vector3.one * 0.07f, m.eye);
            Part("Tail", PrimitiveType.Cube, parent, new Vector3(0f, 0.05f, -0.6f), new Vector3(0.38f, 0.06f, 0.4f), m.pigeonWing, new Vector3(-10f, 0f, 0f));

            leftWing = Empty("LeftWingPivot", parent, new Vector3(-0.22f, 0.12f, 0.02f)).transform;
            Part("LeftWing", PrimitiveType.Cube, leftWing, new Vector3(-0.5f, 0f, 0f), new Vector3(1.0f, 0.05f, 0.48f), m.pigeonWing);
            Part("LeftTip", PrimitiveType.Cube, leftWing, new Vector3(-1.05f, 0f, -0.08f), new Vector3(0.3f, 0.04f, 0.34f), m.pigeonNeck);

            rightWing = Empty("RightWingPivot", parent, new Vector3(0.22f, 0.12f, 0.02f)).transform;
            Part("RightWing", PrimitiveType.Cube, rightWing, new Vector3(0.5f, 0f, 0f), new Vector3(1.0f, 0.05f, 0.48f), m.pigeonWing);
            Part("RightTip", PrimitiveType.Cube, rightWing, new Vector3(1.05f, 0f, -0.08f), new Vector3(0.3f, 0.04f, 0.34f), m.pigeonNeck);
        }

        // ------------------------------------------------------------ cidade

        public GameObject CreateSegment()
        {
            var root = new GameObject("City Segment");
            var seg = root.AddComponent<CitySegment>();
            float L = CitySegment.Length;

            var street = Part("Street", PrimitiveType.Cube, root.transform, new Vector3(0f, -0.1f, L / 2f), new Vector3(20f, 0.2f, L), m.street);
            seg.ground = street.GetComponent<Renderer>();
            for (int i = 0; i < 4; i++)
                Part("LaneMark", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.01f, 5f + i * 10f), new Vector3(0.25f, 0.02f, 4f), m.laneMark);
            Part("SidewalkL", PrimitiveType.Cube, root.transform, new Vector3(-11f, 0.15f, L / 2f), new Vector3(2f, 0.3f, L), m.sidewalk);
            Part("SidewalkR", PrimitiveType.Cube, root.transform, new Vector3(11f, 0.15f, L / 2f), new Vector3(2f, 0.3f, L), m.sidewalk);

            // Três prédios de cada lado do corredor de voo.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float width = 8f;
                    float depth = 12.5f;
                    var b = Empty(side < 0 ? "BuildingL" : "BuildingR", root.transform,
                        new Vector3(side * (12f + width / 2f), 0f, depth / 2f + i * (L / 3f))).transform;
                    b.localScale = new Vector3(width, 18f, depth);
                    var block = Part("Block", PrimitiveType.Cube, b, new Vector3(0f, 0.5f, 0f), Vector3.one, m.building);
                    var facade = Part("Windows", PrimitiveType.Cube, b, new Vector3(-side * 0.505f, 0.52f, 0f), new Vector3(0.02f, 0.86f, 0.8f), m.windows);
                    Part("Roof", PrimitiveType.Cube, b, new Vector3(0f, 1.0f, 0f), new Vector3(1.04f, 0.02f, 1.04f), m.roof);
                    seg.sideBuildings.Add(b);
                    seg.buildingRenderers.Add(block.GetComponent<Renderer>());
                    seg.windowRenderers.Add(facade.GetComponent<Renderer>());
                }
            }

            seg.nextSpawnPoint = Empty("Next Spawn Point", root.transform, new Vector3(0f, 0f, L)).transform;

            var end = Empty("Tile End", root.transform, new Vector3(0f, 0f, L));
            TriggerBox(end, new Vector3(0f, 30f, 0f), new Vector3(20f, 60f, 1f));
            end.AddComponent<TileEndBehaviour>().segment = seg;

            return root;
        }

        // ------------------------------------------------------------ obstáculos

        public GameObject CreateObstacle(ObstacleKind kind)
        {
            switch (kind)
            {
                case ObstacleKind.PowerLines: return CreatePowerLines();
                case ObstacleKind.Billboard: return CreateBillboard();
                case ObstacleKind.Antenna: return CreateAntenna();
                case ObstacleKind.Building: return CreateBuilding();
                case ObstacleKind.Tree: return CreateTree();
                case ObstacleKind.Drone: return CreateDrone();
                default: return CreateBird();
            }
        }

        private static ObstacleBehaviour NewObstacle(string name, ObstacleKind kind, string displayName, out GameObject root)
        {
            root = new GameObject(name);
            var o = root.AddComponent<ObstacleBehaviour>();
            o.Kind = kind;
            o.DisplayName = displayName;
            return o;
        }

        private GameObject CreatePowerLines()
        {
            var o = NewObstacle("Obstacle PowerLines", ObstacleKind.PowerLines, "fios elétricos", out var root);
            for (int side = -1; side <= 1; side += 2)
            {
                Part("Pole", PrimitiveType.Cylinder, root.transform, new Vector3(side * 8.7f, 7f, 0f), new Vector3(0.35f, 7f, 0.35f), m.pole);
            }
            var wires = Empty("Wires", root.transform, new Vector3(0f, 6f, 0f));
            for (int i = 0; i < 3; i++)
                Part("Wire", PrimitiveType.Cylinder, wires.transform, new Vector3(0f, i * 0.6f, 0f), new Vector3(0.06f, 8.7f, 0.06f), m.wire, new Vector3(0f, 0f, 90f));
            TriggerBox(wires, new Vector3(0f, 0.6f, 0f), new Vector3(17.4f, 1.5f, 0.5f));
            o.PartA = wires.transform;
            o.Configure = (ob, rng) =>
            {
                ob.PartA.localPosition = new Vector3(0f, ObstacleBehaviour.Range(rng, 2.5f, 12.5f), 0f);
            };
            return root;
        }

        private GameObject CreateBillboard()
        {
            var o = NewObstacle("Obstacle Billboard", ObstacleKind.Billboard, "outdoor", out var root);
            var pole = Part("Pole", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 3f, 0f), new Vector3(0.4f, 3f, 0.4f), m.pole);
            var panel = Empty("Panel", root.transform, new Vector3(0f, 6f, 0f));
            Part("Frame", PrimitiveType.Cube, panel.transform, Vector3.zero, new Vector3(6.2f, 3.2f, 0.3f), m.billboardFrame);
            Part("Face", PrimitiveType.Cube, panel.transform, new Vector3(0f, 0f, -0.16f), new Vector3(5.8f, 2.8f, 0.02f), m.billboardFace);
            TriggerBox(panel, Vector3.zero, new Vector3(6.2f, 3.2f, 0.6f));
            o.PartA = panel.transform;
            o.PartB = pole.transform;
            o.ExtraCollider = TriggerBox(root, new Vector3(0f, 3f, 0f), new Vector3(0.5f, 6f, 0.5f));
            o.Configure = (ob, rng) =>
            {
                float y = ObstacleBehaviour.Range(rng, 3.5f, 11f);
                ob.transform.position += new Vector3(ObstacleBehaviour.Range(rng, -5f, 5f), 0f, 0f);
                ob.PartA.localPosition = new Vector3(0f, y, 0f);
                ob.PartB.localPosition = new Vector3(0f, y / 2f, 0f);
                ob.PartB.localScale = new Vector3(0.4f, y / 2f, 0.4f);
                ob.ExtraCollider.center = new Vector3(0f, y / 2f, 0f);
                ob.ExtraCollider.size = new Vector3(0.5f, y, 0.5f);
            };
            return root;
        }

        private GameObject CreateAntenna()
        {
            var o = NewObstacle("Obstacle Antenna", ObstacleKind.Antenna, "antena", out var root);
            var body = Empty("Body", root.transform, Vector3.zero);
            Part("Mast", PrimitiveType.Cylinder, body.transform, new Vector3(0f, 5f, 0f), new Vector3(0.25f, 5f, 0.25f), m.antenna);
            for (int i = 0; i < 3; i++)
                Part("Bar", PrimitiveType.Cube, body.transform, new Vector3(0f, 5f + i * 1.6f, 0f), new Vector3(2.4f - i * 0.5f, 0.12f, 0.12f), m.antenna);
            Part("Light", PrimitiveType.Sphere, body.transform, new Vector3(0f, 10.1f, 0f), Vector3.one * 0.35f, m.redLight);
            TriggerBox(body, new Vector3(0f, 5f, 0f), new Vector3(1.2f, 10.2f, 0.5f));
            TriggerBox(body, new Vector3(0f, 6.6f, 0f), new Vector3(2.4f, 3.4f, 0.3f));
            o.PartA = body.transform;
            o.Configure = (ob, rng) =>
            {
                ob.transform.position += new Vector3(ObstacleBehaviour.Range(rng, -6f, 6f), 0f, 0f);
                ob.PartA.localScale = new Vector3(1f, ObstacleBehaviour.Range(rng, 0.8f, 1.8f), 1f);
            };
            return root;
        }

        private GameObject CreateBuilding()
        {
            var o = NewObstacle("Obstacle Building", ObstacleKind.Building, "prédio", out var root);
            var body = Empty("Body", root.transform, Vector3.zero);
            Part("Block", PrimitiveType.Cube, body.transform, new Vector3(0f, 0.5f, 0f), Vector3.one, m.building);
            Part("WindowsFront", PrimitiveType.Cube, body.transform, new Vector3(0f, 0.52f, -0.505f), new Vector3(0.8f, 0.86f, 0.02f), m.windows);
            Part("Roof", PrimitiveType.Cube, body.transform, new Vector3(0f, 1f, 0f), new Vector3(1.04f, 0.02f, 1.04f), m.roof);
            TriggerBox(body, new Vector3(0f, 0.5f, 0f), Vector3.one);
            o.PartA = body.transform;
            o.Configure = (ob, rng) =>
            {
                ob.transform.position += new Vector3(ObstacleBehaviour.Range(rng, -5f, 5f), 0f, 0f);
                ob.PartA.localScale = new Vector3(ObstacleBehaviour.Range(rng, 4f, 6.5f), ObstacleBehaviour.Range(rng, 5f, 14f), 6f);
            };
            return root;
        }

        private GameObject CreateTree()
        {
            var o = NewObstacle("Obstacle Tree", ObstacleKind.Tree, "árvore", out var root);
            var body = Empty("Body", root.transform, Vector3.zero);
            Part("Trunk", PrimitiveType.Cylinder, body.transform, new Vector3(0f, 1.5f, 0f), new Vector3(0.45f, 1.5f, 0.45f), m.treeTrunk);
            Part("Crown", PrimitiveType.Sphere, body.transform, new Vector3(0f, 4f, 0f), new Vector3(3.4f, 3f, 3.4f), m.treeLeaves);
            Part("CrownTop", PrimitiveType.Sphere, body.transform, new Vector3(0.3f, 5.4f, 0.2f), new Vector3(2.2f, 2f, 2.2f), m.treeLeaves);
            TriggerBox(body, new Vector3(0f, 3.3f, 0f), new Vector3(3f, 6.6f, 3f));
            o.PartA = body.transform;
            o.Configure = (ob, rng) =>
            {
                ob.transform.position += new Vector3(ObstacleBehaviour.Range(rng, -6f, 6f), 0f, 0f);
                ob.PartA.localScale = Vector3.one * ObstacleBehaviour.Range(rng, 1f, 1.7f);
            };
            return root;
        }

        private GameObject CreateDrone()
        {
            var o = NewObstacle("Obstacle Drone", ObstacleKind.Drone, "drone", out var root);
            var body = Empty("Body", root.transform, Vector3.zero);
            body.transform.localScale = Vector3.one * 1.6f;
            Part("Core", PrimitiveType.Cube, body.transform, Vector3.zero, new Vector3(0.6f, 0.2f, 0.6f), m.droneBody);
            Part("ArmA", PrimitiveType.Cube, body.transform, Vector3.zero, new Vector3(1.4f, 0.06f, 0.08f), m.droneBody, new Vector3(0f, 45f, 0f));
            Part("ArmB", PrimitiveType.Cube, body.transform, Vector3.zero, new Vector3(1.4f, 0.06f, 0.08f), m.droneBody, new Vector3(0f, -45f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                var rotor = Part("Rotor", PrimitiveType.Cylinder, body.transform, new Vector3(Mathf.Cos(a) * 0.5f, 0.08f, Mathf.Sin(a) * 0.5f), new Vector3(0.5f, 0.01f, 0.5f), m.droneRotor);
                rotor.AddComponent<Spinner>().degreesPerSecond = new Vector3(0f, 1440f, 0f);
            }
            Part("Led", PrimitiveType.Sphere, body.transform, new Vector3(0f, -0.1f, 0.3f), Vector3.one * 0.12f, m.redLight);
            TriggerBox(body, Vector3.zero, new Vector3(1.3f, 0.4f, 1.3f));
            var mover = root.AddComponent<ObstacleMover>();
            mover.mode = ObstacleMover.Mode.SideToSide;
            o.Configure = (ob, rng) =>
            {
                ob.transform.position += new Vector3(ObstacleBehaviour.Range(rng, -3f, 3f), ObstacleBehaviour.Range(rng, 2.5f, 13f), 0f);
                var mv = ob.GetComponent<ObstacleMover>();
                mv.amplitude = ObstacleBehaviour.Range(rng, 3f, 6f);
                mv.frequency = ObstacleBehaviour.Range(rng, 0.25f, 0.55f);
            };
            return root;
        }

        private GameObject CreateBird()
        {
            var o = NewObstacle("Obstacle Bird", ObstacleKind.Bird, "outro pássaro", out var root);
            var body = Empty("Body", root.transform, Vector3.zero);
            body.transform.localScale = Vector3.one * 1.4f;
            body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // voa em direção ao jogador
            Part("Torso", PrimitiveType.Sphere, body.transform, Vector3.zero, new Vector3(0.45f, 0.4f, 0.9f), m.birdBody);
            Part("Head", PrimitiveType.Sphere, body.transform, new Vector3(0f, 0.15f, 0.45f), Vector3.one * 0.3f, m.birdBody);
            Part("Beak", PrimitiveType.Cube, body.transform, new Vector3(0f, 0.12f, 0.65f), new Vector3(0.07f, 0.06f, 0.18f), m.birdBeak);
            var lw = Empty("LW", body.transform, new Vector3(-0.15f, 0.08f, 0f)).transform;
            Part("Wing", PrimitiveType.Cube, lw, new Vector3(-0.55f, 0f, 0f), new Vector3(1.1f, 0.04f, 0.4f), m.birdBody);
            var rw = Empty("RW", body.transform, new Vector3(0.15f, 0.08f, 0f)).transform;
            Part("Wing", PrimitiveType.Cube, rw, new Vector3(0.55f, 0f, 0f), new Vector3(1.1f, 0.04f, 0.4f), m.birdBody);
            var flapper = body.AddComponent<WingFlapper>();
            flapper.left = lw;
            flapper.right = rw;
            var sphere = body.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.5f;
            var mover = root.AddComponent<ObstacleMover>();
            mover.mode = ObstacleMover.Mode.Oncoming;
            o.Configure = (ob, rng) =>
            {
                ob.transform.position += new Vector3(ObstacleBehaviour.Range(rng, -6f, 6f), ObstacleBehaviour.Range(rng, 2.5f, 13f), 0f);
                var mv = ob.GetComponent<ObstacleMover>();
                mv.speed = ObstacleBehaviour.Range(rng, 3f, 6f);
                mv.frequency = ObstacleBehaviour.Range(rng, 0.3f, 0.6f);
            };
            return root;
        }

        // ------------------------------------------------------------ coletáveis

        public GameObject CreateFood()
        {
            var root = new GameObject("Food Crumbs");
            var c = root.AddComponent<Collectible>();
            c.Kind = CollectibleKind.Food;
            var visual = Empty("Visual", root.transform, Vector3.zero).transform;
            Part("Crumb", PrimitiveType.Cube, visual, Vector3.zero, Vector3.one * 0.35f, m.food, new Vector3(20f, 30f, 10f));
            Part("Crumb2", PrimitiveType.Cube, visual, new Vector3(0.22f, -0.08f, 0.1f), Vector3.one * 0.2f, m.food, new Vector3(5f, 60f, 30f));
            c.visual = visual;
            var sphere = root.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 0.9f;
            return root;
        }

        public GameObject CreatePowerup(PowerupType type)
        {
            var root = new GameObject("Powerup " + type);
            var c = root.AddComponent<Collectible>();
            c.Kind = CollectibleKind.Powerup;
            c.Powerup = type;
            var visual = Empty("Visual", root.transform, Vector3.zero).transform;
            switch (type)
            {
                case PowerupType.Shield:
                    Part("Orb", PrimitiveType.Sphere, visual, Vector3.zero, Vector3.one * 1.1f, m.powerShield);
                    Part("Core", PrimitiveType.Sphere, visual, Vector3.zero, Vector3.one * 0.5f, m.powerShield);
                    break;
                case PowerupType.SuperGlider:
                    Part("Feather", PrimitiveType.Capsule, visual, Vector3.zero, new Vector3(0.35f, 0.7f, 0.12f), m.powerGlider, new Vector3(0f, 0f, 30f));
                    Part("Feather2", PrimitiveType.Capsule, visual, new Vector3(0.3f, 0f, 0f), new Vector3(0.3f, 0.6f, 0.1f), m.powerGlider, new Vector3(0f, 0f, -20f));
                    break;
                case PowerupType.GoldenFeather:
                    Part("Feather", PrimitiveType.Capsule, visual, Vector3.zero, new Vector3(0.4f, 0.8f, 0.12f), m.powerGolden, new Vector3(0f, 0f, 25f));
                    break;
                default:
                    Part("MagnetBase", PrimitiveType.Cube, visual, new Vector3(0f, -0.3f, 0f), new Vector3(0.9f, 0.25f, 0.3f), m.powerMagnet);
                    Part("MagnetL", PrimitiveType.Cube, visual, new Vector3(-0.33f, 0.1f, 0f), new Vector3(0.25f, 0.6f, 0.3f), m.powerMagnet);
                    Part("MagnetR", PrimitiveType.Cube, visual, new Vector3(0.33f, 0.1f, 0f), new Vector3(0.25f, 0.6f, 0.3f), m.powerMagnet);
                    Part("Crumb", PrimitiveType.Cube, visual, new Vector3(0f, 0.25f, 0f), Vector3.one * 0.2f, m.food);
                    break;
            }
            c.visual = visual;
            var sphere = root.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 1.1f;
            return root;
        }

        // ------------------------------------------------------------ vento

        public GameObject CreateWind(WindKind kind)
        {
            var root = new GameObject("Wind " + kind);
            Vector3 size = new Vector3(5f, 14f, 14f);
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, size.y / 2f, 0f);
            box.size = size;

            Material mat = kind == WindKind.Updraft ? m.windUpdraft : kind == WindKind.Tailwind ? m.windTailwind : m.windTurbulence;
            Part("Volume", PrimitiveType.Cube, root.transform, new Vector3(0f, size.y / 2f, 0f), size, mat);

            var streakRoot = Empty("Streaks", root.transform, Vector3.zero).transform;
            var streaks = new Transform[18];
            Vector3 streakScale = kind == WindKind.Updraft ? new Vector3(0.07f, 0.9f, 0.07f)
                : kind == WindKind.Tailwind ? new Vector3(0.07f, 0.07f, 1.2f)
                : new Vector3(0.25f, 0.25f, 0.25f);
            for (int i = 0; i < streaks.Length; i++)
                streaks[i] = Part("Streak", PrimitiveType.Cube, streakRoot, Vector3.zero, streakScale, m.streak != null ? m.streak : mat).transform;

            var zone = root.AddComponent<WindZone>();
            zone.Kind = kind;
            zone.Strength = kind == WindKind.Updraft ? 7f : kind == WindKind.Tailwind ? 6f : 2.5f;
            zone.size = size;
            zone.streaks = streaks;
            return root;
        }
    }
}
