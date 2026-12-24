using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Uma25.EditorTools
{
    /// <summary>Crea materiales, casillas, prefabs y el catálogo a partir de los atlas. Se puede volver a ejecutar: conserva los GUID.</summary>
    public static class ConstructorPiezas
    {
        const string Raiz = ConstructorAtlas.Raiz, Pref = Raiz + "Prefabs/", Datos = Raiz + "Datos/";
        static Dictionary<string, Sprite> sp;
        static Material lit, malla;
        static readonly List<Catalogo.Pieza> cat = new List<Catalogo.Pieza>();

        static Sprite S(string n) => sp.TryGetValue(n, out var s) ? s : throw new Exception("Falta el sprite " + n);
        static Sprite[] Serie(string n) { var l = new List<Sprite>(); for (int i = 0; sp.TryGetValue($"{n}_{i}", out var s); i++) l.Add(s); return l.Count > 0 ? l.ToArray() : new[] { S(n) }; }

        [MenuItem("UMA 2.5D/Reconstruir/2. Piezas y catálogo", priority = 101)]
        public static void Construir()
        {
            sp = ConstructorAtlas.Sprites(); cat.Clear();
            foreach (var d in new[] { "Prefabs", "Prefabs/Decorado", "Datos", "Arte" }) Directory.CreateDirectory(Raiz + d);
            lit = Mat("Arte/Lit.mat", "Universal Render Pipeline/2D/Sprite-Lit-Default");
            malla = Mat("Arte/Relieve.mat", "Universal Render Pipeline/2D/Mesh2D-Lit-Default");
            malla.mainTexture = S("lado_muro_arriba").texture;
            Mat("Arte/Fondo.mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default");

            Musica(); Casillas(); Maquinas(); Decorado();
            var ajustes = Dato<Ajustes>("Ajustes"); var lista = Dato<ListaNiveles>("Niveles");
            NivelBase(ajustes, lista, Heroe());
            var c = Dato<Catalogo>("Catalogo"); c.piezas = cat.ToArray(); EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            EscribirCatalogo();
            Debug.Log($"Piezas: {cat.Count} en el catálogo");
        }

        // ------------------------------------------------------------ utilidades
        public static T Dato<T>(string n) where T : ScriptableObject
        {
            string ruta = $"{Datos}{n}.asset";
            var a = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (!a) AssetDatabase.CreateAsset(a = ScriptableObject.CreateInstance<T>(), ruta);
            return a;
        }
        static Material Mat(string r, string shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Raiz + r);
            if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), Raiz + r);
            m.shader = Shader.Find(shader);
            return m;
        }
        /// <summary>La música se lee del disco mientras suena; por defecto Unity la deja entera y descomprimida en memoria.</summary>
        static void Musica()
        {
            foreach (var n in new[] { "tema", "ascensor" })
            {
                var i = (AudioImporter)AssetImporter.GetAtPath(Raiz + "Audio/" + n + ".ogg"); var s = i.defaultSampleSettings;
                s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .6f; s.preloadAudioData = false;
                i.defaultSampleSettings = s; i.SaveAndReimport();
            }
        }
        static GameObject Guardar(GameObject g, string ruta) { var p = PrefabUtility.SaveAsPrefabAsset(g, Pref + ruta + ".prefab"); Object.DestroyImmediate(g); return p; }

        static SpriteRenderer Dibujo(Transform padre, string nombre, Sprite s, int orden, bool azulejo = false, Vector2 tam = default)
        {
            var g = new GameObject(nombre); if (padre) g.transform.SetParent(padre, false);
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = lit; r.sortingLayerName = "Playground"; r.sortingOrder = orden;
            if (azulejo) { r.drawMode = SpriteDrawMode.Tiled; r.size = tam; }
            return r;
        }
        static Relieve Bulto(Transform padre, string lado, Vector2 caja, int orden)
        {
            var g = new GameObject("Relieve"); g.transform.SetParent(padre, false); g.SetActive(false);
            var r = g.AddComponent<Relieve>(); g.GetComponent<MeshRenderer>().sharedMaterial = malla;
            r.arriba = S(lado + "_arriba"); r.lateral = S(lado + "_lateral"); r.abajo = S(lado + "_abajo"); r.caja = caja; r.orden = orden;
            g.SetActive(true);
            return r;
        }
        static Light2D Luz(Transform padre, Color c, float fuerza, float radio, float dentro = 0f)
        {
            var g = new GameObject("Luz"); g.transform.SetParent(padre, false);
            var l = g.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point; l.color = c; l.intensity = fuerza; l.pointLightOuterRadius = radio; l.pointLightInnerRadius = dentro; l.falloffIntensity = .6f;
            l.targetSortingLayers = SortingLayer.layers.Where(x => x.name != "Background").Select(x => x.id).ToArray();
            var so = new SerializedObject(l); // sin propiedad pública para escribirlo
            so.FindProperty("m_NormalMapQuality").intValue = (int)Light2D.NormalMapQuality.Fast; so.ApplyModifiedPropertiesWithoutUndo();
            return l;
        }
        static T Maquina<T>(string nombre, Action<T> montar, string uso, string origen, Catalogo.Grupo grupo, Vector2 medidas, int cuadros) where T : Maquina
        {
            var g = new GameObject(nombre); var m = g.AddComponent<T>();
            montar(m);
            var p = Guardar(g, nombre);
            cat.Add(new Catalogo.Pieza { nombre = nombre, grupo = grupo, prefab = p, uso = uso, origen = origen, medidas = medidas, cuadros = cuadros });
            return p.GetComponent<T>();
        }

        // ------------------------------------------------------------ casillas
        static void Casillas()
        {
            AutoTile Auto(string nombre, Celda tipo, string serie, Sprite unico, string uso, string origen)
            {
                var t = Dato<AutoTile>("Casilla_" + nombre); t.tipo = tipo; t.unico = unico; t.variantes = null; t.rellenos = null;
                if (serie != null)
                {
                    t.variantes = new Sprite[256];
                    for (int i = 0; i < 256; i++) sp.TryGetValue($"{serie}_{i % 16}_{i / 16}", out t.variantes[i]);
                    t.rellenos = Serie("relleno"); t.unico = S(serie + "_0_0");
                }
                EditorUtility.SetDirty(t);
                cat.Add(new Catalogo.Pieza { nombre = nombre, grupo = Catalogo.Grupo.Terreno, tile = t, uso = uso, origen = origen, medidas = Vector2.one, cuadros = 1 });
                return t;
            }
            const string ts = "TilesSet/Tileset UMA_diffusemap.png";
            Auto("Muro", Celda.Muro, "muro", null, "Suelo y paredes. Elige solo bordes y esquinas; el interior se oscurece.", ts);
            Auto("Agarre", Celda.Agarre, "agarre", null, "Igual que Muro, con franjas amarillas en los lados: UMA se cuelga y salta de pared en pared.", ts);
            Auto("Rojo", Celda.Rojo, null, S("bloque_rojo"), "Sólido con la polaridad roja (la inicial). También se puede agarrar.", "Switch/pk_redplattaform_tile.png");
            Auto("Azul", Celda.Azul, null, S("bloque_azul"), "Sólido con la polaridad azul. También se puede agarrar.", "Switch/pk_blueplattaform_tile.png");
            foreach (var (n, c) in new[] { ("Pinchos_Arriba", Celda.PinchoArriba), ("Pinchos_Abajo", Celda.PinchoAbajo), ("Pinchos_Izquierda", Celda.PinchoIzq), ("Pinchos_Derecha", Celda.PinchoDer) })
            {
                var t = Dato<PinchoTile>("Casilla_" + n); t.tipo = c; t.cuadros = Serie("pincho"); EditorUtility.SetDirty(t);
                cat.Add(new Catalogo.Pieza { nombre = n, grupo = Catalogo.Grupo.Peligros, tile = t, uso = "Pinchos fijos. Se pintan: 100 pinchos cuestan lo mismo que uno.", origen = "hz_pinchos/hz_pinchos idel3-Sheet.png", medidas = Vector2.one, cuadros = 40 });
            }
        }

        // ------------------------------------------------------------ máquinas
        static void Maquinas()
        {
            var P = Catalogo.Grupo.Peligros; var M = Catalogo.Grupo.Mecanicas;
            Maquina<Sierra>("Sierra", m => { m.cuadros = Serie("sierra"); m.dibujo = Dibujo(m.transform, "Dibujo", m.cuadros[0], 5); },
                "Mata al tocarla. Con Destino distinto de (0,0) va y viene; Periodo es el tiempo de ida y vuelta.", "hz_sierra/Sierras spritesheet.png", P, Vector2.one * 2f, 14);
            Maquina<PinchosRitmo>("Pinchos_Ritmo", m =>
            {
                m.cuadros = Serie("pincho"); m.periodo = 2.4f;
                m.dibujo = Dibujo(m.transform, "Dibujo", m.cuadros[0], 4, true, new Vector2(2, 1)); // sale desde detrás de las casillas del suelo
            }, "Pinchos que salen y se esconden; asoman un poco antes de salir. Van justo encima de un suelo.", "hz_pinchos/hz_pinchos idel3-Sheet.png", P, new Vector2(2, 1), 40);
            Maquina<Tuberia>("Tuberia", m =>
            {
                m.cuadros = Serie("tuberia"); m.periodo = 3.4f;
                m.dibujo = Dibujo(m.transform, "Dibujo", m.cuadros[0], 32, true, new Vector2(3, 1));
                m.dibujo.transform.localPosition = new Vector3(0f, .5f, Relieve.Frente);
            }, "Se calienta, arde y se enfría. Se pone sobre casillas de Muro: el suelo lo hace el muro.", "hz_tuberías/Tuberia caliente -Sheet.png", P, new Vector2(3, 1), 33);
            Maquina<Piston>("Piston", m =>
            {
                m.cuadros = Serie("piston_cabeza"); m.periodo = 3f; m.destino = new Vector2(0, -4);
                m.cabeza = Dibujo(m.transform, "Cabeza", m.cuadros[0], 12); m.cabeza.transform.localPosition = new Vector3(0, 0, Relieve.Frente);
                var col = Dibujo(m.transform, "Columna", S("piston_columna"), 11, true, new Vector2(3, 10)); col.transform.localPosition = new Vector3(0, .75f, Relieve.Frente);
                Bulto(m.transform, "lado_plataforma", new Vector2(2.9f, 1.4f), -9);
            }, "Tiembla, cae y aplasta. Destino es cuánto baja. Se coloca con la cabeza arriba.", "hz_pistones/hz_Piston_Grande_Prepara.png", P, new Vector2(3, 1.5f), 14);
            Maquina<Torreta>("Torreta", m =>
            {
                m.cuadros = Serie("torreta"); m.cuadrosBala = Serie("bala");
                Dibujo(m.transform, "Base", S("torreta_base"), 6);
                m.canon = Dibujo(m.transform, "Cañon", m.cuadros[0], 8);
                m.balas = new SpriteRenderer[6];
                for (int i = 0; i < 6; i++) { m.balas[i] = Dibujo(m.transform, "Bala" + i, m.cuadrosBala[0], 22); m.balas[i].enabled = false; }
            }, "Apunta si ve a UMA, avisa 0,4 s y dispara. Los bloques le tapan la vista.", "hz_torreta/hz_Torreta Cañon Disparo-Sheet.png", P, new Vector2(1, 2), 8);
            Maquina<Plataforma>("Plataforma", m =>
            {
                m.destino = new Vector2(6, 0); m.periodo = 5f;
                m.dibujo = Dibujo(m.transform, "Dibujo", S("plataforma"), 30, true, new Vector2(3, 1)); m.dibujo.transform.localPosition = new Vector3(0, 0, Relieve.Frente);
                m.relieve = Bulto(m.transform, "lado_plataforma", new Vector2(3, 1), -9);
            }, "Va y viene llevando a UMA. Destino = recorrido.", "PlataformaMovimiento/pk_plataform_tile_diffuse.png", M, new Vector2(3, 1), 1);
            Maquina<Punto>("Punto_Control", m =>
            {
                m.activar = Serie("punto"); m.renacer = Serie("punto_renacer"); m.dibujo = Dibujo(m.transform, "Dibujo", m.activar[0], 8);
                var l = Luz(m.transform, new Color(1f, .7f, .4f), 1.1f, 5f); l.enabled = false; l.transform.localPosition = new Vector3(0, 1.2f, 0); m.luz = l;
            }, "Punto de control. Su base va a la altura del suelo.", "UMA_Checkpoint/Checkpoint-Sheet.png", M, new Vector2(3, 1), 10);
            Maquina<Tornillo>("Tornillo", m => { m.cuadros = Serie("tornillo"); m.dibujo = Dibujo(m.transform, "Dibujo", m.cuadros[0], 15); },
                "Recogible: +3 s de batería. El original traía el dibujo sin usar.", "hz_torreta/Tornillo-Sheet.png", M, Vector2.one * .5f, 8);
            Maquina<Ascensor>("Ascensor", m =>
            {
                m.cuadros = Serie("ascensor"); m.vacio = S("ascensor_vacio"); m.dibujo = Dibujo(m.transform, "Dibujo", m.vacio, 34);
                m.dibujo.transform.localPosition = new Vector3(0, 0, Relieve.Frente);
                Luz(m.transform, new Color(1f, .85f, .6f), 1.2f, 7f).transform.localPosition = new Vector3(0, 2.5f, 0);
            }, "Salida del nivel. Su base va a la altura del suelo.", "Ascensor 2/Ascensor-Sheet.png", M, new Vector2(4, 6), 40);
            Maquina<Bichejo>("Bichejo", m => { m.quieto = Serie("bichejo_quieto"); m.correr = Serie("bichejo_correr"); m.dibujo = Dibujo(m.transform, "Dibujo", m.quieto[0], 9); },
                "Ambiente: huye cuando UMA se acerca. Voltéalo con Flip X.", "LIttle_UMA/Sprites", M, new Vector2(1.5f, 2), 20);
        }

        // ------------------------------------------------------------ decorado
        static void Decorado()
        {
            var fondo = AssetDatabase.LoadAssetAtPath<Material>(Raiz + "Arte/Fondo.mat");
            void Pieza(string nombre, Catalogo.Grupo grupo, string serie, float fps, Material m, string uso, string origen, Action<GameObject> extra = null)
            {
                var c = Serie(serie);
                var r = Dibujo(null, nombre, c[0], 0); r.sharedMaterial = m;
                if (m == fondo) r.sortingLayerName = "Background";
                if (c.Length > 1) { var a = r.gameObject.AddComponent<Animado>(); a.cuadros = c; a.fps = fps; }
                extra?.Invoke(r.gameObject);
                var medidas = (Vector2)c[0].bounds.size;
                var p = Guardar(r.gameObject, "Decorado/" + nombre);
                cat.Add(new Catalogo.Pieza { nombre = nombre, grupo = grupo, prefab = p, uso = uso, origen = origen, medidas = medidas, cuadros = c.Length });
            }
            for (int i = 1; i <= 8; i++) Pieza($"Maquina_Suelo_{i}", Catalogo.Grupo.FondoSuelo, $"maquina_abajo_{i}", 10f, fondo, "Maquinaria apoyada en el suelo. Capas Cercana y Media.", $"BG1/Bg_Animado_Abajo_{i}-Sheet.png");
            for (int i = 1; i <= 6; i++) Pieza($"Maquina_Techo_{i}", Catalogo.Grupo.FondoTecho, $"maquina_arriba_{i}", 10f, fondo, "Maquinaria colgada del techo. Capas Cercana y Media.", $"BG1/Bg_Animado_Arriba_{i}-Sheet.png");
            for (int i = 0; i < 3; i++) Pieza($"Pared_{i + 1}", Catalogo.Grupo.FondoPared, $"pared_{i}", 0f, fondo, "Pared de 20 x 11,25 casillas que encaja con las otras dos. Capa Lejana.", "BG2/BG_Tileable_sheet.png");
            Pieza("Planta_Colgante", Catalogo.Grupo.Vegetacion, "planta_colgante", 0, lit, "Cuelga de un borde. Capa Juego.", "TilesSet/Tileset UMA_diffusemap.png");
            Pieza("Hierba", Catalogo.Grupo.Vegetacion, "hierba", 0, lit, "Tapa el canto de una casilla de suelo. Capa Juego.", "TilesSet/Tileset UMA_diffusemap.png");
            Pieza("Arbusto", Catalogo.Grupo.Vegetacion, "arbusto", 0, lit, "Mata de 3x3. Queda bien en la capa Delante.", "TilesSet/Tileset UMA_diffusemap.png");
            Pieza("Viga", Catalogo.Grupo.FondoPared, "viga", 0, lit, "Columna metálica. Estírala con Size (modo Tiled). Capa Juego o Cercana.", "TilesSet/Tileset UMA_diffusemap.png",
                g => { var r = g.GetComponent<SpriteRenderer>(); r.drawMode = SpriteDrawMode.Tiled; r.size = new Vector2(1, 8); });
            Pieza("Lampara_Techo", Catalogo.Grupo.Luces, "lampara_techo", 0, lit, "Lámpara con luz real. Pocas a la vez en pantalla: cada luz cuesta.", "TilesSet/Tileset UMA_diffusemap.png",
                g => { var l = Luz(g.transform, new Color(1f, .8f, .5f), 1.5f, 8f, .5f); l.transform.localPosition = new Vector3(0, -1.2f, 0); });
            Pieza("Lampara_Muro", Catalogo.Grupo.Luces, "lampara_muro", 0, lit, "Lámpara de pared con luz real.", "TilesSet/Tileset UMA_diffusemap.png",
                g => Luz(g.transform, new Color(1f, .75f, .45f), 1.3f, 6f, .3f));
            foreach (var (n, s) in new[] { ("Salto", "salto"), ("Dash", "dash"), ("Agarrarse", "agarrarse"), ("Cambio", "switch") })
                Pieza("Tutorial_" + n, Catalogo.Grupo.Tutoriales, "tutorial_" + s, 10f, fondo, "Pantalla que enseña la tecla. Capa Cercana.", $"Tutoriales/sprites/Tutorial_{n}-Sheet.png");
        }

        // ------------------------------------------------------------ héroe
        static GameObject Heroe()
        {
            var g = new GameObject("UMA"); var h = g.AddComponent<Heroe>();
            h.controles = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Datos + "Controles.inputactions");
            h.dibujo = Dibujo(g.transform, "Dibujo", S("uma_quieto_0"), 20); h.dibujo.transform.localPosition = Vector3.down * Motor.MedioAlto;
            h.luz = Luz(g.transform, h.luzRoja, 1.1f, 6.5f, .4f); h.luz.transform.localPosition = Vector3.up * .7f;
            Heroe.Clip C(string n, float fps) => new Heroe.Clip { c = Serie(n), fps = fps };
            var salto = Serie("uma_salto");
            h.quieto = C("uma_quieto", 12); h.correr = C("uma_correr", 16); h.doble = C("uma_doble", 20); h.dash = C("uma_dash", 26); h.muro = C("uma_muro", 1); h.muerte = C("uma_muerte", 22); h.renacer = C("uma_renacer", 15);
            h.subir = new Heroe.Clip { c = new[] { salto[0] }, fps = 1 }; h.caer = new Heroe.Clip { c = new[] { salto[1], salto[2], salto[3] }, fps = 10 }; h.aterrizar = new Heroe.Clip { c = new[] { salto[4] }, fps = 10 };
            return Guardar(g, "UMA");
        }

        // ------------------------------------------------------------ nivel base
        static void NivelBase(Ajustes ajustes, ListaNiveles lista, GameObject heroe)
        {
            var raiz = new GameObject("Nivel"); raiz.SetActive(false);
            var n = raiz.AddComponent<Nivel>(); n.ajustes = ajustes; n.niveles = lista;

            var rej = new GameObject("Casillas", typeof(Grid)); rej.transform.SetParent(raiz.transform, false); rej.transform.localPosition = Vector3.zero;
            Tilemap Mapa(string nombre, int orden, float z)
            {
                var g = new GameObject(nombre, typeof(Tilemap), typeof(TilemapRenderer)); g.transform.SetParent(rej.transform, false); g.transform.localPosition = new Vector3(0, 0, z);
                var r = g.GetComponent<TilemapRenderer>(); r.sharedMaterial = lit; r.sortingLayerName = "Playground"; r.sortingOrder = orden;
                return g.GetComponent<Tilemap>();
            }
            n.peligros = Mapa("Peligros", 3, 0f);
            n.terreno = Mapa("Terreno", 30, Relieve.Frente);
            n.rojo = Mapa("Rojo", 29, Relieve.Frente); n.azul = Mapa("Azul", 28, Relieve.Frente);
            Relieve Lados(Tilemap t, string lado, int orden) { var r = Bulto(raiz.transform, lado, Vector2.one, orden); r.name = "Relieve_" + t.name; r.mapa = t; return r; }
            Lados(n.terreno, "lado_muro", -10); n.relieveRojo = Lados(n.rojo, "lado_rojo", -8); n.relieveAzul = Lados(n.azul, "lado_azul", -8);

            var piezas = new GameObject("Piezas"); piezas.transform.SetParent(raiz.transform, false);
            var fondos = new GameObject("Parallax"); fondos.transform.SetParent(raiz.transform, false);
            void Capa(string nombre, float z, Color c, string sorting, int orden)
            {
                var g = new GameObject(nombre); g.transform.SetParent(fondos.transform, false);
                var p = g.AddComponent<CapaParallax>(); p.profundidad = z; p.tinte = c; p.capaDibujo = sorting; p.orden = orden; p.Aplicar();
            }
            Capa("1_Lejana", 26f, new Color(.36f, .36f, .5f), "Background", 0);
            Capa("2_Media", 13f, new Color(.62f, .6f, .82f), "Background", 10);
            Capa("3_Cercana", 5f, new Color(.95f, .92f, 1f), "Background", 20);
            Capa("4_Juego", 0f, Color.white, "Playground", 31);
            Capa("5_Delante", -5f, new Color(.2f, .27f, .3f), "Foreground", 0);

            var h = (GameObject)PrefabUtility.InstantiatePrefab(heroe, raiz.transform); n.heroe = h.GetComponent<Heroe>();

            var cam = Camara_(raiz.transform); n.camara = cam.gameObject.AddComponent<Camara>();
            LuzGlobal(raiz.transform);
            n.sonido = Sonidos(raiz.transform, true);
            n.polvo = Polvo(raiz.transform);
            n.interfaz = ConstructorInterfaz.EnJuego(raiz.transform, n, sp);
            raiz.SetActive(true);
            // Guardar activo hace que se ejecuten los OnEnable de editor sobre un objeto temporal; es inofensivo.
            Guardar(raiz, "Nivel_Base");
        }
        internal static Camera Camara_(Transform padre)
        {
            var g = new GameObject("Camara") { tag = "MainCamera" }; if (padre) g.transform.SetParent(padre, false);
            g.transform.position = new Vector3(0, 0, -Camara.Distancia);
            var c = g.AddComponent<Camera>(); c.orthographic = false; c.fieldOfView = 30f; c.nearClipPlane = 1f; c.farClipPlane = 120f;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.10f, .10f, .16f); c.allowHDR = false; c.allowMSAA = false;
            g.AddComponent<AudioListener>(); g.AddComponent<UniversalAdditionalCameraData>();
            return c;
        }
        internal static void LuzGlobal(Transform padre)
        {
            var g = new GameObject("Luz_Global"); if (padre) g.transform.SetParent(padre, false);
            var l = g.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Global; l.intensity = .62f; l.color = new Color(.82f, .85f, 1f);
            l.targetSortingLayers = SortingLayer.layers.Where(x => x.name != "Background").Select(x => x.id).ToArray();
        }
        internal static Sonido Sonidos(Transform padre, bool tema)
        {
            var g = new GameObject("Sonido"); if (padre) g.transform.SetParent(padre, false);
            var s = g.AddComponent<Sonido>();
            s.efectos = g.AddComponent<AudioSource>(); s.efectos.playOnAwake = false;
            s.musica = g.AddComponent<AudioSource>(); s.musica.loop = true; s.musica.playOnAwake = true;
            s.musica.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Raiz + (tema ? "Audio/tema.ogg" : "Audio/ascensor.ogg"));
            Sonido.Toma T(Son son, string ruta, float v) => new Sonido.Toma { son = son, clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta) ?? throw new Exception("Falta " + ruta), volumen = v };
            const string F = "Assets/SFX Y Musica/SFX/", A = Raiz + "Audio/";
            s.tomas = new[]
            {
                T(Son.Salto, F + "UMA_Jump.wav", .6f), T(Son.Dash, F + "dash.wav", .7f), T(Son.Aterriza, F + "caida.wav", .5f), T(Son.Cambio, F + "switch.wav", .7f),
                T(Son.Muerte, F + "explosion-47163.mp3", .7f), T(Son.Renace, F + "respawn_audio.wav", .6f), T(Son.Paso, F + "UMA_Pasos.wav", .35f),
                T(Son.Tornillo, A + "tornillo.wav", .5f), T(Son.Disparo, A + "disparo.wav", .5f), T(Son.Punto, A + "punto.wav", .5f), T(Son.Meta, A + "meta.wav", .6f)
            };
            return s;
        }
        static ParticleSystem Polvo(Transform padre)
        {
            var g = new GameObject("Polvo"); g.transform.SetParent(padre, false);
            var p = g.AddComponent<ParticleSystem>(); p.Stop();
            var m = p.main; m.loop = false; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(.2f, .5f); m.startSize = new ParticleSystem.MinMaxCurve(.06f, .16f); m.maxParticles = 128; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = .3f; m.startColor = new Color(.85f, .88f, 1f, .9f); m.startSpeed = 0f;
            var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            var t = p.sizeOverLifetime; t.enabled = true; t.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
            var hoja = p.textureSheetAnimation; hoja.enabled = true; hoja.mode = ParticleSystemAnimationMode.Sprites; hoja.AddSprite(S("polvo"));
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = MatPolvo(); r.sortingLayerName = "Playground"; r.sortingOrder = 40;
            return p;
        }
        static Material MatPolvo() { var m = Mat("Arte/Polvo.mat", "Universal Render Pipeline/2D/Sprite-Unlit-Default"); m.mainTexture = S("polvo").texture; return m; }

        // ------------------------------------------------------------ documento
        const string FueraDelCatalogo = @"
## UMA

Van en el atlas `Juego` y los usa el prefab `UMA`: quieto (40 cuadros), correr (8), salto (12), doble salto (12), dash (13), agarrarse (1), muerte (13) y renacer (10).

## Arte original que no uso

| Dibujo | Motivo |
|---|---|
| `Pantalla de Carga/` (30720 x 360) | Los niveles cargan sin espera |
| `Tutoriales/Tutorial_Movimiento` | Es una copia de `Tutorial_Dash` |
| `UMA_Run/UMA Correr`, `UMA_lateral/` | Versiones anteriores de UMA |
| `GameObject/TorretaInf`, `TorretaSup` | Versión anterior de la torreta |
| `Menus/Boton(96x32)`, `cruz`, `sonido 1 y 2`, botones sueltos de PLAY y EXIT | El menú nuevo usa `Boton(400x70)` |
| `Inicio/Titulo UMA_ILUSTRACION + TITULO` | Uso la ilustración y el título por separado |
| `Erick/Playground/` | Pruebas y un paisaje de parallax con otro estilo |

## Sonido

| Archivo | Uso |
|---|---|
| `SFX/UMA_Jump`, `dash`, `caida`, `switch`, `UMA_Pasos`, `respawn_audio`, `explosion-47163` | Los mismos, desde su carpeta original |
| `Claude/Audio/tema.ogg`, `ascensor.ogg` | `Theme_UMA.wav` y `ascensor.wav` comprimidos (28 MB pasan a 1,3 MB) |
| `Claude/Audio/tornillo`, `disparo`, `punto`, `meta` | Nuevos, hechos por código |
| `Musica/prueba/nier.mp3` | Sin usar: parece música comercial |
";
        static void EscribirCatalogo()
        {
            var b = new StringBuilder("# Catálogo de piezas\n\nLo genera `UMA 2.5D > Reconstruir > 2. Piezas y catálogo`; no lo edites a mano.\nMedidas en casillas (1 casilla = 32 px). Las rutas de origen parten de la carpeta del arte original.\n");
            foreach (var g in cat.GroupBy(c => c.grupo))
            {
                b.Append($"\n## {g.Key}\n\n| Pieza | Medidas | Cuadros | Uso | Dibujo original |\n|---|---|---|---|---|\n");
                foreach (var c in g) b.Append($"| {c.nombre} | {c.medidas.x:0.#} x {c.medidas.y:0.#} | {c.cuadros} | {c.uso} | `{c.origen}` |\n");
            }
            b.Append(FueraDelCatalogo);
            File.WriteAllText(Raiz + "Docs/3_Catalogo.md", b.ToString());
            AssetDatabase.ImportAsset(Raiz + "Docs/3_Catalogo.md");
        }
    }
}
