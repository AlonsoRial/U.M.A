using System.Collections.Generic;
using UnityEngine;

namespace Uma25
{
    /// <summary>Animación de decorado por cuadros. Sin Animator ni Update propio: uno solo recorre los que se ven.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Animado : MonoBehaviour
    {
        public Sprite[] cuadros;
        public float fps = 10f;
        public float fase;

        SpriteRenderer sr;
        int actual = -1;
        static readonly List<Animado> todos = new List<Animado>(64);

        void OnEnable() { sr = GetComponent<SpriteRenderer>(); todos.Add(this); }
        void OnDisable() => todos.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Limpiar() => todos.Clear(); // por si se entra en Play sin recargar el dominio

        public static void Avanzar(float t)
        {
            for (int i = 0; i < todos.Count; i++)
            {
                var a = todos[i];
                if (!a.sr.isVisible || a.cuadros.Length == 0) continue;
                int k = (int)((t + a.fase) * a.fps) % a.cuadros.Length;
                if (k == a.actual) continue;
                a.actual = k; a.sr.sprite = a.cuadros[k];
            }
        }
    }
}
