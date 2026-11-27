using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PigeonRush.Tests
{
    /// <summary>Entrada controlada pelo teste (substitui sensor/teclado).</summary>
    public class ScriptedFlightInput : IFlightInput
    {
        public Vector2 SteerValue;
        public Func<float> AltitudeProvider;
        public float TargetAltitude = -1f;
        private bool pendingFlap, pendingDive, pendingBrake;

        public Vector2 Steer { get; private set; }
        public bool FlapThisFrame { get; private set; }
        public bool GlideHeld { get; set; }
        public bool DiveThisFrame { get; private set; }
        public bool BrakeThisFrame { get; private set; }
        public string Description => "Teste automatizado";

        public void QueueFlap() => pendingFlap = true;
        public void QueueDive() => pendingDive = true;
        public void QueueBrake() => pendingBrake = true;

        public void Enable() { }
        public void Disable() { }
        public void Calibrate() { }

        public void Tick()
        {
            FlapThisFrame = pendingFlap;
            DiveThisFrame = pendingDive;
            BrakeThisFrame = pendingBrake;
            pendingFlap = pendingDive = pendingBrake = false;

            Vector2 s = SteerValue;
            if (TargetAltitude > 0f && AltitudeProvider != null)
                s.y = AltitudeProvider() < TargetAltitude ? 1f : 0f; // piloto automático simples
            Steer = s;
        }
    }

    /// <summary>Testes de jogabilidade na cena Gameplay real.</summary>
    public class GameplayTests
    {
        private GameManager gm;
        private PigeonFlightController pigeon;
        private ScriptedFlightInput input;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SensorCalibration.ResetForTests();
            GameManager.SkipCalibrationOnNextLoad = false;
            EventBus.ClearAll();
            Time.timeScale = 1f;
            SceneManager.LoadScene("Gameplay");
            yield return null;
            yield return null;

            gm = GameManager.Instance;
            Assert.IsNotNull(gm, "GameManager não encontrado na cena");
            pigeon = gm.Pigeon;
            input = new ScriptedFlightInput { AltitudeProvider = () => pigeon.Altitude };
            gm.Input.OverrideInput(input);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            EventBus.ClearAll();
            SensorCalibration.ResetForTests();
        }

        [UnityTest]
        public IEnumerator StartsOnCalibrationScreen()
        {
            Assert.AreEqual(GameState.Calibration, gm.State);
            float z = pigeon.transform.position.z;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(z, pigeon.transform.position.z, 0.001f, "o pombo não voa antes de calibrar");
        }

        [Test]
        public void CityUsesTheProjectMaterials()
        {
            foreach (var seg in gm.Spawner.ActiveSegments)
            {
                var mat = seg.ground.sharedMaterial;
                Assert.IsNotNull(mat);
                Assert.AreEqual("Street", mat.name, "a rua deve usar o material Street (sem ele o build fica rosa)");
                Assert.AreEqual("Building", seg.buildingRenderers[0].sharedMaterial.name);
            }
        }

        [UnityTest]
        public IEnumerator FliesForwardAndRecyclesCitySegmentsWithPooling()
        {
            input.TargetAltitude = 19.5f; // acima de todos os obstáculos
            gm.CalibrateAndStart();
            Assert.AreEqual(GameState.Playing, gm.State);

            yield return new WaitForSeconds(9f);

            Assert.AreEqual(GameState.Playing, gm.State, "o pombo deveria continuar voando: " + gm.LastGameOverReason);
            Assert.That(pigeon.DistanceTravelled, Is.GreaterThan(90f));
            Assert.That(gm.Spawner.SegmentsSpawned, Is.GreaterThan(gm.Spawner.InitialSegments + 1), "novos blocos devem ser gerados");
            Assert.That(gm.Spawner.ActiveSegmentCount, Is.LessThanOrEqualTo(gm.Spawner.InitialSegments + 1), "blocos antigos devem voltar ao pool");
            Assert.That(gm.Spawner.SegmentObjectsCreated, Is.LessThanOrEqualTo(gm.Spawner.InitialSegments + 2), "nenhum bloco novo instanciado: tudo vem do pool");
            Assert.That(gm.Score.Score, Is.GreaterThan(80));
        }

        [UnityTest]
        public IEnumerator WithoutFlappingThePigeonFallsAndTheRunEnds()
        {
            gm.CalibrateAndStart();
            float timeout = Time.time + 10f;
            while (gm.State == GameState.Playing && Time.time < timeout) yield return null;

            Assert.AreEqual(GameState.GameOver, gm.State);
            StringAssert.Contains("rua", gm.LastGameOverReason);
            Assert.IsTrue(pigeon.IsCrashed);
        }

        [UnityTest]
        public IEnumerator FlapGivesLiftAndCostsEnergy()
        {
            gm.CalibrateAndStart();
            yield return new WaitForSeconds(0.3f);
            float energyBefore = pigeon.Energy.Current;
            Assert.That(pigeon.Velocity.y, Is.LessThan(0f), "planando para baixo antes do tap");

            input.QueueFlap();
            yield return null;
            yield return null;

            Assert.That(pigeon.Velocity.y, Is.GreaterThan(0f), "o tap deve impulsionar para cima");
            Assert.That(pigeon.Energy.Current, Is.LessThan(energyBefore - pigeon.Energy.flapCost + 0.5f));
        }

        [UnityTest]
        public IEnumerator GlidingSinksSlowerThanNormalFlight()
        {
            gm.CalibrateAndStart();
            input.GlideHeld = true;
            yield return new WaitForSeconds(0.8f);
            float glideVy = pigeon.Velocity.y;
            input.GlideHeld = false;
            yield return new WaitForSeconds(0.8f);
            float normalVy = pigeon.Velocity.y;
            Assert.That(glideVy, Is.GreaterThan(normalVy), "planar deve cair mais devagar");
        }

        [UnityTest]
        public IEnumerator DiveSpeedsUpAndBrakeSlowsDown()
        {
            input.TargetAltitude = 12f;
            gm.CalibrateAndStart();
            yield return new WaitForSeconds(1.5f);
            float cruise = pigeon.ForwardSpeed;

            input.QueueDive();
            yield return new WaitForSeconds(0.5f);
            Assert.That(pigeon.ForwardSpeed, Is.GreaterThan(cruise + 2f), "mergulho acelera");

            yield return new WaitForSeconds(0.8f);
            input.QueueBrake();
            yield return new WaitForSeconds(0.6f);
            Assert.That(pigeon.ForwardSpeed, Is.LessThan(cruise), "freio desacelera");
        }

        [UnityTest]
        public IEnumerator FoodRestoresEnergyAndGivesPoints()
        {
            gm.CalibrateAndStart();
            yield return null;
            pigeon.Energy.Drain(50f);
            float energyBefore = pigeon.Energy.Current;

            var food = new GameObject("TestFood");
            food.AddComponent<Collectible>().Kind = CollectibleKind.Food;
            var col = food.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.5f;
            food.transform.position = pigeon.transform.position + Vector3.forward * 4f;

            float timeout = Time.time + 2f;
            while (food.activeSelf && Time.time < timeout) yield return null;

            Assert.IsFalse(food.activeSelf, "a migalha deve ser coletada");
            Assert.That(pigeon.Energy.Current, Is.GreaterThan(energyBefore + 10f));
            Assert.AreEqual(1, gm.Score.FoodCollected);
        }

        [UnityTest]
        public IEnumerator ShieldAbsorbsOneHitAndSecondHitEndsTheRun()
        {
            gm.CalibrateAndStart();
            gm.Powerups.Activate(PowerupType.Shield);
            yield return null;

            SpawnTestObstacle(6f);
            // espera passar o obstáculo e o 1 s de invulnerabilidade pós-escudo
            yield return new WaitForSeconds(1.8f);
            Assert.AreEqual(GameState.Playing, gm.State, "o escudo deve absorver o primeiro impacto");
            Assert.IsFalse(gm.Powerups.IsActive(PowerupType.Shield));

            SpawnTestObstacle(6f);
            float timeout = Time.time + 2f;
            while (gm.State == GameState.Playing && Time.time < timeout) yield return null;
            Assert.AreEqual(GameState.GameOver, gm.State);
            StringAssert.Contains("Bateu", gm.LastGameOverReason);
        }

        [UnityTest]
        public IEnumerator UpdraftLiftsThePigeonAndRechargesEnergy()
        {
            gm.CalibrateAndStart();
            yield return null;
            pigeon.Energy.Drain(40f);

            var wind = new WorldFactory(ScriptableObject.CreateInstance<GameMaterials>()).CreateWind(WindKind.Updraft);
            wind.transform.position = new Vector3(pigeon.transform.position.x, 0f, pigeon.transform.position.z + 6f);
            float yBefore = pigeon.Altitude;
            float energyBefore = pigeon.Energy.Current;

            yield return new WaitForSeconds(0.9f);
            Assert.That(pigeon.Altitude, Is.GreaterThan(yBefore), "a corrente azul deve levantar o pombo");
            Assert.That(pigeon.Energy.Current, Is.GreaterThan(energyBefore), "e recarregar energia");
        }

        [UnityTest]
        public IEnumerator PauseFreezesTheGameAndResumeContinues()
        {
            input.TargetAltitude = 10f;
            gm.CalibrateAndStart();
            yield return new WaitForSeconds(0.5f);

            gm.Pause();
            Assert.AreEqual(GameState.Paused, gm.State);
            float z = pigeon.transform.position.z;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(z, pigeon.transform.position.z, 0.01f);

            gm.Resume();
            yield return new WaitForSeconds(0.3f);
            Assert.That(pigeon.transform.position.z, Is.GreaterThan(z + 1f));
        }

        [UnityTest]
        public IEnumerator HighScoreIsSavedOnGameOver()
        {
            PlayerPrefs.DeleteKey(ScoreManager.HighScoreKey);
            gm.CalibrateAndStart();
            yield return new WaitForSeconds(1f);
            pigeon.Crash("teste");
            Assert.AreEqual(GameState.GameOver, gm.State);
            Assert.That(PlayerPrefs.GetInt(ScoreManager.HighScoreKey), Is.GreaterThan(0));
            Assert.IsTrue(gm.Score.IsNewRecord);
        }

        private void SpawnTestObstacle(float distanceAhead)
        {
            var go = new GameObject("TestObstacle");
            var o = go.AddComponent<ObstacleBehaviour>();
            o.DisplayName = "caixa de teste";
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(4f, 4f, 1f);
            go.transform.position = pigeon.transform.position + Vector3.forward * distanceAhead;
        }
    }
}
