using UnityEngine;

namespace Uma25
{
    /// <summary>Cámara en perspectiva. El parallax sale gratis: cada capa está de verdad a otra distancia.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class Camara : MonoBehaviour
    {
        /// <summary>A 21 casillas y 30° de apertura se ven 11,25 casillas de alto: 3 píxeles de pantalla por píxel de sprite a 1080p.</summary>
        public const float Distancia = 21f, Alto = 11.25f;
        public float adelanto = 2.2f, suavidad = 6f;

        Camera cam;
        Rect limites;
        Vector2 centro, medio;
        float mira, golpe;
        public Rect Vista => new Rect(centro.x - medio.x - 1f, centro.y - medio.y - 1f, medio.x * 2f + 2f, medio.y * 2f + 2f);

        public void Preparar(Rect mapa, Vector2 pos)
        {
            cam = GetComponent<Camera>();
            limites = mapa;
            Medir();
            centro = Acotar(pos);
            Colocar(Vector2.zero);
        }
        void Medir() => medio = new Vector2(Alto * .5f * cam.aspect, Alto * .5f);

        Vector2 Acotar(Vector2 p)
        {
            p.x = limites.width > medio.x * 2f ? Mathf.Clamp(p.x, limites.xMin + medio.x, limites.xMax - medio.x) : limites.center.x;
            p.y = limites.height > medio.y * 2f ? Mathf.Clamp(p.y, limites.yMin + medio.y, limites.yMax - medio.y) : limites.center.y;
            return p;
        }

        public void Seguir(Heroe h, float dt)
        {
            if (dt <= 0f) return;
            Medir();
            mira = Mathf.MoveTowards(mira, Mathf.Clamp(h.s.vel.x / 9f, -1f, 1f) * adelanto, 5f * dt);
            Vector2 p = h.transform.position;
            var meta = new Vector2(p.x + mira, centro.y);
            // Zona muerta vertical: los saltos cortos no mueven la cámara.
            // Subiendo espera más que bajando, para no perder el suelo de vista.
            float dy = p.y + 1.2f - centro.y, zona = h.s.suelo || h.s.muro != 0 ? .1f : dy > 0f ? 3f : 1f;
            if (Mathf.Abs(dy) > zona) meta.y = p.y + 1.2f - Mathf.Sign(dy) * zona;
            centro = Acotar(Vector2.Lerp(centro, meta, 1f - Mathf.Exp(-suavidad * dt)));
            golpe = Mathf.MoveTowards(golpe, 0f, dt * .8f);
            Colocar(golpe > 0f ? Random.insideUnitCircle * golpe : Vector2.zero);
        }
        void Colocar(Vector2 extra) => transform.position = new Vector3(centro.x + extra.x, centro.y + extra.y, -Distancia);
        public void Sacudir(float f) => golpe = Mathf.Max(golpe, f);
    }
}
