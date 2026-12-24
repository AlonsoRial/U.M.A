using UnityEngine;

namespace Uma25
{
    /// <summary>Robot gris que huye cuando UMA se acerca. Solo ambienta.</summary>
    public sealed class Bichejo : Maquina
    {
        public float velocidad = 7f, tiempoVivo = 1.4f;
        public SpriteRenderer dibujo;
        public Sprite[] quieto, correr;
        float tSusto = -1f;
        protected override Vector2 Medidas => new Vector2(2f, 2f);
        float Lado => dibujo.flipX ? -1f : 1f;
        public override void Tic(Nivel n, float t)
        {
            if (tSusto < 0f && Vector2.SqrMagnitude(n.heroe.s.pos - origen) < 25f) tSusto = t;
        }
        public override void Dibujar(float t)
        {
            if (tSusto < 0f) { Cuadro(dibujo, quieto, (int)(t * 10f) % quieto.Length); return; }
            float d = t - tSusto;
            if (d > tiempoVivo) { dibujo.enabled = false; return; }
            transform.position = origen + Vector2.right * (Lado * velocidad * d);
            dibujo.color = new Color(1f, 1f, 1f, Mathf.Clamp01((tiempoVivo - d) * 2f));
            Cuadro(dibujo, correr, (int)(t * 14f) % correr.Length);
        }
    }
}
