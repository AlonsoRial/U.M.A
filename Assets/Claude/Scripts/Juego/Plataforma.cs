using UnityEngine;

namespace Uma25
{
    public sealed class Plataforma : Maquina
    {
        [Min(1)] public int ancho = 3;
        public SpriteRenderer dibujo;
        public Relieve relieve;
        public override bool EsSolida => true;
        protected override Vector2 Medidas => new Vector2(ancho, 1f);
        public override Rect Solido(float t) { var p = Pos(t); return new Rect(p.x - ancho * .5f, p.y - .5f, ancho, 1f); }
        public override void Dibujar(float t) => transform.position = Pos(t);

        public override void Preparar(Nivel n) { base.Preparar(n); Vestir(); }
        /// <summary>El dibujo y el relieve siguen al ancho.</summary>
        void Vestir()
        {
            if (!dibujo) return;
            dibujo.size = new Vector2(ancho, 1f);
            if (relieve.caja.x != ancho) { relieve.caja = dibujo.size; relieve.Generar(); }
        }
#if UNITY_EDITOR
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this) Vestir(); };
#endif
    }
}
