using System;
using NUnit.Framework;
using UnityEngine;

namespace Uma25.Tests
{
    /// <summary>El movimiento sin escena: mapa a mano, entradas tick a tick.</summary>
    public class PruebasMotor
    {
        const float Dt = .02f;
        Mundo m; Estado s; int tick;

        /// <summary>Texto con la fila de arriba primero; la de abajo es y = 0.</summary>
        void Mapa(params string[] f)
        {
            var mapa = new Mapa(0, 0, f[0].Length, f.Length);
            for (int y = 0; y < f.Length; y++)
                for (int x = 0; x < f[0].Length; x++)
                    mapa[x, f.Length - 1 - y] = f[y][x] switch { '#' => Celda.Muro, 'H' => Celda.Agarre, 'R' => Celda.Rojo, 'B' => Celda.Azul, '^' => Celda.PinchoArriba, _ => Celda.Vacio };
            m = new Mundo { mapa = mapa, a = ScriptableObject.CreateInstance<Ajustes>() }; tick = 0;
        }
        void Poner(float x, float suelo) => s = Estado.Nuevo(new Vector2(x, suelo + Motor.MedioAlto), m.a);
        Suceso Paso(float x = 0, bool salto = false, bool mantiene = false, bool dash = false, bool cambio = false) =>
            Motor.Paso(ref s, new Entrada { x = x, salto = salto, saltoMantenido = mantiene || salto, dash = dash, cambio = cambio }, ++tick, Dt, m);
        void Pasos(int n, float x = 0, bool mantiene = false) { for (int i = 0; i < n; i++) Paso(x, mantiene: mantiene); }
        static string[] Sala(int ancho, int alto) { var f = new string[alto]; for (int i = 0; i < alto; i++) f[i] = new string(i == alto - 1 ? '#' : '.', ancho); return f; }

        float Cima(bool mantiene) { float y0 = s.pos.y, max = y0; Paso(salto: true, mantiene: mantiene); for (int i = 0; i < 60; i++) { Paso(mantiene: mantiene); max = Mathf.Max(max, s.pos.y); } return max - y0; }

        [Test] public void El_salto_llega_a_la_altura_pedida()
        {
            Mapa(Sala(10, 12)); Poner(5, 1); Pasos(3);
            float alto = Cima(true);
            // la media gravedad de la cima añade un poco sobre los 3,5
            Assert.That(alto, Is.InRange(3.45f, 4.1f));
        }
        [Test] public void Soltar_el_boton_acorta_el_salto()
        {
            Mapa(Sala(10, 12)); Poner(5, 1); Pasos(3); float largo = Cima(true); Pasos(30); float corto = Cima(false);
            Assert.That(corto, Is.LessThan(largo * .6f)); Assert.That(corto, Is.GreaterThan(.4f));
        }
        [Test] public void Coyote_dura_justo_sus_ticks()
        {
            int n = Mathf.RoundToInt(.1f / Dt);
            foreach (var (espera, esperado) in new[] { (n, Suceso.Salto), (n + 1, Suceso.Doble) })
            {
                Mapa("..........", "..........", "..........", "..........", "..........", "####......"); Poner(3.5f, 1); Pasos(2);
                while (s.suelo) Paso(1); // sale con 1 tick en el aire
                Pasos(espera - 2, 1);
                var ev = Paso(1, salto: true);
                Assert.That(ev & (Suceso.Salto | Suceso.Doble), Is.EqualTo(esperado), $"pulsando {espera} ticks después del último suelo");
            }
        }
        [Test] public void Buffer_salta_al_tocar_suelo()
        {
            Mapa(Sala(10, 12)); Poner(5, 1); s.pos.y += 4; s.saltosAire = 0;
            Suceso ev = 0; bool pulsado = false;
            for (int i = 0; i < 100 && (ev & Suceso.Salto) == 0; i++) { bool ya = !pulsado && s.pos.y - Motor.MedioAlto - 1f < 1f; ev = Paso(salto: ya, mantiene: pulsado); pulsado |= ya; }
            Assert.That(ev & Suceso.Salto, Is.EqualTo(Suceso.Salto));
        }
        [Test] public void Doble_salto_solo_una_vez()
        {
            Mapa(Sala(10, 20)); Poner(5, 1); Pasos(2); Paso(salto: true); Pasos(12, mantiene: true);
            Assert.That(Paso(salto: true) & Suceso.Doble, Is.EqualTo(Suceso.Doble)); Pasos(5, mantiene: true);
            Assert.That(Paso(salto: true) & (Suceso.Doble | Suceso.Salto), Is.EqualTo(Suceso.Nada));
        }
        [Test] public void El_dash_recorre_lo_suyo_y_no_atraviesa_muros()
        {
            Mapa(Sala(30, 8)); Poner(5, 1); Pasos(2); float x = s.pos.x; Paso(dash: true); while (s.EnDash(tick + 1)) Paso();
            Assert.That(s.pos.x - x, Is.InRange(3.3f, 4.4f));
            Mapa(".......#..", ".......#..", ".......#..", "##########"); Poner(5, 1); Pasos(2); Paso(1, dash: true); Pasos(20, 1);
            Assert.That(s.pos.x, Is.EqualTo(7f - Motor.MedioAncho).Within(.01f));
        }
        [Test] public void Solo_se_agarra_a_las_franjas()
        {
            foreach (var (c, agarra) in new[] { ('H', true), ('#', false) })
            {
                var f = Sala(8, 10); for (int i = 0; i < 9; i++) f[i] = "....." + c + ".."; Mapa(f); Poner(4.5f, 1); Pasos(2);
                Paso(1, salto: true); Pasos(25, 1, true); Assert.That(s.muro != 0, Is.EqualTo(agarra), c.ToString());
            }
        }
        [Test] public void Salto_de_muro_se_aleja()
        {
            var f = Sala(12, 12); for (int i = 0; i < 11; i++) f[i] = "........H..."; Mapa(f); Poner(7.5f, 1); Pasos(2); Paso(1, salto: true); Pasos(25, 1, true);
            Assert.That(Paso(1, salto: true) & Suceso.SaltoMuro, Is.EqualTo(Suceso.SaltoMuro)); Assert.That(s.vel.x, Is.LessThan(-5f));
        }
        [Test] public void El_color_decide_que_bloque_sostiene()
        {
            Mapa("..........", "..........", "..........", "RRRRRBBBBB", "..........", ".........."); Poner(2, 3); Pasos(5); Assert.That(s.suelo);
            Paso(cambio: true); Pasos(5); Assert.That(s.suelo, Is.False); Assert.That(s.azul);
        }
        [Test] public void No_cambia_si_quedaria_encerrada()
        {
            Mapa("RRRRRRRR", "BBBBBBBB", "BBBBBBBB", "BBBBBBBB", "BBBBBBBB", "BBBBBBBB", "RRRRRRRR"); Poner(4, 2);
            Assert.That(Paso(cambio: true) & Suceso.CambioNegado, Is.EqualTo(Suceso.CambioNegado)); Assert.That(s.azul, Is.False);
        }
        [Test] public void Los_pinchos_matan_y_caer_tambien()
        {
            Mapa("......", "......", "...^..", "######"); Poner(1.5f, 1); Pasos(2); Assert.That(m.Mortal(s, 0f), Is.False);
            bool toca = false; for (int i = 0; i < 20; i++) { Paso(1); toca |= m.Mortal(s, 0f); } Assert.That(toca); s.pos.y = -5; Assert.That(m.Mortal(s, 0f));
        }
        [Test] public void La_plataforma_lleva_a_UMA_y_el_piston_aplasta()
        {
            Mapa(Sala(20, 12));
            var g = new GameObject(); var p = g.AddComponent<Plataforma>(); g.transform.position = new Vector3(5, 3.5f); p.destino = new Vector2(8, 3); p.periodo = 4; p.Preparar(null);
            m.maquinas = m.solidas = new Maquina[] { p }; Poner(5, 4); Pasos(95);
            Assert.That(s.suelo); Assert.That(s.pos.x, Is.EqualTo(p.Pos(tick * Dt).x).Within(.1f)); Assert.That(s.pos.y, Is.EqualTo(p.Pos(tick * Dt).y + .5f + Motor.MedioAlto).Within(.02f));
            UnityEngine.Object.DestroyImmediate(g);

            g = new GameObject(); var k = g.AddComponent<Piston>(); g.transform.position = new Vector3(10, 6.75f); k.destino = new Vector2(0, -5); k.periodo = 3; k.Preparar(null);
            Mapa(Sala(20, 12)); m.maquinas = m.solidas = new Maquina[] { k }; Poner(10, 1);
            Suceso ev = 0; for (int i = 0; i < 150 && ev != Suceso.Aplastado; i++) ev = Paso();
            Assert.That(ev, Is.EqualTo(Suceso.Aplastado)); UnityEngine.Object.DestroyImmediate(g);
        }
        [Test] public void Un_paso_no_reserva_memoria()
        {
            Mapa(Sala(30, 8)); Poner(5, 1); Pasos(5);
            long antes = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) Paso(i / 60 % 2 == 0 ? 1 : -1, salto: i % 40 == 0, dash: i % 90 == 0);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - antes, Is.LessThan(100));
        }
    }
}
