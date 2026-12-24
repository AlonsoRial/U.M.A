using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Uma25.EditorTools
{
    /// <summary>
    /// Juega el nivel solo, con el mismo Motor que la partida, y dice si se puede terminar.
    /// shortcut: no cuenta las balas de las torretas (dependen de hacia dónde mira cada una); si una torreta cierra un paso, no lo detecta.
    /// </summary>
    public static class Validador
    {
        public sealed class Resultado { public bool llega, tapiado; public float segundos; public int probados; public List<Entrada> entradas; public Vector2 masCerca; }
        struct Nodo { public Estado s; public int padre, tick; public byte accion; }

        const int Paso = 5; // ticks por decisión
        // x, salto (0 suelto, 1 pulsa, 2 mantiene), dash, cambio
        static readonly (int x, int salto, bool dash, bool cambio)[] Acciones =
        {
            (1,0,false,false), (1,1,false,false), (1,2,false,false), (1,0,true,false), (-1,0,false,false), (-1,1,false,false), (-1,2,false,false), (-1,0,true,false),
            (0,0,false,false), (1,0,false,true), (-1,0,false,true), (1,2,false,true), (-1,2,false,true), (0,1,false,false), (0,2,false,false)
        };
        static Entrada Leer(int a, int i) { var k = Acciones[a]; return new Entrada { x = k.x, salto = k.salto == 1 && i == 0, saltoMantenido = k.salto > 0, dash = k.dash && i == 0, cambio = k.cambio && i == 0 }; }

        public static Resultado Resolver(Mundo m, Vector2 salida, Rect meta, float dt = .02f, int tope = 400000, int tickInicial = 0, float segundosMax = 300f)
        {
            var dist = Distancias(m.mapa, meta);
            int D(Vector2 p) { int x = Mathf.FloorToInt(p.x) - m.mapa.x0, y = Mathf.Clamp(Mathf.FloorToInt(p.y) - m.mapa.y0, 0, m.mapa.alto - 1); return x < 0 || x >= m.mapa.ancho ? 9999 : dist[y * m.mapa.ancho + x]; }

            if (D(salida) == 9999) return new Resultado { tapiado = true, masCerca = salida };
            var nodos = new List<Nodo>(tope) { new Nodo { s = Estado.Nuevo(salida, m.a), padre = -1, tick = tickInicial } };
            var vistos = new HashSet<long>();
            var cubos = new List<Queue<int>>();
            void Meter(int id, int c) { while (cubos.Count <= c) cubos.Add(new Queue<int>()); cubos[c].Enqueue(id); }
            Meter(0, D(salida));
            int menor = 0, mejorD = int.MaxValue;
            var r = new Resultado { masCerca = salida };

            while (nodos.Count < tope)
            {
                while (menor < cubos.Count && cubos[menor].Count == 0) menor++;
                if (menor >= cubos.Count) break;
                int id = cubos[menor].Dequeue(); var n = nodos[id];
                for (int k = 0; k < Acciones.Length; k++)
                {
                    var s = n.s; int t = n.tick; bool vivo = true, fin = false;
                    for (int i = 0; i < Paso && vivo && !fin; i++)
                    {
                        t++;
                        vivo = (Motor.Paso(ref s, Leer(k, i), t, dt, m) & Suceso.Aplastado) == 0 && !m.Mortal(s, t * dt);
                        fin = vivo && s.Caja.Overlaps(meta);
                    }
                    if (!vivo || (t - tickInicial) * dt > segundosMax) continue;
                    if (!fin && !vistos.Add(Clave(s, t, m))) continue;
                    nodos.Add(new Nodo { s = s, padre = id, tick = t, accion = (byte)k });
                    int d = D(s.pos);
                    if (d < mejorD) { mejorD = d; r.masCerca = s.pos; }
                    if (fin)
                    {
                        r.llega = true; r.segundos = (t - tickInicial) * dt; r.probados = nodos.Count;
                        var ac = new List<int>();
                        for (int j = nodos.Count - 1; nodos[j].padre >= 0; j = nodos[j].padre) ac.Add(nodos[j].accion);
                        ac.Reverse();
                        r.entradas = ac.SelectMany(a => Enumerable.Range(0, Paso).Select(i => Leer(a, i))).ToList();
                        return r;
                    }
                    // Distancia primero, y un poco de tiempo para que esperar a un pistón no gane a rodearlo.
                    int cubo = d + (t - tickInicial) / 100;
                    Meter(nodos.Count - 1, cubo); if (cubo < menor) menor = cubo;
                }
            }
            r.probados = nodos.Count;
            return r;
        }

        /// <summary>Junta estados casi iguales. Cerca de máquinas también distingue el momento del ciclo.</summary>
        static long Clave(in Estado s, int t, Mundo m)
        {
            long k = Mathf.FloorToInt(s.pos.x * 2f) & 0xFFF;
            k = k << 10 | (uint)(Mathf.FloorToInt(s.pos.y * 2f) & 0x3FF);
            k = k << 4 | (uint)(Mathf.RoundToInt(s.vel.x / 5f) & 15);
            k = k << 4 | (uint)(Mathf.RoundToInt(s.vel.y / 4f) & 15);
            k = k << 2 | (uint)s.saltosAire & 3;
            k = k << 1 | (s.azul ? 1u : 0u); k = k << 1 | (s.dashListo ? 1u : 0u); k = k << 1 | (s.subiendo ? 1u : 0u); k = k << 1 | (s.EnDash(t) ? 1u : 0u);
            k = k << 2 | (uint)(s.muro + 1); k = k << 1 | (s.agarre > 0f ? 1u : 0u);
            uint f = 0;
            foreach (var q in m.maquinas)
            {
                if (q is Torreta || q is Tornillo || q is Punto || q is Bichejo || q is Ascensor) continue;
                var a = q.alcance; a.xMin -= 4f; a.xMax += 4f; a.yMin -= 4f; a.yMax += 4f;
                if (a.Contains(s.pos)) { f = 1u + (uint)(t / 15 % 31); break; }
            }
            return k << 5 | f;
        }

        /// <summary>Casillas de aire hasta la salida, en 4 direcciones. Los bloques de color cuentan como paso.</summary>
        static int[] Distancias(Mapa m, Rect meta)
        {
            var d = Enumerable.Repeat(9999, m.ancho * m.alto).ToArray();
            var cola = new Queue<int>();
            for (int i = 0; i < d.Length; i++) if (meta.Contains(new Vector2(m.x0 + i % m.ancho + .5f, m.y0 + i / m.ancho + .5f))) { d[i] = 0; cola.Enqueue(i); }
            while (cola.Count > 0)
            {
                int i = cola.Dequeue(), x = i % m.ancho, y = i / m.ancho;
                void V(int a, int b)
                {
                    if (a < 0 || b < 0 || a >= m.ancho || b >= m.alto) return;
                    int j = b * m.ancho + a; var c = m[m.x0 + a, m.y0 + b];
                    if (d[j] <= d[i] + 1 || c == Celda.Muro || c == Celda.Agarre) return;
                    d[j] = d[i] + 1; cola.Enqueue(j);
                }
                V(x + 1, y); V(x - 1, y); V(x, y + 1); V(x, y - 1);
            }
            return d;
        }

        // ------------------------------------------------------------ sobre la escena abierta
        public static Mundo MundoDe(Nivel n)
        {
            var maquinas = n.GetComponentsInChildren<Maquina>();
            foreach (var q in maquinas) q.Preparar(n);
            return new Mundo { mapa = n.LeerMapa(), a = n.ajustes, maquinas = maquinas, solidas = System.Array.FindAll(maquinas, q => q.EsSolida) };
        }

        /// <summary>Devuelve el informe y si todo está bien. Comprueba la salida y cada punto de control.</summary>
        public static bool Comprobar(Nivel n, out string informe, out Resultado desdeInicio)
        {
            desdeInicio = null;
            var m = MundoDe(n);
            var sal = m.maquinas.OfType<Ascensor>().ToArray();
            if (sal.Length != 1) { informe = $"Tiene que haber un Ascensor (hay {sal.Length})."; return false; }
            Vector2 ini = n.heroe.transform.position;
            if (m.mapa.Choca(Motor.CajaEn(ini), false)) { informe = "UMA empieza metida en un bloque."; return false; }

            var b = new System.Text.StringBuilder(); bool bien = true;
            desdeInicio = Resolver(m, ini, sal[0].Zona);
            if (desdeInicio.llega)
            {
                b.AppendLine($"Se puede terminar. Una solución dura {desdeInicio.segundos:0.0} s y la batería, {n.bateria:0} s.");
                if (desdeInicio.segundos > n.bateria) { bien = false; b.AppendLine("La batería se acaba antes: súbela o acorta el nivel."); }
            }
            else if (desdeInicio.tapiado) { bien = false; b.AppendLine("No hay hueco hasta la salida: los bloques de Muro o Agarre la tapan."); }
            else { bien = false; b.AppendLine($"No encuentro cómo terminarlo. Lo más cerca de la salida: x {desdeInicio.masCerca.x:0}, y {desdeInicio.masCerca.y:0} ({desdeInicio.probados} intentos)."); }
            foreach (var p in m.maquinas.OfType<Punto>().OrderBy(p => p.origen.x))
            {
                var r = Resolver(m, p.Salida, sal[0].Zona);
                if (r.llega) continue;
                bien = false; b.AppendLine($"Desde el punto de control de x {p.origen.x:0} no se llega a la salida (se queda en x {r.masCerca.x:0}, y {r.masCerca.y:0}).");
            }
            if (m.maquinas.Any(q => q is Torreta)) b.AppendLine("Las balas de las torretas no se simulan: pruébalas jugando.");
            informe = b.ToString().TrimEnd();
            return bien;
        }

        [MenuItem("UMA 2.5D/Comprobar nivel abierto", priority = 2)]
        static void Menu()
        {
            var n = Object.FindAnyObjectByType<Nivel>();
            if (!n) { EditorUtility.DisplayDialog("Comprobar nivel", "La escena abierta no tiene un Nivel.", "Vale"); return; }
            Comprobar(n, out var texto, out _);
            EditorUtility.DisplayDialog("Comprobar nivel", texto, "Vale");
        }
    }
}
