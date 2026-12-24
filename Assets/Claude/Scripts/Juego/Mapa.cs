using UnityEngine;

namespace Uma25
{
    public enum Celda : byte { Vacio, Muro, Agarre, Rojo, Azul, PinchoArriba, PinchoAbajo, PinchoIzq, PinchoDer }

    /// <summary>El nivel como matriz de bytes: choques y pinchos se resuelven leyendo celdas, sin Physics2D.</summary>
    public sealed class Mapa
    {
        public readonly int x0, y0, ancho, alto;
        readonly byte[] celdas;

        public Mapa(int x0, int y0, int ancho, int alto)
        {
            this.x0 = x0; this.y0 = y0; this.ancho = ancho; this.alto = alto;
            celdas = new byte[ancho * alto];
        }

        public float Suelo => y0;
        public Rect Limites => new Rect(x0, y0, ancho, alto);

        /// <summary>Los lados del mapa son muro; por arriba y por abajo se puede salir (abajo = morir).</summary>
        public Celda this[int x, int y]
        {
            get
            {
                x -= x0; y -= y0;
                if (x < 0 || x >= ancho) return Celda.Muro;
                return y < 0 || y >= alto ? Celda.Vacio : (Celda)celdas[y * ancho + x];
            }
            set => celdas[(y - y0) * ancho + x - x0] = (byte)value;
        }

        public bool Solida(int x, int y, bool azul)
        {
            var c = this[x, y];
            return c == Celda.Muro || c == Celda.Agarre || (azul ? c == Celda.Azul : c == Celda.Rojo);
        }

        public bool Choca(in Rect r, bool azul)
        {
            const float e = 1e-3f;
            int x1 = Mathf.FloorToInt(r.xMin + e), x2 = Mathf.FloorToInt(r.xMax - e);
            int y1 = Mathf.FloorToInt(r.yMin + e), y2 = Mathf.FloorToInt(r.yMax - e);
            for (int y = y1; y <= y2; y++)
                for (int x = x1; x <= x2; x++)
                    if (Solida(x, y, azul)) return true;
            return false;
        }

        public bool Pincha(in Rect r)
        {
            int x1 = Mathf.FloorToInt(r.xMin), x2 = Mathf.FloorToInt(r.xMax);
            int y1 = Mathf.FloorToInt(r.yMin), y2 = Mathf.FloorToInt(r.yMax);
            for (int y = y1; y <= y2; y++)
                for (int x = x1; x <= x2; x++)
                {
                    var c = this[x, y];
                    if (c < Celda.PinchoArriba) continue;
                    // La punta mide 20 de 32 px; se perdonan los bordes de la celda.
                    var p = c switch
                    {
                        Celda.PinchoArriba => new Rect(x + .12f, y, .76f, .6f),
                        Celda.PinchoAbajo => new Rect(x + .12f, y + .4f, .76f, .6f),
                        Celda.PinchoIzq => new Rect(x + .4f, y + .12f, .6f, .76f),
                        _ => new Rect(x, y + .12f, .6f, .76f),
                    };
                    if (p.Overlaps(r)) return true;
                }
            return false;
        }

        /// <summary>Línea de visión: avanza de cuarto en cuarto de celda.</summary>
        public bool Visible(Vector2 a, Vector2 b, bool azul)
        {
            int n = Mathf.CeilToInt(Vector2.Distance(a, b) * 4f);
            for (int i = 1; i < n; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)n);
                if (Solida(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), azul)) return false;
            }
            return true;
        }
    }
}
