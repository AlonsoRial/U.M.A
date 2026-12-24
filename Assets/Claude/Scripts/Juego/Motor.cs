using System;
using UnityEngine;

namespace Uma25
{
    public struct Entrada
    {
        public float x;
        public bool salto, saltoMantenido, dash, cambio;
    }

    [Flags]
    public enum Suceso { Nada = 0, Salto = 1, Doble = 2, SaltoMuro = 4, Dash = 8, Aterriza = 16, Cambio = 32, CambioNegado = 64, Aplastado = 128 }

    /// <summary>Todo lo que define a UMA en un tick. Es un struct para poder copiarlo: el validador de niveles prueba miles.</summary>
    public struct Estado
    {
        public Vector2 pos, vel;
        public bool azul, suelo, derecha, subiendo, dashListo;
        /// <summary>-1 colgado a la izquierda, 1 a la derecha, 0 suelto.</summary>
        public int muro;
        public int saltosAire, dirDash, ladoMuro;
        public float agarre;
        public int tSuelo, tMuro, tSalto, tDash, finBloqueo, finPausa, finDash, proximoDash;

        public static Estado Nuevo(Vector2 pos, Ajustes a) => new Estado
        {
            pos = pos, derecha = true, dashListo = true, saltosAire = a.saltosAire, agarre = a.tiempoAgarre,
            tSuelo = Nunca, tMuro = Nunca, tSalto = Nunca, tDash = Nunca, finBloqueo = Nunca, finPausa = Nunca, finDash = Nunca, proximoDash = Nunca
        };
        public const int Nunca = -100000;

        public bool EnDash(int tick) => tick < finDash;
        public Rect Caja => Motor.CajaEn(pos);
        /// <summary>Caja que recibe daño: más pequeña que la que choca, para que los roces no maten.</summary>
        public Rect Herida => new Rect(pos.x - .24f, pos.y - .7f, .48f, 1.35f);
    }

    /// <summary>Lo que el motor necesita saber del nivel.</summary>
    public sealed class Mundo
    {
        public Mapa mapa;
        public Maquina[] maquinas = Array.Empty<Maquina>();
        public Maquina[] solidas = Array.Empty<Maquina>();
        public Ajustes a;

        public bool Mortal(in Estado s, float t)
        {
            if (s.pos.y < mapa.Suelo - 2f) return true;
            var h = s.Herida;
            if (mapa.Pincha(h)) return true;
            for (int i = 0; i < maquinas.Length; i++)
            {
                var m = maquinas[i];
                if (m.alcance.Overlaps(h) && m.Mata(h, t)) return true;
            }
            return false;
        }

        public bool Choca(in Rect r, bool azul, float t, Maquina salvo = null)
        {
            if (mapa.Choca(r, azul)) return true;
            for (int i = 0; i < solidas.Length; i++)
            {
                var m = solidas[i];
                if (m != salvo && m.alcance.Overlaps(r) && Motor.Solapa(m.Solido(t), r)) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Movimiento de UMA. Función pura de (estado, entrada, tick): sin GameObjects, sin Physics2D y sin memoria nueva.
    /// Los tiempos se cuentan en ticks enteros para que coyote y buffer duren siempre lo mismo.
    /// </summary>
    public static class Motor
    {
        public const float MedioAncho = .35f, MedioAlto = .85f;
        const float Eps = 1e-3f;

        public static Rect CajaEn(Vector2 p) => new Rect(p.x - MedioAncho, p.y - MedioAlto, MedioAncho * 2f, MedioAlto * 2f);
        public static bool Solapa(in Rect a, in Rect b) => a.xMin < b.xMax - Eps && a.xMax > b.xMin + Eps && a.yMin < b.yMax - Eps && a.yMax > b.yMin + Eps;
        static int Ticks(float seg, float dt) => Mathf.RoundToInt(seg / dt);

        public static Suceso Paso(ref Estado s, in Entrada e, int tick, float dt, Mundo m)
        {
            var a = m.a;
            var ev = Suceso.Nada;
            float t = tick * dt;
            bool sueloAntes = s.suelo;

            if (!Arrastrar(ref s, t, dt, m)) return Suceso.Aplastado;

            if (e.salto) s.tSalto = tick;
            if (e.dash) s.tDash = tick;
            if (e.cambio)
            {
                s.azul = !s.azul;
                // Si el bloque nuevo aparece encima de UMA y no hay hueco cerca, el cambio no se hace.
                if (m.Choca(s.Caja, s.azul, t) && !Desatascar(ref s, t, m)) { s.azul = !s.azul; ev |= Suceso.CambioNegado; }
                else ev |= Suceso.Cambio;
            }

            int dir = e.x > .3f ? 1 : e.x < -.3f ? -1 : 0;
            if (dir != 0 && tick >= s.finBloqueo && !s.EnDash(tick)) s.derecha = dir > 0;

            // --- Dash
            if (tick - s.tDash <= Ticks(a.buffer, dt) && s.dashListo && tick >= s.proximoDash)
            {
                s.tDash = Estado.Nunca;
                s.dashListo = false;
                s.dirDash = s.muro != 0 ? -s.muro : dir != 0 ? dir : s.derecha ? 1 : -1;
                s.derecha = s.dirDash > 0;
                s.finPausa = tick + Ticks(a.pausaDash, dt);
                s.finDash = s.finPausa + Ticks(a.tiempoDash, dt);
                s.proximoDash = s.finDash + Ticks(a.esperaDash, dt);
                s.subiendo = false; s.muro = 0;
                ev |= Suceso.Dash;
            }
            bool enDash = s.EnDash(tick);

            // --- Horizontal
            if (enDash) s.vel = tick < s.finPausa ? Vector2.zero : new Vector2(s.dirDash * a.velDash, 0f);
            else if (tick >= s.finBloqueo)
            {
                if (tick == s.finDash) s.vel.x = s.dirDash * a.velCorrer;
                float objetivo = dir * a.velCorrer;
                bool exceso = Mathf.Abs(s.vel.x) > a.velCorrer && s.vel.x * dir > 0f;
                s.vel.x = Mathf.MoveTowards(s.vel.x, objetivo, (exceso ? a.frenoExceso : s.suelo ? a.acelSuelo : a.acelAire) * dt);
            }

            // --- Salto: suelo (con coyote), muro, aire. En ese orden.
            bool saltoAhora = false;
            if (tick - s.tSalto <= Ticks(a.buffer, dt))
            {
                if (tick - s.tSuelo <= Ticks(a.coyote, dt))
                {
                    if (enDash) { s.finDash = tick; s.vel.x = s.dirDash * a.velDash * .7f; } // salto con impulso
                    s.vel.y = a.VelSalto; saltoAhora = true; ev |= Suceso.Salto;
                }
                else if (tick - s.tMuro <= Ticks(a.coyoteMuro, dt))
                {
                    if (enDash) s.finDash = tick;
                    s.vel = new Vector2(-s.ladoMuro * a.saltoMuro.x, a.saltoMuro.y);
                    s.derecha = s.ladoMuro < 0; s.finBloqueo = tick + Ticks(a.bloqueoMuro, dt);
                    saltoAhora = true; ev |= Suceso.SaltoMuro;
                }
                else if (s.saltosAire > 0)
                {
                    if (enDash) { s.finDash = tick; s.vel.x = s.dirDash * a.velCorrer; }
                    s.saltosAire--; s.vel.y = a.VelDoble; saltoAhora = true; ev |= Suceso.Doble;
                }
                if (saltoAhora) { s.tSalto = s.tSuelo = s.tMuro = Estado.Nunca; s.subiendo = true; s.muro = 0; s.suelo = false; enDash = false; }
            }
            if (!saltoAhora && s.subiendo && (!e.saltoMantenido || s.vel.y <= 0f))
            {
                if (s.vel.y > 0f) s.vel.y *= a.corteSalto;
                s.subiendo = false;
            }

            // --- Vertical
            float vy0 = s.vel.y;
            if (!enDash)
            {
                if (s.muro != 0 && s.vel.y <= 0f)
                {
                    s.agarre -= dt;
                    s.vel.y = vy0 = s.agarre > 0f ? 0f : -a.velResbalar;
                }
                else
                {
                    float g = a.Gravedad * (s.vel.y > 0f ? 1f : a.gravedadCaida);
                    if (e.saltoMantenido && Mathf.Abs(s.vel.y) < a.umbralCima) g *= .5f;
                    s.vel.y = Mathf.Max(s.vel.y - g * dt, -a.caidaMax);
                }
            }
            // Media de velocidades: la altura del salto sale exacta a cualquier fixedDeltaTime.
            MoverX(ref s, s.vel.x * dt, t, m, enDash);
            s.suelo = false;
            MoverY(ref s, (vy0 + s.vel.y) * .5f * dt, t, m);

            // Durante el dash no hay caída que choque con el suelo: se mira justo debajo.
            if (!s.suelo && s.vel.y <= 0f && m.Choca(CajaEn(new Vector2(s.pos.x, s.pos.y - .02f)), s.azul, t)) s.suelo = true;

            // --- Contactos
            if (s.suelo)
            {
                s.tSuelo = tick; s.saltosAire = a.saltosAire; s.agarre = a.tiempoAgarre; s.muro = 0;
                if (!enDash) s.dashListo = true;
                if (!sueloAntes) ev |= Suceso.Aterriza;
            }
            else
            {
                s.muro = !enDash && dir != 0 && tick >= s.finBloqueo && Agarrable(s, dir, m) ? dir : 0;
                if (s.muro != 0) { s.tMuro = tick; s.ladoMuro = s.muro; s.dashListo = true; s.saltosAire = a.saltosAire; }
            }
            return ev;
        }

        /// <summary>Solo se agarra a las paredes con franjas amarillas, y necesita pared a la altura del pecho.</summary>
        static bool Agarrable(in Estado s, int dir, Mundo m)
        {
            float borde = s.pos.x + dir * (MedioAncho + .03f);
            int x = Mathf.FloorToInt(borde);
            return m.mapa[x, Mathf.FloorToInt(s.pos.y + .2f)] == Celda.Agarre || Polar(m.mapa[x, Mathf.FloorToInt(s.pos.y + .2f)], s.azul);
        }
        static bool Polar(Celda c, bool azul) => c == (azul ? Celda.Azul : Celda.Rojo);

        static void MoverX(ref Estado s, float dx, float t, Mundo m, bool enDash)
        {
            if (dx == 0f) return;
            var p = s.pos; p.x += dx;
            if (!m.Choca(CajaEn(p), s.azul, t)) { s.pos = p; return; }
            // Un dash que roza el canto de un bloque sube el escalón en vez de pararse.
            if (enDash)
                for (float d = .1f; d <= m.a.correccionEsquina; d += .1f)
                    if (!m.Choca(CajaEn(new Vector2(p.x, p.y + d)), s.azul, t)) { s.pos = new Vector2(p.x, p.y + d); return; }
            s.pos.x = Ajustar(s, true, dx, t, m);
            s.vel.x = 0f;
        }

        static void MoverY(ref Estado s, float dy, float t, Mundo m)
        {
            if (dy == 0f) return;
            var p = s.pos; p.y += dy;
            if (!m.Choca(CajaEn(p), s.azul, t)) { s.pos = p; return; }
            // Cabezazo contra una esquina: se aparta un poco y sigue subiendo.
            if (dy > 0f)
                for (float d = .1f; d <= m.a.correccionEsquina; d += .1f)
                    for (int k = -1; k <= 1; k += 2)
                        if (!m.Choca(CajaEn(new Vector2(p.x + d * k, p.y)), s.azul, t)) { s.pos = new Vector2(p.x + d * k, p.y); return; }
            s.pos.y = Ajustar(s, false, dy, t, m);
            s.vel.y = 0f; s.subiendo = false;
            if (dy < 0f) s.suelo = true;
        }

        /// <summary>Coordenada pegada al primer obstáculo en esa dirección (el paso nunca supera media casilla).</summary>
        static float Ajustar(in Estado s, bool ejeX, float d, float t, Mundo m)
        {
            float medio = ejeX ? MedioAncho : MedioAlto, p = ejeX ? s.pos.x : s.pos.y;
            float signo = Mathf.Sign(d), fin = p + d;
            // Borde de casilla que se cruza en este paso.
            float canto = signo > 0f ? Mathf.Floor(fin + medio - Eps) : Mathf.Ceil(fin - medio + Eps);
            float mejor = p;
            bool hay = false;
            Vector2 q = s.pos; if (ejeX) q.x = fin; else q.y = fin;
            var caja = CajaEn(q);
            if (m.mapa.Choca(caja, s.azul)) { mejor = canto - signo * medio; hay = true; }
            for (int i = 0; i < m.solidas.Length; i++)
            {
                var k = m.solidas[i];
                if (!k.alcance.Overlaps(caja)) continue;
                var r = k.Solido(t);
                if (!Solapa(r, caja)) continue;
                float c = signo > 0f ? (ejeX ? r.xMin : r.yMin) - medio : (ejeX ? r.xMax : r.yMax) + medio;
                if (!hay || (signo > 0f ? c < mejor : c > mejor)) { mejor = c; hay = true; }
            }
            // Nunca retrocede más allá de donde estaba.
            return signo > 0f ? Mathf.Clamp(mejor, p, fin) : Mathf.Clamp(mejor, fin, p);
        }

        /// <summary>Plataformas y pistones: llevan a UMA encima o la empujan. Devuelve false si la aplastan.</summary>
        static bool Arrastrar(ref Estado s, float t, float dt, Mundo m)
        {
            for (int i = 0; i < m.solidas.Length; i++)
            {
                var k = m.solidas[i];
                var caja = s.Caja;
                if (!k.alcance.Overlaps(new Rect(caja.x - .2f, caja.y - .2f, caja.width + .4f, caja.height + .4f))) continue;
                Rect antes = k.Solido(t - dt), ahora = k.Solido(t);
                Vector2 d = ahora.position - antes.position;
                bool encima = Mathf.Abs(caja.yMin - antes.yMax) < .05f && caja.xMin < antes.xMax && caja.xMax > antes.xMin && s.vel.y <= 0f;
                if (encima)
                {
                    var q = new Vector2(s.pos.x, ahora.yMax + MedioAlto);
                    if (m.Choca(CajaEn(q), s.azul, t, k)) return false;
                    s.pos = q;
                    q.x += d.x;
                    if (!m.Choca(CajaEn(q), s.azul, t, k)) s.pos = q;
                    continue;
                }
                if (!Solapa(ahora, caja)) continue;
                if (Mathf.Abs(d.y) >= Mathf.Abs(d.x)) s.pos.y = d.y > 0f ? ahora.yMax + MedioAlto : ahora.yMin - MedioAlto;
                else s.pos.x = d.x > 0f ? ahora.xMax + MedioAncho : ahora.xMin - MedioAncho;
                if (d.y < 0f && s.vel.y > 0f) s.vel.y = 0f;
                if (m.Choca(s.Caja, s.azul, t) && !Desatascar(ref s, t, m)) return false;
            }
            return true;
        }

        static bool Desatascar(ref Estado s, float t, Mundo m)
        {
            for (float d = .1f; d <= .8f; d += .1f)
                for (int k = 0; k < 4; k++)
                {
                    var q = s.pos + new Vector2(k == 1 ? -d : k == 2 ? d : 0f, k == 0 ? d : k == 3 ? -d : 0f);
                    if (m.Choca(CajaEn(q), s.azul, t)) continue;
                    s.pos = q; return true;
                }
            return false;
        }
    }
}
