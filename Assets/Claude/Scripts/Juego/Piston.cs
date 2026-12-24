using UnityEngine;

namespace Uma25
{
    /// <summary>Tiembla, cae de golpe, espera y sube despacio. Aplasta contra el suelo; por los lados y encima es sólido.</summary>
    public sealed class Piston : Maquina
    {
        public SpriteRenderer cabeza;
        public Sprite[] cuadros;
        public override bool EsSolida => true;
        protected override Vector2 Medidas => new Vector2(3f, 1.5f);
        const float Aviso = .45f, Golpe = .52f, Espera = .65f;

        float Bajada(float c) => c < Aviso ? 0f : c < Golpe ? Mathf.Pow((c - Aviso) / (Golpe - Aviso), 2f) : c < Espera ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (c - Espera) / (1f - Espera));
        Vector2 Lugar(float t) => origen + destino * Bajada(Ciclo(t));

        public override void Preparar(Nivel n)
        {
            base.Preparar(n);
            alcance.yMax += 10f; // la columna también es sólida
        }
        public override Rect Solido(float t) { var p = Lugar(t); return new Rect(p.x - 1.35f, p.y - .75f, 2.7f, 11f); }
        public override void Dibujar(float t)
        {
            float c = Ciclo(t);
            var p = Lugar(t);
            if (c > Aviso - .12f && c < Aviso) p.x += Mathf.Sin(t * 90f) * .05f;
            transform.position = p;
            // 0-9 prepara, 10-13 suelta vapor al golpear
            Cuadro(cabeza, cuadros, c < Aviso ? (int)(c / Aviso * 10f) : c < Golpe ? 9 : c < Espera ? 10 + (int)((c - Golpe) / (Espera - Golpe) * 4f) : 0);
        }
        public bool Golpea(float t, float dt) { float a = Ciclo(t - dt), b = Ciclo(t); return a < Golpe && b >= Golpe; }
        public override void Tic(Nivel n, float t)
        {
            if (visible && Golpea(t, n.Dt)) { n.camara.Sacudir(.12f); n.Polvo((Vector2)transform.position + Vector2.down * .7f, 10, 3f); }
        }
    }
}
