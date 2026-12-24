using UnityEngine;

namespace Uma25
{
    /// <summary>
    /// Base de todo lo que se mueve o mata. No tiene Update: el Nivel recorre las que están cerca.
    /// La posición y el peligro son función del tiempo, así que todas van sincronizadas y se pueden simular por adelantado.
    /// </summary>
    public abstract class Maquina : MonoBehaviour
    {
        [Tooltip("Segundos de un ciclo completo")] public float periodo = 3f;
        [Range(0f, 1f), Tooltip("Desfase dentro del ciclo, para alternar varias")] public float fase;
        [Tooltip("Hasta dónde llega, relativo a su posición. (0,0) = quieta")] public Vector2 destino;

        /// <summary>Zona máxima que puede ocupar; fuera de ella no se comprueba nada.</summary>
        [System.NonSerialized] public Rect alcance;
        [System.NonSerialized] public Vector2 origen;
        [System.NonSerialized] public bool visible;

        public virtual bool EsSolida => false;
        /// <summary>Tamaño en casillas, centrado en su posición.</summary>
        protected abstract Vector2 Medidas { get; }

        public virtual void Preparar(Nivel n)
        {
            origen = transform.position;
            var a = Vector2.Min(origen, origen + destino) - Medidas * .5f;
            var b = Vector2.Max(origen, origen + destino) + Medidas * .5f;
            alcance = Rect.MinMaxRect(a.x - .1f, a.y - .1f, b.x + .1f, b.y + .1f);
        }

        protected float Ciclo(float t) => Mathf.Repeat(t / Mathf.Max(.1f, periodo) + fase, 1f);

        /// <summary>Ida y vuelta suave, con una parada corta en cada extremo.</summary>
        public Vector2 Pos(float t)
        {
            if (destino == Vector2.zero) return origen;
            float v = 1f - Mathf.Abs(2f * Ciclo(t) - 1f);
            v = Mathf.Clamp01((v - .08f) / .84f);
            return origen + destino * (v * v * (3f - 2f * v));
        }

        public virtual Rect Solido(float t) => default;
        public virtual bool Mata(in Rect h, float t) => false;
        /// <summary>Lógica por tick (la que no es función del tiempo: torretas, checkpoints).</summary>
        public virtual void Tic(Nivel n, float t) { }
        public virtual void Dibujar(float t) { }
        public virtual void Reiniciar() { }

        protected static bool TocaCirculo(in Rect r, Vector2 c, float radio)
        {
            float dx = c.x - Mathf.Clamp(c.x, r.xMin, r.xMax), dy = c.y - Mathf.Clamp(c.y, r.yMin, r.yMax);
            return dx * dx + dy * dy < radio * radio;
        }

        protected static void Cuadro(SpriteRenderer sr, Sprite[] c, int i)
        {
            var s = c[Mathf.Clamp(i, 0, c.Length - 1)];
            if (sr.sprite != s) sr.sprite = s; // tocar el renderer solo cuando cambia
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (destino == Vector2.zero) return;
            Gizmos.color = Color.yellow;
            var a = Application.isPlaying ? (Vector3)origen : transform.position;
            Gizmos.DrawLine(a, a + (Vector3)destino);
            Gizmos.DrawWireCube(a + (Vector3)destino, Medidas);
        }
#endif
    }
}
