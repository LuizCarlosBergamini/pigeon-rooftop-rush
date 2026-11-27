using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Biblioteca de materiais usada pela fábrica procedural do mundo.
    /// Criada pelo menu "Pigeon Rush > Montar projeto" e referenciada na cena,
    /// o que garante que os shaders entrem no build Android.
    /// </summary>
    [CreateAssetMenu(menuName = "Pigeon Rush/Game Materials", fileName = "GameMaterials")]
    public class GameMaterials : ScriptableObject
    {
        [Header("Cidade")]
        public Material street;
        public Material laneMark;
        public Material sidewalk;
        public Material building;
        public Material windows;
        public Material roof;

        [Header("Obstáculos")]
        public Material pole;
        public Material wire;
        public Material billboardFrame;
        public Material billboardFace;
        public Material antenna;
        public Material redLight;
        public Material treeTrunk;
        public Material treeLeaves;
        public Material droneBody;
        public Material droneRotor;
        public Material birdBody;
        public Material birdBeak;

        [Header("Pombo")]
        public Material pigeonBody;
        public Material pigeonHead;
        public Material pigeonNeck;
        public Material pigeonWing;
        public Material beak;
        public Material eye;

        [Header("Coletáveis e efeitos")]
        public Material food;
        public Material shieldBubble;
        public Material powerShield;
        public Material powerGlider;
        public Material powerGolden;
        public Material powerMagnet;
        public Material windUpdraft;
        public Material windTailwind;
        public Material windTurbulence;
        public Material streak;
    }
}
