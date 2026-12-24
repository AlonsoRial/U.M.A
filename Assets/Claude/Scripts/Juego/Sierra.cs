using UnityEngine;

namespace Uma25
{
    public sealed class Sierra : Maquina
    {
        public SpriteRenderer dibujo;
        public Sprite[] cuadros;
        protected override Vector2 Medidas => Vector2.one * 2f;
        public override bool Mata(in Rect h, float t) => TocaCirculo(h, Pos(t), .85f);
        public override void Dibujar(float t)
        {
            if (destino != Vector2.zero) transform.position = Pos(t);
            Cuadro(dibujo, cuadros, (int)(t * 24f) % cuadros.Length);
        }
    }
}
