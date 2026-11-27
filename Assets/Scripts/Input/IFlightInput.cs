using UnityEngine;

namespace PigeonRush
{
    /// <summary>
    /// Abstração da entrada de voo (padrão Strategy). O controlador do pombo não sabe
    /// se o comando vem do acelerômetro, do teclado ou de um teste automatizado.
    /// </summary>
    public interface IFlightInput
    {
        /// <summary>x: -1 (esquerda) a 1 (direita). y: -1 (mergulhar) a 1 (subir).</summary>
        Vector2 Steer { get; }

        /// <summary>Tap: bater asas (verdadeiro só no frame do gesto).</summary>
        bool FlapThisFrame { get; }

        /// <summary>Pressionar e segurar: planar.</summary>
        bool GlideHeld { get; }

        /// <summary>Swipe para baixo: mergulho.</summary>
        bool DiveThisFrame { get; }

        /// <summary>Swipe para cima: frear/pousar no ar (recupera energia).</summary>
        bool BrakeThisFrame { get; }

        /// <summary>Nome amigável mostrado na tela de calibração.</summary>
        string Description { get; }

        void Enable();
        void Disable();

        /// <summary>Lido em Update: atualiza o estado da entrada neste frame.</summary>
        void Tick();

        /// <summary>Define a posição atual como neutra.</summary>
        void Calibrate();
    }
}
