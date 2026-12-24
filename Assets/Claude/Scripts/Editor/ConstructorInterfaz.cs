using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Uma25.EditorTools
{
    /// <summary>Monta la interfaz (uGUI + TextMeshPro) con el arte de menús original.</summary>
    static class ConstructorInterfaz
    {
        static Dictionary<string, Sprite> sp;
        static TMP_FontAsset fuente;
        static readonly Color Tinta = new Color(.17f, .12f, .2f), Claro = new Color(1f, .93f, .85f);

        static TMP_FontAsset Fuente()
        {
            const string r = ConstructorAtlas.Arte + "Fuente.asset";
            var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(r);
            if (f) return f;
            f = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>("Assets/GameAssets(Art)/Menus/VCR_OSD_MONO_1.001.ttf"), 48, 5, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 512, 512);
            f.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzáéíóúñÁÉÍÓÚÑ0123456789 .,:;¡!¿?/+-%()'\"");
            AssetDatabase.CreateAsset(f, r);
            f.material.name = "Fuente"; f.atlasTexture.name = "Fuente";
            AssetDatabase.AddObjectToAsset(f.material, f); AssetDatabase.AddObjectToAsset(f.atlasTexture, f);
            f.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(f);
            return f;
        }

        // ------------------------------------------------------------ piezas sueltas
        static RectTransform Caja(Transform p, string n, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            var g = new GameObject(n, typeof(RectTransform)); var r = (RectTransform)g.transform; r.SetParent(p, false);
            r.anchorMin = r.anchorMax = r.pivot = ancla; r.anchoredPosition = pos; r.sizeDelta = tam;
            return r;
        }
        static Image Img(Transform p, string n, string s, Vector2 ancla, Vector2 pos, Vector2 tam, Color? c = null, bool corta = false)
        {
            var i = Caja(p, n, ancla, pos, tam).gameObject.AddComponent<Image>(); i.sprite = sp[s]; i.color = c ?? Color.white; i.raycastTarget = false;
            if (corta) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1f; }
            return i;
        }
        static TMP_Text Txt(Transform p, string n, string t, Vector2 ancla, Vector2 pos, Vector2 tam, float cuerpo, Color c, TextAlignmentOptions al = TextAlignmentOptions.Center)
        {
            var x = Caja(p, n, ancla, pos, tam).gameObject.AddComponent<TextMeshProUGUI>(); x.font = fuente; x.text = t; x.fontSize = cuerpo; x.color = c; x.alignment = al; x.raycastTarget = false; x.textWrappingMode = TextWrappingModes.NoWrap;
            return x;
        }
        static readonly Vector2 C = Vector2.one * .5f;
        static Button Bot(Transform p, string t, Vector2 pos, Vector2 tam, UnityAction f, float cuerpo = 34)
        {
            var i = Img(p, "Boton_" + t, "boton", C, pos, tam, null, true); i.raycastTarget = true;
            var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i;
            var k = b.colors; k.highlightedColor = k.selectedColor = new Color(1f, .85f, .55f); k.pressedColor = new Color(.85f, .6f, .4f); k.normalColor = new Color(.9f, .9f, .9f); k.disabledColor = new Color(.45f, .45f, .5f, .8f); b.colors = k;
            Txt(i.transform, "Texto", t, C, new Vector2(0, 3), tam, cuerpo, Tinta);
            if (f != null) UnityEventTools.AddPersistentListener(b.onClick, f);
            return b;
        }
        static RectTransform Lienzo(Transform padre)
        {
            var g = new GameObject("Interfaz", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); if (padre) g.transform.SetParent(padre, false);
            var c = g.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 10;
            var s = g.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1f; s.referencePixelsPerUnit = 96f; // 3 px por píxel de sprite
            var e = new GameObject("Eventos", typeof(EventSystem), typeof(InputSystemUIInputModule)); e.transform.SetParent(padre ? padre : null, false);
            e.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return (RectTransform)g.transform;
        }
        static GameObject Panel(Transform p, string n, string titulo, Vector2 tam)
        {
            var velo = Img(p, n, "blanco", C, Vector2.zero, new Vector2(4000, 3000), new Color(.05f, .04f, .1f, .72f)); velo.raycastTarget = true;
            var f = Img(velo.transform, "Marco", "panel", C, Vector2.zero, tam, null, true);
            Txt(f.transform, "Titulo", titulo, new Vector2(.5f, 1f), new Vector2(0, -130), new Vector2(tam.x, 80), 62, Claro);
            return velo.gameObject;
        }

        static Opciones PanelOpciones(Transform p, InputActionAsset controles)
        {
            var g = Panel(p, "Opciones", "OPCIONES", new Vector2(1240, 960)); var m = g.transform.GetChild(0);
            var o = g.AddComponent<Opciones>(); o.controles = controles;
            Slider Barra(string t, float y)
            {
                Txt(m, t, t, C, new Vector2(-300, y), new Vector2(420, 50), 34, Claro, TextAlignmentOptions.Right);
                var fondo = Img(m, "Barra_" + t, "blanco", C, new Vector2(230, y), new Vector2(440, 26), Tinta); fondo.raycastTarget = true;
                var s = fondo.gameObject.AddComponent<Slider>();
                var zona = Caja(fondo.transform, "Relleno", C, Vector2.zero, Vector2.zero); zona.anchorMin = Vector2.zero; zona.anchorMax = Vector2.one; zona.sizeDelta = new Vector2(-8, -8);
                var rel = Img(zona, "Valor", "blanco", C, Vector2.zero, Vector2.zero, new Color(1f, .75f, .4f)); s.fillRect = rel.rectTransform;
                var asa = Img(zona, "Asa", "blanco", C, Vector2.zero, new Vector2(20, 26), Claro); asa.raycastTarget = true; s.handleRect = asa.rectTransform; s.targetGraphic = asa;
                return s;
            }
            o.musica = Barra("Música", 200); o.efectos = Barra("Efectos", 135);
            // Índices dentro de cada acción: el compuesto Flechas es 0 y sus partes 1 y 2.
            var filas = new[] { ("Izquierda", "Juego/Mover", 1), ("Derecha", "Juego/Mover", 2), ("Saltar", "Juego/Salto", 1), ("Dash", "Juego/Dash", 0), ("Cambiar color", "Juego/Cambio", 0) };
            o.teclas = new Opciones.Tecla[filas.Length];
            for (int i = 0; i < filas.Length; i++)
            {
                float y = 60 - i * 68;
                Txt(m, filas[i].Item1, filas[i].Item1, C, new Vector2(-300, y), new Vector2(420, 50), 34, Claro, TextAlignmentOptions.Right);
                var b = Bot(m, "Tecla" + i, new Vector2(230, y), new Vector2(440, 64), null, 28);
                o.teclas[i] = new Opciones.Tecla { accion = filas[i].Item2, enlace = filas[i].Item3, boton = b, texto = b.GetComponentInChildren<TMP_Text>() };
            }
            Bot(m, "Restaurar", new Vector2(-230, -335), new Vector2(400, 84), o.Restaurar);
            o.volver = Bot(m, "Volver", new Vector2(230, -335), new Vector2(400, 84), o.Volver);
            return o;
        }

        // ------------------------------------------------------------ marcador, pausa y resultado
        public static Interfaz EnJuego(Transform padre, Nivel n, Dictionary<string, Sprite> sprites)
        {
            sp = sprites; fuente = Fuente();
            var c = Lienzo(padre); var i = c.gameObject.AddComponent<Interfaz>(); i.nivel = n;
            Vector2 ai = new Vector2(0, 1);
            Img(c, "Batería_marco", "blanco", ai, new Vector2(36, -36), new Vector2(312, 42), Tinta);
            Img(c, "Batería_polo", "blanco", ai, new Vector2(348, -46), new Vector2(10, 22), Tinta);
            i.barra = Img(c, "Batería", "blanco", ai, new Vector2(42, -42), new Vector2(300, 30)); i.barra.type = Image.Type.Filled; i.barra.fillMethod = Image.FillMethod.Horizontal;
            i.colorBarra = new Gradient { colorKeys = new[] { new GradientColorKey(new Color(.95f, .3f, .25f), .15f), new GradientColorKey(new Color(1f, .75f, .35f), .45f), new GradientColorKey(new Color(.5f, .85f, .55f), .8f) } };
            i.textoBateria = Txt(c, "Segundos", "90", ai, new Vector2(42, -42), new Vector2(300, 30), 26, Tinta);
            Img(c, "Icono", "icono_tornillo", ai, new Vector2(36, -90), new Vector2(48, 48));
            i.textoTornillos = Txt(c, "Tornillos", "0/0", ai, new Vector2(94, -90), new Vector2(240, 48), 34, Claro, TextAlignmentOptions.Left);
            i.titulo = Txt(c, "Nombre", "", C, new Vector2(0, 260), new Vector2(1400, 120), 72, Claro);

            i.pausa = Panel(c, "Pausa", "PAUSA", new Vector2(860, 800)); var m = i.pausa.transform.GetChild(0);
            i.continuar = Bot(m, "Continuar", new Vector2(0, 130), new Vector2(480, 96), i.Continuar);
            Bot(m, "Reintentar", new Vector2(0, 22), new Vector2(480, 96), i.Reintentar);
            Bot(m, "Opciones", new Vector2(0, -86), new Vector2(480, 96), i.AbrirOpciones);
            Bot(m, "Menú", new Vector2(0, -194), new Vector2(480, 96), i.IrAlMenu);

            i.resultado = Panel(c, "Resultado", "NIVEL COMPLETADO", new Vector2(1100, 860)); m = i.resultado.transform.GetChild(0);
            i.textoResultado = Txt(m, "Texto", "", C, new Vector2(0, 65), new Vector2(900, 340), 40, Claro);
            i.siguiente = Bot(m, "Siguiente", new Vector2(0, -160), new Vector2(480, 96), i.Siguiente);
            Bot(m, "Repetir", new Vector2(-235, -262), new Vector2(440, 84), i.Reintentar);
            Bot(m, "Menú", new Vector2(235, -262), new Vector2(440, 84), i.IrAlMenu);

            i.opciones = PanelOpciones(c, n.heroe.controles);
            foreach (var g in new[] { i.pausa, i.resultado, i.opciones.gameObject }) g.SetActive(false);
            return i;
        }

        // ------------------------------------------------------------ menú principal
        public static void Menu(Dictionary<string, Sprite> sprites, ListaNiveles lista)
        {
            sp = sprites; fuente = Fuente();
            var cam = ConstructorPiezas.Camara_(null); ConstructorPiezas.Sonidos(null, false);
            var c = Lienzo(null);
            var fondo = Img(c, "Ilustración", "ilustracion", C, Vector2.zero, Vector2.zero);
            fondo.rectTransform.anchorMin = Vector2.zero; fondo.rectTransform.anchorMax = Vector2.one;
            var aj = fondo.gameObject.AddComponent<AspectRatioFitter>(); aj.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; aj.aspectRatio = 16f / 9f;
            var pr = Caja(c, "Principal", new Vector2(0, .5f), Vector2.zero, new Vector2(960, 1080));
            Img(pr, "Título", "titulo", C, new Vector2(-10, 330), new Vector2(240 * 3, 76 * 3));
            var men = c.gameObject.AddComponent<MenuPrincipal>(); men.niveles = lista; men.principal = pr.gameObject;
            men.botones = new Button[6]; men.textos = new TMP_Text[6];
            for (int i = 0; i < 6; i++) { men.botones[i] = Bot(pr, "Nivel" + i, new Vector2(-10, 130 - i * 92), new Vector2(620, 88), null, 30); men.textos[i] = men.botones[i].GetComponentInChildren<TMP_Text>(); }
            Bot(pr, "Opciones", new Vector2(-170, -440), new Vector2(300, 84), men.AbrirOpciones, 28);
            Bot(pr, "Salir", new Vector2(150, -440), new Vector2(300, 84), men.Salir, 28);
            men.opciones = PanelOpciones(c, AssetDatabase.LoadAssetAtPath<InputActionAsset>(ConstructorAtlas.Raiz + "Datos/Controles.inputactions"));
            men.opciones.gameObject.SetActive(false);
            UnityEngine.Object.FindAnyObjectByType<EventSystem>().firstSelectedGameObject = men.botones[0].gameObject;
        }
    }
}
