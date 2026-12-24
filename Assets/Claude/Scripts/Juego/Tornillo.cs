using UnityEngine;

namespace Uma25
{
    /// <summary>Recogible: da segundos de batería.</summary>
    public sealed class Tornillo : Maquina
    {
        public SpriteRenderer dibujo;
        public Sprite[] cuadros;
        bool cogido;
        protected override Vector2 Medidas => Vector2.one;
        public override void Tic(Nivel n, float t)
        {
            if (cogido || !n.Jugando || !n.heroe.s.Caja.Overlaps(new Rect(origen.x - .45f, origen.y - .45f, .9f, .9f))) return;
            cogido = true; dibujo.enabled = false;
            n.Coger(origen);
        }
        public override void Dibujar(float t)
        {
            if (cogido) return;
            Cuadro(dibujo, cuadros, (int)(t * 12f + origen.x) % cuadros.Length);
            dibujo.transform.localPosition = new Vector3(0f, Mathf.Sin(t * 3f + origen.x) * .1f, 0f);
        }
    }
}
