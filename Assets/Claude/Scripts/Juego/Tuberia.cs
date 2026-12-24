using UnityEngine;

namespace Uma25
{
    /// <summary>Se calienta, arde y se enfría. Va encima de casillas sólidas: el suelo lo pone el mapa, esto solo quema.</summary>
    public sealed class Tuberia : Maquina
    {
        [Min(1)] public int ancho = 3;
        public SpriteRenderer dibujo;
        public Sprite[] cuadros;
        protected override Vector2 Medidas => new Vector2(ancho, 1.4f);
        const int Primero = 10, Ultimo = 22; // cuadros en los que está al rojo

        int Indice(float t) => Mathf.Min((int)(Ciclo(t) * cuadros.Length), cuadros.Length - 1);
        public override bool Mata(in Rect h, float t)
        {
            int i = Indice(t);
            return i >= Primero && i <= Ultimo && h.Overlaps(new Rect(origen.x - ancho * .5f + .1f, origen.y - .4f, ancho - .2f, 1.1f));
        }
        public override void Dibujar(float t) => Cuadro(dibujo, cuadros, Indice(t));
        public override void Preparar(Nivel n) { base.Preparar(n); Vestir(); }
        void Vestir() { if (dibujo) dibujo.size = new Vector2(ancho, 1f); }
#if UNITY_EDITOR
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this) Vestir(); };
#endif
    }
}
