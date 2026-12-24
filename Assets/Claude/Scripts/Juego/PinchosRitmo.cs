using UnityEngine;

namespace Uma25
{
    /// <summary>Pinchos que salen y se esconden. Los fijos no son objetos: se pintan en el mapa.</summary>
    public sealed class PinchosRitmo : Maquina
    {
        [Min(1)] public int ancho = 2;
        [Range(.1f, .9f)] public float fuera = .5f;
        public SpriteRenderer dibujo;
        public Sprite[] cuadros;
        protected override Vector2 Medidas => new Vector2(ancho, 1f);

        // 0 escondido, 1 fuera; asoma un poco antes de salir para avisar
        float Altura(float t)
        {
            float c = Ciclo(t), ini = 1f - fuera;
            if (c < ini - .15f) return 0f;
            if (c < ini) return .25f;
            return c > .96f ? (1f - c) / .04f : Mathf.Clamp01((c - ini) / .04f);
        }
        public override bool Mata(in Rect h, float t) => Altura(t) > .6f && h.Overlaps(new Rect(origen.x - ancho * .5f + .12f, origen.y - .5f, ancho - .24f, .6f));
        public override void Dibujar(float t)
        {
            dibujo.transform.localPosition = new Vector3(0f, Altura(t) - 1f, 0f);
            Cuadro(dibujo, cuadros, (int)(t * 16f) % cuadros.Length);
        }
        public override void Preparar(Nivel n) { base.Preparar(n); Vestir(); }
        void Vestir() { if (dibujo) dibujo.size = new Vector2(ancho, 1f); }
#if UNITY_EDITOR
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this) Vestir(); };
#endif
    }
}
