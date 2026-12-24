using System;
using UnityEngine;

namespace Uma25
{
    public enum Son { Salto, Dash, Aterriza, Cambio, Muerte, Renace, Paso, Tornillo, Disparo, Punto, Meta }

    public sealed class Sonido : MonoBehaviour
    {
        [Serializable] public struct Toma { public Son son; public AudioClip clip; [Range(0f, 1f)] public float volumen; }
        public Toma[] tomas;
        public AudioSource efectos, musica;
        readonly Toma[] tabla = new Toma[Enum.GetValues(typeof(Son)).Length];

        void Awake()
        {
            foreach (var t in tomas) { tabla[(int)t.son] = t; if (t.clip) t.clip.LoadAudioData(); }
            Volumen();
        }
        public void Volumen() { efectos.volume = Juego.Datos.efectos; musica.volume = Juego.Datos.musica * .6f; }
        public void Tocar(Son s, float v = 1f)
        {
            var t = tabla[(int)s];
            if (t.clip) efectos.PlayOneShot(t.clip, t.volumen * v);
        }
    }
}
