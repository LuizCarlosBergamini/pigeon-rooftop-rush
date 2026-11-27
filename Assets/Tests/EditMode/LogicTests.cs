using NUnit.Framework;
using UnityEngine;

namespace PigeonRush.Tests
{
    /// <summary>Testes de lógica pura (rodam sem entrar em Play).</summary>
    public class SensorCalibrationTests
    {
        private static Vector3 Gravity(float pitchDeg, float rollDeg)
        {
            // pitch: 0 = deitado (face para cima), 90 = em pé. roll positivo = lado direito desce.
            float p = pitchDeg * Mathf.Deg2Rad;
            float r = rollDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r), -Mathf.Sin(p) * Mathf.Cos(r), -Mathf.Cos(p) * Mathf.Cos(r));
        }

        [SetUp]
        public void SetUp()
        {
            SensorCalibration.ResetForTests();
            SensorCalibration.Calibrate(Gravity(45f, 0f));
        }

        [TearDown]
        public void TearDown() => SensorCalibration.ResetForTests();

        [Test]
        public void NeutralPositionGivesNoSteer()
        {
            Vector2 s = SensorCalibration.ToSteer(Gravity(45f, 0f));
            Assert.That(s.magnitude, Is.LessThan(0.01f));
        }

        [Test]
        public void SmallHandTremorIsIgnoredByDeadZone()
        {
            Vector2 s = SensorCalibration.ToSteer(Gravity(46f, 1f));
            Assert.AreEqual(Vector2.zero, s);
        }

        [Test]
        public void TiltRightTurnsRight()
        {
            Assert.That(SensorCalibration.ToSteer(Gravity(45f, 15f)).x, Is.GreaterThan(0.4f));
            Assert.That(SensorCalibration.ToSteer(Gravity(45f, -15f)).x, Is.LessThan(-0.4f));
        }

        [Test]
        public void PullTopTowardPlayerClimbsAndPushDives()
        {
            Assert.That(SensorCalibration.ToSteer(Gravity(65f, 0f)).y, Is.GreaterThan(0.5f), "puxar = subir");
            Assert.That(SensorCalibration.ToSteer(Gravity(25f, 0f)).y, Is.LessThan(-0.5f), "empurrar = mergulhar");
        }

        [Test]
        public void InvertYFlipsVerticalAxis()
        {
            SensorCalibration.InvertY = true;
            Assert.That(SensorCalibration.ToSteer(Gravity(65f, 0f)).y, Is.LessThan(-0.5f));
        }

        [Test]
        public void SteerIsClampedToUnitRange()
        {
            Vector2 s = SensorCalibration.ToSteer(Gravity(89f, 80f));
            Assert.That(Mathf.Abs(s.x), Is.LessThanOrEqualTo(1f));
            Assert.That(Mathf.Abs(s.y), Is.LessThanOrEqualTo(1f));
        }

        [Test]
        public void CalibrationIsPersisted()
        {
            SensorCalibration.Calibrate(Gravity(30f, 5f));
            Assert.IsTrue(SensorCalibration.HasCalibration);
            Assert.AreEqual(30f, SensorCalibration.BasePitch, 0.5f);
            Assert.AreEqual(5f, SensorCalibration.BaseRoll, 0.5f);
        }
    }

    public class ObjectPoolTests
    {
        private Transform root;

        [SetUp]
        public void SetUp() => root = new GameObject("PoolRoot").transform;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root.gameObject);

        [Test]
        public void PrewarmCreatesInactiveObjects()
        {
            var pool = new ObjectPool("t", () => new GameObject("item"), root, 5);
            Assert.AreEqual(5, pool.CountCreated);
            Assert.AreEqual(5, pool.CountInactive);
        }

        [Test]
        public void ReleasedObjectIsReused()
        {
            var pool = new ObjectPool("t", () => new GameObject("item"), root);
            GameObject a = pool.Get();
            pool.Release(a);
            GameObject b = pool.Get();
            Assert.AreSame(a, b);
            Assert.AreEqual(1, pool.CountCreated);
            Assert.IsTrue(b.activeSelf);
        }

        [Test]
        public void DoubleReleaseIsIgnored()
        {
            var pool = new ObjectPool("t", () => new GameObject("item"), root);
            GameObject a = pool.Get();
            pool.Release(a);
            pool.Release(a);
            Assert.AreEqual(1, pool.CountInactive);
            Assert.AreNotSame(pool.Get(), pool.Get());
        }

        [Test]
        public void ManyCyclesDoNotAllocateNewObjects()
        {
            var pool = new ObjectPool("t", () => new GameObject("item"), root, 3);
            for (int i = 0; i < 200; i++)
            {
                var x = pool.Get();
                var y = pool.Get();
                pool.Release(x);
                pool.Release(y);
            }
            Assert.AreEqual(3, pool.CountCreated);
        }
    }

    public class DifficultyTests
    {
        private GameObject go;
        private DifficultyManager difficulty;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("Difficulty");
            difficulty = go.AddComponent<DifficultyManager>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(go);

        [Test]
        public void ObstacleDensityGrowsWithDistanceAndCaps()
        {
            Assert.AreEqual(1, difficulty.ObstaclesForDistance(0f));
            Assert.AreEqual(2, difficulty.ObstaclesForDistance(400f));
            Assert.AreEqual(3, difficulty.ObstaclesForDistance(5000f));
        }

        [Test]
        public void ZonesFollowTheCityProgression()
        {
            Assert.AreEqual("Centro", difficulty.ZoneForDistance(0f).name);
            Assert.AreEqual("Bairro residencial", difficulty.ZoneForDistance(600f).name);
            Assert.AreEqual("Parque", difficulty.ZoneForDistance(1100f).name);
            Assert.AreEqual("Zona industrial", difficulty.ZoneForDistance(1600f).name);
            Assert.AreEqual("Centro noturno", difficulty.ZoneForDistance(2100f).name);
            Assert.AreEqual("Centro", difficulty.ZoneForDistance(2600f).name, "o ciclo recomeça");
        }

        [Test]
        public void ObstacleWeightsAreRespected()
        {
            var zone = new DifficultyManager.ZoneDefinition { obstacleWeights = new float[] { 0, 0, 0, 0, 1, 0, 0 } };
            var rng = new System.Random(1);
            for (int i = 0; i < 50; i++)
                Assert.AreEqual(ObstacleKind.Tree, difficulty.PickObstacle(zone, rng));
        }

        [Test]
        public void AllSevenObstacleKindsCanAppear()
        {
            var zone = DifficultyManager.DefaultZones()[0];
            var rng = new System.Random(7);
            var seen = new System.Collections.Generic.HashSet<ObstacleKind>();
            for (int i = 0; i < 500; i++) seen.Add(difficulty.PickObstacle(zone, rng));
            Assert.AreEqual(7, seen.Count);
        }

        [Test]
        public void SpeedStartsAtBase()
        {
            Assert.AreEqual(difficulty.baseSpeed, difficulty.CurrentSpeed, 0.001f);
        }
    }

    public class PowerupTests
    {
        private GameObject go;
        private PowerupManager powerups;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("Powerups");
            powerups = go.AddComponent<PowerupManager>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
            EventBus.ClearAll();
        }

        [Test]
        public void ActivatingPowerupMakesItActiveWithDuration()
        {
            powerups.Activate(PowerupType.GoldenFeather);
            Assert.IsTrue(powerups.IsActive(PowerupType.GoldenFeather));
            Assert.AreEqual(powerups.goldenFeatherDuration, powerups.Remaining(PowerupType.GoldenFeather), 0.001f);
            Assert.IsFalse(powerups.IsActive(PowerupType.Shield));
        }

        [Test]
        public void ShieldIsConsumedOnce()
        {
            powerups.Activate(PowerupType.Shield);
            Assert.IsTrue(powerups.ConsumeShield());
            Assert.IsFalse(powerups.ConsumeShield());
            Assert.IsFalse(powerups.IsActive(PowerupType.Shield));
        }

        [Test]
        public void SummaryListsActivePowerups()
        {
            powerups.Activate(PowerupType.MagneticCrumbs);
            StringAssert.Contains("Migalhas Magnéticas", powerups.ActiveSummary());
        }
    }
}
