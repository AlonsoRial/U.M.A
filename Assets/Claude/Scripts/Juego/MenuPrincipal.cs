using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Uma25
{
    public sealed class MenuPrincipal : MonoBehaviour
    {
        public ListaNiveles niveles;
        public Button[] botones;
        public TMP_Text[] textos;
        public GameObject principal;
        public Opciones opciones;

        void Start()
        {
            opciones.gameObject.SetActive(false);
            for (int i = 0; i < botones.Length; i++)
            {
                bool hay = i < niveles.niveles.Length;
                botones[i].gameObject.SetActive(hay);
                if (!hay) continue;
                var f = niveles.niveles[i];
                var m = Juego.Mejor(f.escena);
                // Cada nivel se abre al terminar el anterior.
                botones[i].interactable = i == 0 || Juego.Mejor(niveles.niveles[i - 1].escena) != null;
                textos[i].text = m != null ? $"{f.nombre}  <size=70%>{Juego.Reloj(m.tiempo)}</size>" : f.nombre;
                botones[i].onClick.AddListener(() => Juego.Cargar(f.escena));
            }
        }
        void Update() => Animado.Avanzar(Time.time);
        public void AbrirOpciones() { principal.SetActive(false); opciones.Abrir(principal); }
        public void Salir()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
