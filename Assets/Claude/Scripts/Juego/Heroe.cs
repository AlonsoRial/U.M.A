using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Uma25
{
    /// <summary>Lee los controles, llama al Motor y dibuja a UMA.</summary>
    public sealed class Heroe : MonoBehaviour
    {
        [Serializable] public struct Clip { public Sprite[] c; public float fps; }

        public InputActionAsset controles;
        public SpriteRenderer dibujo;
        public Light2D luz;
        public Color luzRoja = new Color(1f, .45f, .35f), luzAzul = new Color(.4f, .7f, 1f);
        public Clip quieto, correr, subir, caer, aterrizar, doble, dash, muro, muerte, renacer;

        [NonSerialized] public Estado s;
        [NonSerialized] public Entrada entrada;
        /// <summary>Las pruebas ponen aquí su entrada para jugar sin teclado.</summary>
        public Func<int, Entrada> piloto;

        Nivel n;
        Vector2 previa;
        InputAction aMover, aSalto, aDash, aCambio;
        float tClip; Clip clip; bool fijo;
        Vector3 escala = Vector3.one;
        float pasoSonido;

        public void Preparar(Nivel nivel, Vector2 pos)
        {
            n = nivel;
            s = Estado.Nuevo(pos, n.ajustes); previa = pos;
            Juego.AplicarTeclas(controles);
            var mapa = controles.FindActionMap("Juego", true);
            aMover = mapa["Mover"]; aSalto = mapa["Salto"]; aDash = mapa["Dash"]; aCambio = mapa["Cambio"];
            mapa.Enable();
            Poner(quieto);
        }
        void OnDestroy() => controles.FindActionMap("Juego").Disable();

        // Las pulsaciones se anotan en cada frame y se gastan en el siguiente tick: no se pierde ninguna.
        void Update()
        {
            if (Time.timeScale == 0f) { entrada = default; return; }
            entrada.x = aMover.ReadValue<Vector2>().x;
            entrada.saltoMantenido = aSalto.IsPressed();
            entrada.salto |= aSalto.WasPressedThisFrame();
            entrada.dash |= aDash.WasPressedThisFrame();
            entrada.cambio |= aCambio.WasPressedThisFrame();
        }

        public Suceso Tic(int tick)
        {
            previa = s.pos;
            float vyAntes = s.vel.y;
            var e = piloto != null ? piloto(tick) : entrada;
            entrada.salto = entrada.dash = entrada.cambio = false;
            var ev = Motor.Paso(ref s, e, tick, n.Dt, n.mundo);
            if (ev != Suceso.Nada) Efectos(ev, vyAntes);
            if (s.suelo && Mathf.Abs(s.vel.x) > 1f && (pasoSonido -= n.Dt) <= 0f) { pasoSonido = .26f; n.sonido.Tocar(Son.Paso, .5f); }
            Animar(ev, tick);
            return ev;
        }

        void Efectos(Suceso ev, float vyAntes)
        {
            var pies = s.pos + Vector2.down * Motor.MedioAlto;
            if ((ev & (Suceso.Salto | Suceso.SaltoMuro | Suceso.Doble)) != 0) { n.sonido.Tocar(Son.Salto); n.Polvo(pies, 5, 2.5f); escala = new Vector3(.8f, 1.2f, 1f); }
            if ((ev & Suceso.Dash) != 0) { n.sonido.Tocar(Son.Dash); n.Polvo(s.pos, 8, 4f); n.camara.Sacudir(.08f); escala = new Vector3(1.25f, .8f, 1f); }
            if ((ev & Suceso.Aterriza) != 0 && vyAntes < -6f) { n.sonido.Tocar(Son.Aterriza, .6f); n.Polvo(pies, 6, 2.5f); escala = new Vector3(1.2f, .82f, 1f); }
            if ((ev & Suceso.Cambio) != 0) n.sonido.Tocar(Son.Cambio);
            if ((ev & Suceso.CambioNegado) != 0) n.sonido.Tocar(Son.Cambio, .25f);
        }

        void Poner(in Clip c, bool completo = false)
        {
            if (clip.c == c.c && !completo) return;
            clip = c; tClip = 0f; fijo = completo;
        }
        bool Acabado => tClip * clip.fps >= clip.c.Length;

        void Animar(Suceso ev, int tick)
        {
            if (fijo && (Acabado || (clip.c == aterrizar.c && Mathf.Abs(s.vel.x) > 1f) || (clip.c == doble.c && s.suelo))) fijo = false;
            if ((ev & Suceso.Doble) != 0) Poner(doble, true);
            else if ((ev & Suceso.Aterriza) != 0 && Mathf.Abs(s.vel.x) < 1f) Poner(aterrizar, true);
            else if (s.EnDash(tick)) Poner(dash);
            else if (s.muro != 0) Poner(muro);
            else if (!fijo) Poner(!s.suelo ? s.vel.y > 2f ? subir : caer : Mathf.Abs(s.vel.x) > .5f ? correr : quieto);
        }

        public void Dibujar(float alfa, int tick)
        {
            transform.position = Vector2.Lerp(previa, s.pos, alfa);
            tClip += Time.deltaTime;
            bool unaVez = clip.c == muerte.c || clip.c == renacer.c || clip.c == doble.c || clip.c == dash.c || clip.c == aterrizar.c || clip.c == caer.c;
            int i = (int)(tClip * clip.fps);
            var sp = clip.c[unaVez ? Mathf.Min(i, clip.c.Length - 1) : i % clip.c.Length];
            if (dibujo.sprite != sp) dibujo.sprite = sp;
            dibujo.flipX = !s.derecha;
            escala = Vector3.Lerp(escala, Vector3.one, 1f - Mathf.Exp(-14f * Time.deltaTime));
            dibujo.transform.localScale = escala;
        }

        public void PintarLuz() => luz.color = s.azul ? luzAzul : luzRoja;
        public void Morir() { previa = s.pos; escala = Vector3.one; Poner(muerte, true); }
        public void Renacer(Vector2 pos, bool pila)
        {
            bool azul = s.azul;
            s = Estado.Nuevo(pos, n.ajustes); s.azul = azul; previa = pos;
            dibujo.enabled = true; luz.enabled = true;
            if (pila) Poner(renacer, true); else Poner(quieto);
        }
        public void Ocultar() { dibujo.enabled = false; luz.enabled = false; }
    }
}
