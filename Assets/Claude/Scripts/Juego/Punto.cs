using UnityEngine;

namespace Uma25
{
    /// <summary>Checkpoint: la pila de UMAs caídas de la que sale la siguiente.</summary>
    public sealed class Punto : Maquina
    {
        public SpriteRenderer dibujo;
        public Sprite[] activar, renacer;
        public Behaviour luz;
        float tActivado = -1f, tRenacer = -1f;
        protected override Vector2 Medidas => new Vector2(3f, 3f);
        public Vector2 Salida => origen + new Vector2(.94f, Motor.MedioAlto);

        // La zona es alta: también vale pasar saltando por encima.
        public override void Tic(Nivel n, float t)
        {
            if (tActivado >= 0f || !n.Jugando || !n.heroe.s.Caja.Overlaps(new Rect(origen.x - 1f, origen.y - .5f, 2f, 9f))) return;
            tActivado = t; luz.enabled = true;
            n.Guardar(this);
        }
        public void Renacer(float t) => tRenacer = t;
        public override void Dibujar(float t)
        {
            if (tRenacer >= 0f && (t - tRenacer) * 16f < renacer.Length) Cuadro(dibujo, renacer, (int)((t - tRenacer) * 16f));
            else Cuadro(dibujo, activar, tActivado < 0f ? 0 : (int)((t - tActivado) * 16f));
        }
    }
}
