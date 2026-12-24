using UnityEngine;

namespace Uma25
{
    /// <summary>Apunta a UMA si la ve, avisa y dispara tornillos al rojo. Las balas son una reserva fija: nunca crea ni destruye objetos.</summary>
    public sealed class Torreta : Maquina
    {
        public float rango = 11f, cadencia = 1.7f, velBala = 9f, giro = 240f;
        public SpriteRenderer canon;
        public Sprite[] cuadros, cuadrosBala;
        public SpriteRenderer[] balas;
        protected override Vector2 Medidas => Vector2.one * 2f;

        struct Bala { public Vector2 pos, vel; public float vida; }
        Bala[] vivas;
        float angulo, espera;
        const float Aviso = .4f;

        public override void Preparar(Nivel n)
        {
            base.Preparar(n);
            vivas = new Bala[balas.Length];
            alcance = new Rect(origen.x - 30f, origen.y - 30f, 60f, 60f); // sus balas viajan
            Reiniciar();
        }
        public override void Reiniciar()
        {
            espera = cadencia * (.5f + fase);
            for (int i = 0; i < balas.Length; i++) { vivas[i].vida = 0f; balas[i].enabled = false; }
        }

        public override void Tic(Nivel n, float t)
        {
            float dt = n.Dt;
            var uma = n.heroe.s.pos;
            var d = uma - origen;
            bool ve = n.Jugando && d.sqrMagnitude < rango * rango && n.mundo.mapa.Visible(origen, uma, n.heroe.s.azul);
            // Durante el aviso ya no corrige: se puede esquivar.
            if (ve && espera > Aviso) angulo = Mathf.MoveTowardsAngle(angulo, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, giro * dt);
            if (ve || espera <= Aviso) espera -= dt;
            if (espera <= 0f) { espera = cadencia; Disparar(n); }

            for (int i = 0; i < vivas.Length; i++)
            {
                if (vivas[i].vida <= 0f) continue;
                vivas[i].vida -= dt;
                vivas[i].pos += vivas[i].vel * dt;
                var p = vivas[i].pos;
                if (n.mundo.mapa.Solida(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), n.heroe.s.azul)) { vivas[i].vida = 0f; n.Polvo(p, 3, 2f); }
                if (vivas[i].vida <= 0f) balas[i].enabled = false;
            }
        }
        void Disparar(Nivel n)
        {
            for (int i = 0; i < vivas.Length; i++)
            {
                if (vivas[i].vida > 0f) continue;
                var dir = new Vector2(Mathf.Cos(angulo * Mathf.Deg2Rad), Mathf.Sin(angulo * Mathf.Deg2Rad));
                vivas[i] = new Bala { pos = origen + dir * .9f, vel = dir * velBala, vida = 4f };
                balas[i].enabled = true;
                n.sonido.Tocar(Son.Disparo, .5f);
                return;
            }
        }
        public override bool Mata(in Rect h, float t)
        {
            if (vivas == null) return false;
            for (int i = 0; i < vivas.Length; i++) if (vivas[i].vida > 0f && TocaCirculo(h, vivas[i].pos, .2f)) return true;
            return false;
        }
        public override void Dibujar(float t)
        {
            canon.transform.rotation = Quaternion.Euler(0f, 0f, angulo + 90f); // el cañón del sprite mira hacia abajo
            float pasado = cadencia - espera;
            Cuadro(canon, cuadros, espera < Aviso ? 1 + (int)((1f - espera / Aviso) * 2.9f) : pasado < .3f ? 4 + (int)(pasado / .3f * 4f) : 0);
            for (int i = 0; i < vivas.Length; i++)
                if (vivas[i].vida > 0f) { balas[i].transform.position = vivas[i].pos; Cuadro(balas[i], cuadrosBala, (int)(t * 16f + i) % cuadrosBala.Length); }
        }
    }
}
