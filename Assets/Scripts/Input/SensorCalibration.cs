using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Calibragem do sensor de inclinação. Guarda os ângulos da posição "neutra"
    /// escolhida pelo jogador e converte a leitura do acelerômetro em comando de voo.
    /// Os valores são salvos em PlayerPrefs para sobreviver entre sessões.
    /// </summary>
    public static class SensorCalibration
    {
        private const string KeyRoll = "PRR_CalRoll";
        private const string KeyPitch = "PRR_CalPitch";
        private const string KeyHas = "PRR_CalHas";
        private const string KeyInvert = "PRR_InvertY";
        private const string KeySensitivity = "PRR_Sensitivity";

        /// <summary>Inclinação (graus) necessária para comando máximo.</summary>
        public const float MaxRollDegrees = 25f;
        public const float MaxPitchDegrees = 22f;
        public const float DeadZone = 0.08f;

        private static bool loaded;
        private static float baseRoll;
        private static float basePitch = 45f;
        private static bool hasCalibration;
        private static bool invertY;
        private static float sensitivity = 1f;

        public static float BaseRoll { get { Load(); return baseRoll; } }
        public static float BasePitch { get { Load(); return basePitch; } }
        public static bool HasCalibration { get { Load(); return hasCalibration; } }

        public static bool InvertY
        {
            get { Load(); return invertY; }
            set { Load(); invertY = value; PlayerPrefs.SetInt(KeyInvert, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static float Sensitivity
        {
            get { Load(); return sensitivity; }
            set { Load(); sensitivity = Mathf.Clamp(value, 0.5f, 2f); PlayerPrefs.SetFloat(KeySensitivity, sensitivity); PlayerPrefs.Save(); }
        }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            hasCalibration = PlayerPrefs.GetInt(KeyHas, 0) == 1;
            baseRoll = PlayerPrefs.GetFloat(KeyRoll, 0f);
            basePitch = PlayerPrefs.GetFloat(KeyPitch, 45f);
            invertY = PlayerPrefs.GetInt(KeyInvert, 0) == 1;
            sensitivity = PlayerPrefs.GetFloat(KeySensitivity, 1f);
        }

        /// <summary>
        /// Converte o vetor de gravidade (acelerômetro, em g, já compensado para a
        /// orientação da tela) em ângulos.
        /// roll: positivo quando o lado direito da tela desce.
        /// pitch: 0 com o aparelho deitado de face para cima, 90 em pé de frente para o jogador.
        /// </summary>
        public static void ComputeAngles(Vector3 gravity, out float roll, out float pitch)
        {
            if (gravity.sqrMagnitude < 1e-6f)
            {
                roll = 0f;
                pitch = 45f;
                return;
            }

            Vector3 g = gravity.normalized;
            roll = Mathf.Asin(Mathf.Clamp(g.x, -1f, 1f)) * Mathf.Rad2Deg;
            pitch = Mathf.Atan2(-g.y, -g.z) * Mathf.Rad2Deg;
        }

        /// <summary>Grava a leitura atual como posição neutra.</summary>
        public static void Calibrate(Vector3 gravity)
        {
            Load();
            ComputeAngles(gravity, out baseRoll, out basePitch);
            hasCalibration = true;
            PlayerPrefs.SetFloat(KeyRoll, baseRoll);
            PlayerPrefs.SetFloat(KeyPitch, basePitch);
            PlayerPrefs.SetInt(KeyHas, 1);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Converte a gravidade em comando de voo (-1..1).
        /// Inclinar para a direita/esquerda vira; puxar o topo do aparelho para si sobe;
        /// empurrar o topo para longe mergulha (como o manche de um avião).
        /// </summary>
        public static Vector2 ToSteer(Vector3 gravity)
        {
            Load();
            ComputeAngles(gravity, out float roll, out float pitch);

            float dRoll = Mathf.DeltaAngle(baseRoll, roll);
            float dPitch = Mathf.DeltaAngle(basePitch, pitch);

            float x = ApplyDeadZone(Mathf.Clamp(dRoll / MaxRollDegrees * sensitivity, -1f, 1f));
            float y = ApplyDeadZone(Mathf.Clamp(dPitch / MaxPitchDegrees * sensitivity, -1f, 1f));
            if (invertY) y = -y;
            return new Vector2(x, y);
        }

        public static float ApplyDeadZone(float value)
        {
            float abs = Mathf.Abs(value);
            if (abs < DeadZone) return 0f;
            return Mathf.Sign(value) * (abs - DeadZone) / (1f - DeadZone);
        }

        /// <summary>Apaga a calibragem salva (usado em testes).</summary>
        public static void ResetForTests()
        {
            PlayerPrefs.DeleteKey(KeyRoll);
            PlayerPrefs.DeleteKey(KeyPitch);
            PlayerPrefs.DeleteKey(KeyHas);
            PlayerPrefs.DeleteKey(KeyInvert);
            PlayerPrefs.DeleteKey(KeySensitivity);
            loaded = false;
            Load();
        }
    }
}
