using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Uma25
{
    /// <summary>
    /// Dirige el nivel. Es el único FixedUpdate/Update del juego: mueve a UMA, las máquinas cercanas y el decorado visible.
    /// </summary>
    public sealed class Nivel : MonoBehaviour
    {
        public enum Fase { Jugando, Muriendo, Renaciendo, Terminado }

        [Header("Reglas")]
        [Tooltip("Segundos de batería")] public float bateria = 90f;
        public float segundosPorTornillo = 3f;
        public Ajustes ajustes;
        public ListaNiveles niveles;

        [Header("Mapa")]
        public Tilemap terreno;
        public Tilemap rojo, azul, peligros;
        public Relieve relieveRojo, relieveAzul;

        [Header("Piezas")]
        public Heroe heroe;
        public Camara camara;
        public Interfaz interfaz;
        public Sonido sonido;
        public ParticleSystem polvo;

        [NonSerialized] public Mundo mundo;
        public Fase fase { get; private set; }
        public bool Jugando => fase == Fase.Jugando;
        public float Dt { get; private set; }
        public float Tiempo { get; private set; }
        public float Bateria { get; private set; }
        public int Tornillos { get; private set; }
        public int TornillosTotal { get; private set; }
        public int Muertes { get; private set; }

        int tick, finFase;
        Vector2 salida;
        Punto punto;
        bool sinBateria;
        float T => tick * Dt;

        void Awake()
        {
            Dt = Time.fixedDeltaTime;
            mundo = new Mundo { mapa = LeerMapa(), a = ajustes, maquinas = GetComponentsInChildren<Maquina>() };
            Array.Sort(mundo.maquinas, (a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            foreach (var m in mundo.maquinas) { m.Preparar(this); if (m is Tornillo) TornillosTotal++; }
            mundo.solidas = Array.FindAll(mundo.maquinas, m => m.EsSolida);

            salida = heroe.transform.position;
            Bateria = bateria;
            heroe.Preparar(this, salida);
            camara.Preparar(mundo.mapa.Limites, heroe.s.pos);
            PintarPolaridad();
        }

        /// <summary>Pasa los Tilemaps a la matriz de celdas. También lo usa el validador del editor.</summary>
        public Mapa LeerMapa()
        {
            terreno.CompressBounds();
            var b = terreno.cellBounds;
            var m = new Mapa(b.xMin, b.yMin, b.size.x, b.size.y);
            foreach (var tm in new[] { terreno, rojo, azul, peligros })
            {
                var tiles = tm.GetTilesBlock(new BoundsInt(b.xMin, b.yMin, 0, b.size.x, b.size.y, 1));
                for (int i = 0; i < tiles.Length; i++)
                {
                    var c = tiles[i] is AutoTile a ? a.tipo : tiles[i] is PinchoTile p ? p.tipo : Celda.Vacio;
                    if (c != Celda.Vacio) m[b.xMin + i % b.size.x, b.yMin + i / b.size.x] = c;
                }
            }
            return m;
        }

        void FixedUpdate()
        {
            tick++;
            float t = T;
            var maquinas = mundo.maquinas;
            var vista = camara.Vista;
            for (int i = 0; i < maquinas.Length; i++)
            {
                var m = maquinas[i];
                m.visible = vista.Overlaps(m.alcance);
                if (m.visible) m.Tic(this, t);
            }

            switch (fase)
            {
                case Fase.Jugando:
                    Tiempo += Dt;
                    Bateria -= Dt;
                    var ev = heroe.Tic(tick);
                    if ((ev & Suceso.Cambio) != 0) PintarPolaridad();
                    if (Bateria <= 0f) { sinBateria = true; Morir(); }
                    else if ((ev & Suceso.Aplastado) != 0 || mundo.Mortal(heroe.s, t)) Morir();
                    break;
                case Fase.Muriendo when tick >= finFase:
                    if (sinBateria) { Juego.Cargar(gameObject.scene.name); enabled = false; return; }
                    Renacer();
                    break;
                case Fase.Renaciendo when tick >= finFase:
                    fase = Fase.Jugando;
                    break;
                case Fase.Terminado when tick == finFase:
                    interfaz.MostrarResultado(this);
                    break;
            }
        }

        void Update()
        {
            // Se dibuja entre el tick anterior y el actual: movimiento suave a cualquier frecuencia de pantalla.
            float alfa = Mathf.Clamp01((Time.time - Time.fixedTime) / Dt), t = T - Dt + alfa * Dt;
            var maquinas = mundo.maquinas;
            for (int i = 0; i < maquinas.Length; i++) if (maquinas[i].visible) maquinas[i].Dibujar(t);
            heroe.Dibujar(alfa, tick);
            Animado.Avanzar(Time.time);
        }

        void LateUpdate() => camara.Seguir(heroe, Time.deltaTime);

        void Morir()
        {
            fase = Fase.Muriendo; finFase = tick + Mathf.RoundToInt(.6f / Dt); Muertes++;
            heroe.Morir();
            sonido.Tocar(Son.Muerte); camara.Sacudir(.35f); Polvo(heroe.s.pos, 24, 6f);
        }

        void Renacer()
        {
            fase = Fase.Renaciendo; finFase = tick + Mathf.RoundToInt(.4f / Dt);
            heroe.Renacer(salida, punto != null);
            if (punto) punto.Renacer(T);
            foreach (var m in mundo.maquinas) m.Reiniciar();
            sonido.Tocar(Son.Renace);
            PintarPolaridad();
        }

        public void Guardar(Punto p) { punto = p; salida = p.Salida; sonido.Tocar(Son.Punto); }

        public void Coger(Vector2 donde)
        {
            Tornillos++; Bateria = Mathf.Min(Bateria + segundosPorTornillo, bateria);
            sonido.Tocar(Son.Tornillo); Polvo(donde, 6, 3f);
        }

        public void Terminar()
        {
            fase = Fase.Terminado; finFase = tick + Mathf.RoundToInt(2.4f / Dt);
            heroe.Ocultar(); sonido.Tocar(Son.Meta);
        }

        /// <summary>Cambiar de color solo toca dos Tilemaps y dos materiales; los choques ya miran el estado de UMA.</summary>
        void PintarPolaridad()
        {
            bool a = heroe.s.azul;
            rojo.color = a ? new Color(1f, 1f, 1f, .22f) : Color.white;
            azul.color = a ? Color.white : new Color(1f, 1f, 1f, .22f);
            relieveRojo.Visible = !a; relieveAzul.Visible = a;
            heroe.PintarLuz();
        }

        public void Polvo(Vector2 p, int n, float fuerza)
        {
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < n; i++)
            {
                e.position = p; e.velocity = UnityEngine.Random.insideUnitCircle * fuerza;
                polvo.Emit(e, 1);
            }
        }
    }
}
