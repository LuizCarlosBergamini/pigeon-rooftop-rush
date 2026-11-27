using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Vibração do aparelho (haptics). No Android usa o Vibrator nativo com duração
    /// controlada; nas demais plataformas não faz nada.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject vibrator;
        private static int sdkInt = -1;
#endif

        public static void Light() => Vibrate(25);
        public static void Medium() => Vibrate(60);
        public static void Heavy() => Vibrate(250);

        public static void Vibrate(long milliseconds)
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (vibrator == null)
                {
                    using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    }
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        sdkInt = version.GetStatic<int>("SDK_INT");
                    }
                }

                if (sdkInt >= 26)
                {
                    using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1))
                    {
                        vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    vibrator.Call("vibrate", milliseconds);
                }
            }
            catch (System.Exception)
            {
                // Garante a permissão VIBRATE no manifest e serve de fallback.
                Handheld.Vibrate();
            }
#endif
        }
    }
}
