using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Uma25
{
    /// <summary>Volumen y cambio de teclas. Lo comparten el menú y la pausa.</summary>
    public sealed class Opciones : MonoBehaviour
    {
        [Serializable] public struct Tecla { public string accion; public int enlace; public Button boton; public TMP_Text texto; }
        public InputActionAsset controles;
        public Slider musica, efectos;
        public Tecla[] teclas;
        public Button volver;
        GameObject anterior;
        InputActionRebindingExtensions.RebindingOperation espera;
        int finEspera;
        /// <summary>Esperando una tecla: ese Esc cancela el cambio, no cierra el menú.</summary>
        public bool Esperando => espera != null || Time.frameCount - finEspera < 2;

        void Awake()
        {
            musica.SetValueWithoutNotify(Juego.Datos.musica); efectos.SetValueWithoutNotify(Juego.Datos.efectos);
            musica.onValueChanged.AddListener(v => { Juego.Datos.musica = v; Aplicar(); });
            efectos.onValueChanged.AddListener(v => { Juego.Datos.efectos = v; Aplicar(); });
            foreach (var t in teclas) t.boton.onClick.AddListener(() => Cambiar(t));
        }
        static void Aplicar() { var s = FindAnyObjectByType<Sonido>(); if (s) s.Volumen(); }

        public void Abrir(GameObject desde)
        {
            anterior = desde; gameObject.SetActive(true);
            Juego.AplicarTeclas(controles); Escribir();
            EventSystem.current.SetSelectedGameObject(volver.gameObject);
        }
        public void Volver() { gameObject.SetActive(false); anterior.SetActive(true); EventSystem.current.SetSelectedGameObject(anterior.GetComponentInChildren<Button>().gameObject); }
        void OnDisable() { espera?.Cancel(); Juego.Guardar(); }

        void Escribir() { foreach (var t in teclas) t.texto.text = controles.FindAction(t.accion, true).GetBindingDisplayString(t.enlace); }

        void Cambiar(Tecla t)
        {
            espera?.Cancel();
            var a = controles.FindAction(t.accion, true);
            bool activa = a.enabled;
            a.Disable();
            t.texto.text = "...";
            void Fin(InputActionRebindingExtensions.RebindingOperation op)
            {
                op.Dispose(); espera = null; finEspera = Time.frameCount;
                if (activa) a.Enable();
                Juego.Datos.teclas = controles.SaveBindingOverridesAsJson();
                Escribir();
            }
            espera = a.PerformInteractiveRebinding(t.enlace).WithControlsExcluding("Mouse").WithCancelingThrough("<Keyboard>/escape").OnComplete(Fin).OnCancel(Fin).Start();
        }
        public void Restaurar() { controles.RemoveAllBindingOverrides(); Juego.Datos.teclas = ""; Escribir(); }
    }
}
