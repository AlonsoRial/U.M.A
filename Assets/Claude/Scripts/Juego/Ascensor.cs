using UnityEngine;

namespace Uma25
{
    /// <summary>Salida del nivel. La animación original ya incluye a UMA subiendo.</summary>
    public sealed class Ascensor : Maquina
    {
        public SpriteRenderer dibujo;
        public Sprite[] cuadros;
        float tInicio = -1f;
        protected override Vector2 Medidas => new Vector2(5f, 6f);
        public Rect Zona => new Rect(origen.x - 1.6f, origen.y - .2f, 3.2f, 3f);
        public Sprite vacio;

        public override void Tic(Nivel n, float t)
        {
            if (tInicio < 0f && n.Jugando && n.heroe.s.Caja.Overlaps(Zona)) { tInicio = t; n.Terminar(); }
        }
        public override void Dibujar(float t)
        {
            if (tInicio < 0f) { if (dibujo.sprite != vacio) dibujo.sprite = vacio; }
            else Cuadro(dibujo, cuadros, (int)((t - tInicio) * 16f));
        }
    }
}
