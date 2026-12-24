using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Uma25
{
    /// <summary>Marcador, pausa y resultado de un nivel.</summary>
    public sealed class Interfaz : MonoBehaviour
    {
        public Nivel nivel;
        public Image barra;
        public Gradient colorBarra;
        public TMP_Text textoBateria, textoTornillos, titulo;
        public GameObject pausa, resultado;
        public Opciones opciones;
        public TMP_Text textoResultado;
        public Button siguiente, continuar;

        InputAction aPausa;
        int segundos = -1, tornillos = -1;
        float tTitulo = 2.5f;

        void Start()
        {
            pausa.SetActive(false); resultado.SetActive(false); opciones.gameObject.SetActive(false);
            aPausa = nivel.heroe.controles.FindAction("Juego/Pausa", true);
            int i = nivel.niveles.Indice(gameObject.scene.name);
            titulo.text = i >= 0 ? nivel.niveles.niveles[i].nombre : gameObject.scene.name;
        }

        void Update()
        {
            if (aPausa.WasPressedThisFrame() && nivel.fase != Nivel.Fase.Terminado && !opciones.Esperando)
            {
                if (opciones.gameObject.activeSelf) opciones.Volver(); else Pausar(!pausa.activeSelf);
            }
            if (tTitulo > 0f) { tTitulo -= Time.deltaTime; titulo.alpha = Mathf.Clamp01(tTitulo); }

            float f = nivel.Bateria / nivel.bateria;
            barra.fillAmount = f; barra.color = colorBarra.Evaluate(f);
            // El texto solo se rehace cuando cambia el número: SetText cada frame rehace la malla.
            int s = Mathf.Max(0, Mathf.CeilToInt(nivel.Bateria));
            if (s != segundos) { segundos = s; textoBateria.SetText("{0}", s); }
            if (nivel.Tornillos != tornillos) { tornillos = nivel.Tornillos; textoTornillos.SetText("{0}/{1}", (float)tornillos, nivel.TornillosTotal); }
        }

        public void Pausar(bool si)
        {
            Time.timeScale = si ? 0f : 1f;
            pausa.SetActive(si); opciones.gameObject.SetActive(false);
            if (si) EventSystem.current.SetSelectedGameObject(continuar.gameObject);
        }
        public void Continuar() => Pausar(false);
        public void AbrirOpciones() { pausa.SetActive(false); opciones.Abrir(pausa); }
        public void Reintentar() => Juego.Cargar(gameObject.scene.name);
        public void IrAlMenu() => Juego.Cargar(Juego.Menu);

        public void MostrarResultado(Nivel n)
        {
            var escena = gameObject.scene.name;
            bool record = Juego.Apuntar(escena, n.Tiempo, n.Tornillos);
            int i = n.niveles.Indice(escena);
            var ficha = i >= 0 ? n.niveles.niveles[i] : default;
            string medalla = n.Tiempo <= ficha.oro ? "<color=#FFD45E>ORO</color>" : n.Tiempo <= ficha.plata ? "<color=#C9D6DF>PLATA</color>" : "<color=#D08A5B>BRONCE</color>";
            textoResultado.text = $"{medalla}\n\nTiempo  {Juego.Reloj(n.Tiempo)}{(record ? "  <color=#FFD45E>¡récord!</color>" : "")}\nTornillos  {n.Tornillos}/{n.TornillosTotal}\nUMAs perdidas  {n.Muertes}";
            siguiente.gameObject.SetActive(i >= 0 && i + 1 < n.niveles.niveles.Length);
            resultado.SetActive(true);
            EventSystem.current.SetSelectedGameObject(resultado.GetComponentInChildren<Button>().gameObject);
        }
        public void Siguiente() => Juego.Cargar(nivel.niveles.niveles[nivel.niveles.Indice(gameObject.scene.name) + 1].escena);
    }
}
