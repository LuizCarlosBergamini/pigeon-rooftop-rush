using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Voo 3D do pombo. O comando vem de um IFlightInput (inclinação, teclado ou teste),
    /// é lido em Update e aplicado ao Rigidbody cinemático em FixedUpdate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PigeonFlightController : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private SensorInput sensorInput;
        [SerializeField] private EnergySystem energy;
        [SerializeField] private DifficultyManager difficulty;
        [SerializeField] private PowerupManager powerups;
        [SerializeField] private Transform model;
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;

        [Header("Voo lateral")]
        [Tooltip("Velocidade lateral máxima (m/s).")]
        public float lateralSpeed = 9f;
        public float lateralAcceleration = 30f;
        [Tooltip("Metade da largura do corredor de voo entre os prédios.")]
        public float corridorHalfWidth = 7.5f;

        [Header("Voo vertical")]
        public float climbSpeed = 6f;
        public float diveControlSpeed = 5f;
        [Tooltip("Queda natural voando normalmente (m/s).")]
        public float sinkRate = 1.6f;
        [Tooltip("Queda enquanto plana (m/s).")]
        public float glideSinkRate = 0.4f;
        [Tooltip("Queda sem energia (m/s).")]
        public float emptySinkRate = 4.5f;
        public float verticalAcceleration = 14f;
        public float gravityAcceleration = 9f;
        [Tooltip("Impulso para cima de cada batida de asas.")]
        public float flapImpulse = 4.5f;
        public float maxUpSpeed = 8f;
        public float minAltitude = 0.5f;
        public float maxAltitude = 20f;

        [Header("Manobras")]
        public float diveDuration = 0.9f;
        public float diveDownSpeed = 10f;
        public float diveSpeedMultiplier = 1.6f;
        public float brakeDuration = 1.2f;
        public float brakeSpeedMultiplier = 0.45f;

        private Rigidbody rb;
        private Vector3 velocity;
        private float startZ;
        private float diveTimer;
        private float brakeTimer;
        private float flapBoostTimer;
        private float flapAnim;

        // Correntes de ar (renovadas a cada passo de física enquanto o pombo está dentro).
        private float lastWindTime = -10f;
        private float windLift;
        private float windRegen;
        private float windSpeedMultiplier = 1f;
        private float windDrainMultiplier = 1f;
        private float turbulence;

        public float ForwardSpeed { get; private set; }
        public Vector3 Velocity => velocity;
        public float Altitude => transform.position.y;
        public float DistanceTravelled => Mathf.Max(0f, transform.position.z - startZ);
        public bool IsGliding { get; private set; }
        public bool IsDiving => diveTimer > 0f;
        public bool IsBraking => brakeTimer > 0f;
        public bool IsCrashed { get; private set; }
        public bool InWind => Time.time - lastWindTime < 0.15f;
        public bool InTurbulence => InWind && turbulence > 0f;
        public EnergySystem Energy => energy;

        private static bool Playing => GameManager.Instance == null || GameManager.Instance.IsPlaying;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            if (energy == null) energy = GetComponent<EnergySystem>();
            if (sensorInput == null) sensorInput = FindAnyObjectByType<SensorInput>();
            if (difficulty == null) difficulty = FindAnyObjectByType<DifficultyManager>();
            if (powerups == null) powerups = FindAnyObjectByType<PowerupManager>();
            startZ = transform.position.z;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (IsCrashed)
            {
                AnimateCrash(dt);
                return;
            }

            if (!Playing)
            {
                AnimateWings(dt, false);
                return;
            }

            IFlightInput input = sensorInput != null ? sensorInput.Current : null;
            Vector2 steer = input != null ? input.Steer : Vector2.zero;
            bool superGlider = powerups != null && powerups.IsActive(PowerupType.SuperGlider);

            IsGliding = (input != null && input.GlideHeld) || superGlider;

            if (input != null)
            {
                if (input.DiveThisFrame) StartDive();
                if (input.BrakeThisFrame) StartBrake();
                if (input.FlapThisFrame) Flap();
            }

            diveTimer = Mathf.Max(0f, diveTimer - dt);
            brakeTimer = Mathf.Max(0f, brakeTimer - dt);
            flapBoostTimer = Mathf.Max(0f, flapBoostTimer - dt);

            if (!InWind) ClearWind();

            UpdateEnergy(steer, superGlider, dt);
            UpdateVelocity(steer, superGlider, dt);
            AnimateWings(dt, true);
            AnimateBody(dt);
        }

        private void FixedUpdate()
        {
            if (IsCrashed || !Playing) return;

            Vector3 next = rb.position + velocity * Time.fixedDeltaTime;

            if (Mathf.Abs(next.x) > corridorHalfWidth)
            {
                next.x = Mathf.Clamp(next.x, -corridorHalfWidth, corridorHalfWidth);
                velocity.x = 0f;
            }

            if (next.y > maxAltitude)
            {
                next.y = maxAltitude;
                velocity.y = Mathf.Min(0f, velocity.y);
            }

            rb.MovePosition(next);

            if (next.y < minAltitude)
                Crash("Você caiu na rua!");
        }

        public void Flap()
        {
            bool free = powerups != null && powerups.IsActive(PowerupType.SuperGlider);
            if (!free && (energy == null || !energy.TrySpend(energy.flapCost))) return;

            velocity.y = Mathf.Min(Mathf.Max(velocity.y, 0f) + flapImpulse, maxUpSpeed);
            flapBoostTimer = 0.35f;
            diveTimer = 0f;
        }

        public void StartDive()
        {
            diveTimer = diveDuration;
            brakeTimer = 0f;
            Haptics.Light();
        }

        public void StartBrake()
        {
            brakeTimer = brakeDuration;
            diveTimer = 0f;
            Haptics.Light();
        }

        /// <summary>Chamado pelas correntes de ar em OnTriggerStay.</summary>
        public void ApplyWind(WindKind kind, float strength)
        {
            lastWindTime = Time.time;
            switch (kind)
            {
                case WindKind.Updraft:
                    windLift = strength;
                    windRegen = 10f;
                    break;
                case WindKind.Tailwind:
                    windSpeedMultiplier = 1f + strength * 0.08f;
                    windDrainMultiplier = 0.2f;
                    windRegen = 3f;
                    break;
                case WindKind.Turbulence:
                    turbulence = strength;
                    break;
            }
        }

        /// <summary>Termina a corrida com uma colisão fatal.</summary>
        public void Crash(string reason)
        {
            if (IsCrashed) return;
            IsCrashed = true;
            velocity = new Vector3(velocity.x * 0.3f, -2f, ForwardSpeed * 0.2f);
            if (GameManager.Instance != null) GameManager.Instance.GameOver(reason);
        }

        private void ClearWind()
        {
            windLift = 0f;
            windRegen = 0f;
            windSpeedMultiplier = 1f;
            windDrainMultiplier = 1f;
            turbulence = 0f;
        }

        private void UpdateEnergy(Vector2 steer, bool superGlider, float dt)
        {
            if (energy == null) return;

            if (IsBraking)
            {
                energy.Restore(energy.brakeRegen * dt);
            }
            else if (!superGlider)
            {
                float drain = IsGliding
                    ? energy.glideDrain
                    : energy.passiveDrain + Mathf.Max(0f, steer.y) * energy.climbDrain;
                drain *= windDrainMultiplier;
                drain += turbulence * 0.8f;
                energy.Drain(drain * dt);
            }

            if (windRegen > 0f) energy.Restore(windRegen * dt);
        }

        private void UpdateVelocity(Vector2 steer, bool superGlider, float dt)
        {
            bool empty = energy != null && energy.IsEmpty && !superGlider;

            // Vertical
            float target;
            if (IsDiving)
            {
                target = -diveDownSpeed;
            }
            else
            {
                float baseSink = IsGliding ? glideSinkRate : sinkRate;
                if (empty)
                    target = -emptySinkRate + Mathf.Min(0f, steer.y) * diveControlSpeed;
                else if (steer.y > 0f)
                    target = steer.y * climbSpeed;
                else
                    target = steer.y * diveControlSpeed - baseSink;

                if (IsBraking) target = Mathf.Max(target, -0.3f);
            }
            target += windLift;

            float accel = velocity.y > target ? gravityAcceleration : verticalAcceleration;
            velocity.y = Mathf.MoveTowards(velocity.y, target, accel * dt);

            // Lateral
            velocity.x = Mathf.MoveTowards(velocity.x, steer.x * lateralSpeed, lateralAcceleration * dt);

            // Turbulência: empurrões aleatórios suaves.
            if (turbulence > 0f)
            {
                float t = Time.time * 3f;
                velocity.y += (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * turbulence * 6f * dt;
                velocity.x += (Mathf.PerlinNoise(0.7f, t) - 0.5f) * turbulence * 6f * dt;
            }

            // Frente
            float baseSpeed = difficulty != null ? difficulty.CurrentSpeed : 12f;
            float targetSpeed = baseSpeed * windSpeedMultiplier;
            if (IsDiving) targetSpeed *= diveSpeedMultiplier;
            if (IsBraking) targetSpeed *= brakeSpeedMultiplier;
            ForwardSpeed = Mathf.MoveTowards(ForwardSpeed, targetSpeed, 25f * dt);
            velocity.z = ForwardSpeed;
        }

        private void AnimateBody(float dt)
        {
            if (model == null) return;
            float roll = -velocity.x / Mathf.Max(0.01f, lateralSpeed) * 35f;
            float pitch = Mathf.Clamp(-velocity.y * 4f, -40f, 35f);
            Quaternion targetRot = Quaternion.Euler(pitch, velocity.x * 1.5f, roll);
            model.localRotation = Quaternion.Slerp(model.localRotation, targetRot, 1f - Mathf.Exp(-10f * dt));
        }

        private void AnimateWings(float dt, bool flying)
        {
            if (leftWing == null || rightWing == null) return;

            float angle;
            if (flying && IsDiving)
            {
                angle = 65f; // asas recolhidas
            }
            else if (flying && IsGliding && flapBoostTimer <= 0f)
            {
                angle = 4f; // asas abertas e paradas
            }
            else
            {
                bool boost = flapBoostTimer > 0f;
                flapAnim += dt * (boost ? 26f : 10f);
                angle = Mathf.Sin(flapAnim) * (boost ? 55f : 28f);
            }

            leftWing.localRotation = Quaternion.Euler(0f, 0f, angle);
            rightWing.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }

        private void AnimateCrash(float dt)
        {
            velocity.y -= 12f * dt;
            velocity.z = Mathf.MoveTowards(velocity.z, 0f, 10f * dt);
            Vector3 p = transform.position + velocity * dt;
            if (p.y < 0.25f)
            {
                p.y = 0.25f;
                velocity = Vector3.zero;
            }
            transform.position = p;
            if (model != null && velocity.sqrMagnitude > 0.01f)
                model.Rotate(new Vector3(360f, 90f, 200f) * dt, Space.Self);
        }
    }
}
