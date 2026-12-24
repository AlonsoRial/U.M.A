using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Uma25.EditorTools
{
    /// <summary>Crea escenas de nivel: vacías, o desde un mapa de texto (Niveles/*.txt). También decora y pone piezas.</summary>
    public static class CreadorNiveles
    {
        const string Raiz = ConstructorAtlas.Raiz, Escenas = Raiz + "Escenas/";
        static Catalogo cat;
        static Catalogo Cat => cat ? cat : cat = Catalogo.Cargar();
        public static Catalogo.Pieza Pieza(string n) => Cat.piezas.First(p => p.nombre == n);

        // ------------------------------------------------------------ poner cosas
        public static Tilemap MapaDe(Nivel n, TileBase t) => t is PinchoTile ? n.peligros : t is AutoTile a && a.tipo == Celda.Rojo ? n.rojo : t is AutoTile b && b.tipo == Celda.Azul ? n.azul : n.terreno;

        public static void Pintar(Nivel n, Vector3Int c, TileBase t)
        {
            foreach (var m in new[] { n.terreno, n.rojo, n.azul, n.peligros }) if (m.HasTile(c)) m.SetTile(c, null); // una sola cosa por casilla
            if (t) MapaDe(n, t).SetTile(c, t);
        }
        public static GameObject Poner(Nivel n, Catalogo.Pieza p, Vector3 pos, CapaParallax capa = null)
        {
            var padre = capa ? capa.transform : n.transform.Find("Piezas");
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p.prefab, padre);
            if (!capa) { g.transform.position = new Vector3(pos.x, pos.y, 0f); return g; }
            g.transform.position = new Vector3(pos.x, pos.y, capa.profundidad);
            foreach (var r in g.GetComponentsInChildren<SpriteRenderer>()) { r.color = capa.tinte; r.sortingLayerName = capa.capaDibujo; r.sortingOrder = capa.orden; }
            return g;
        }
        public static CapaParallax Capa(Nivel n, int i) => n.GetComponentsInChildren<CapaParallax>().OrderByDescending(c => c.profundidad).ElementAt(i);

        // ------------------------------------------------------------ crear escenas
        public static Nivel Nuevo(string nombre)
        {
            Directory.CreateDirectory(Escenas);
            var esc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Raiz + "Prefabs/Nivel_Base.prefab"));
            EditorSceneManager.SaveScene(esc, Escenas + nombre + ".unity");
            return g.GetComponent<Nivel>();
        }
        public static Nivel NuevoVacio(string nombre)
        {
            var n = Nuevo(nombre); var muro = Pieza("Muro").tile;
            for (int x = 0; x < 48; x++) for (int y = 0; y < 18; y++) if (y < 3 || y > 15 || x < 2 || x > 45) n.terreno.SetTile(new Vector3Int(x, y, 0), muro);
            n.heroe.transform.position = new Vector3(5.5f, 3f + Motor.MedioAlto, 0f);
            Poner(n, Pieza("Ascensor"), new Vector3(41.5f, 3f, 0f));
            Decorar(n, 1); Guardar(n);
            return n;
        }
        /// <summary>Unity solo guarda los cambios hechos por código sobre un prefab si se le avisa.</summary>
        public static void Registrar(GameObject g) { foreach (var c in g.GetComponentsInChildren<Component>(true)) PrefabUtility.RecordPrefabInstancePropertyModifications(c); }
        static void Guardar(Nivel n) { Registrar(n.gameObject); EditorSceneManager.MarkSceneDirty(n.gameObject.scene); EditorSceneManager.SaveScene(n.gameObject.scene); }

        /// <summary>
        /// Formato: cabecera "clave = valor", líneas "letra : Pieza campo=valor ..." y el dibujo tras "mapa:".
        /// Fijos: # Muro, H Agarre, R Rojo, B Azul, ^ v &lt; > pinchos, @ UMA, C punto de control, E ascensor, o tornillo, S sierra.
        /// </summary>
        public static Nivel DesdeTexto(string ruta)
        {
            var lineas = File.ReadAllLines(ruta); int corte = Array.FindIndex(lineas, l => l.Trim() == "mapa:");
            if (corte < 0) throw new Exception(ruta + ": falta la línea 'mapa:'");
            var datos = new Dictionary<string, string>(); var letras = new Dictionary<char, string[]>();
            foreach (var l in lineas.Take(corte).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("//")))
            {
                if (l.Length > 2 && l[1] == ' ' && l[2] == ':') { letras[l[0]] = l.Substring(3).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); continue; }
                int i = l.IndexOf('='); datos[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim();
            }
            letras.TryAdd('C', new[] { "Punto_Control" }); letras.TryAdd('E', new[] { "Ascensor" }); letras.TryAdd('o', new[] { "Tornillo" }); letras.TryAdd('S', new[] { "Sierra" });
            var tiles = new Dictionary<char, string> { ['#'] = "Muro", ['H'] = "Agarre", ['R'] = "Rojo", ['B'] = "Azul", ['^'] = "Pinchos_Arriba", ['v'] = "Pinchos_Abajo", ['<'] = "Pinchos_Izquierda", ['>'] = "Pinchos_Derecha" };

            var n = Nuevo(datos["escena"]);
            float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            if (datos.TryGetValue("bateria", out var bat)) n.bateria = F(bat);
            var mapa = lineas.Skip(corte + 1).ToList(); while (mapa.Count > 0 && mapa[^1].Trim() == "") mapa.RemoveAt(mapa.Count - 1);
            int alto = mapa.Count, ancho = mapa.Max(l => l.TrimEnd().Length); var muro = Pieza("Muro").tile;
            for (int f = 0; f < alto; f++)
            {
                int y = alto - 1 - f; var l = mapa[f].PadRight(ancho, '.');
                for (int x = 0; x < ancho; x++)
                {
                    char c = l[x]; var celda = new Vector3Int(x, y, 0);
                    if (c == '.' || c == ' ') continue;
                    if (tiles.TryGetValue(c, out var tn)) { var t = Pieza(tn).tile; MapaDe(n, t).SetTile(celda, t); continue; }
                    if (c == '@') { n.heroe.transform.position = new Vector3(x + .5f, y + Motor.MedioAlto, 0f); continue; }
                    if (!letras.TryGetValue(c, out var def)) throw new Exception($"{ruta}: no sé qué es '{c}' en x {x}, y {y}");
                    var p = Pieza(def[0]); var g = Poner(n, p, Vector3.zero); var m = g.GetComponent<Maquina>(); var so = new SerializedObject(m);
                    foreach (var par in def.Skip(1).Select(s => s.Split('=')))
                    {
                        var prop = so.FindProperty(par[0]) ?? throw new Exception($"{ruta}: {def[0]} no tiene '{par[0]}'");
                        if (prop.propertyType == SerializedPropertyType.Vector2) { var v = par[1].Split(','); prop.vector2Value = new Vector2(F(v[0]), F(v[1])); }
                        else if (prop.propertyType == SerializedPropertyType.Integer) prop.intValue = int.Parse(par[1]);
                        else prop.floatValue = F(par[1]);
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                    int w = m is Plataforma a ? a.ancho : m is Tuberia b ? b.ancho : m is PinchosRitmo d ? d.ancho : 1;
                    // Las anchas se escriben en su casilla izquierda; lo que se apoya, a ras del suelo de su casilla.
                    g.transform.position = m is Punto || m is Ascensor || m is Bichejo ? new Vector3(x + .5f, y, 0f) : m is Piston ? new Vector3(x + .5f, y + .75f, 0f) : new Vector3(x + w * .5f, y + .5f, 0f);
                    if (m is Tuberia) for (int i = 0; i < w; i++) n.terreno.SetTile(celda + new Vector3Int(i, 0, 0), muro);
                }
            }
            if (datos.TryGetValue("tutoriales", out var tut))
                foreach (var t in tut.Split(';')) { var v = t.Trim().Split(' '); var q = new Vector3(F(v[1]), F(v[2]), 0f); EnCapa(n, Pieza("Tutorial_" + v[0]), 2, q); }
            Decorar(n, datos.TryGetValue("semilla", out var sem) ? int.Parse(sem) : 1);
            Apuntar(datos["escena"], datos.TryGetValue("nombre", out var nom) ? nom : datos["escena"], datos.TryGetValue("oro", out var oro) ? F(oro) : 0f, datos.TryGetValue("plata", out var plata) ? F(plata) : 0f);
            Guardar(n);
            return n;
        }
        /// <summary>Añade el nivel a la lista del menú, o actualiza su ficha.</summary>
        public static void Apuntar(string escena, string nombre, float oro, float plata)
        {
            var l = ConstructorPiezas.Dato<ListaNiveles>("Niveles"); int i = l.niveles == null ? -1 : l.Indice(escena);
            var f = new ListaNiveles.Ficha { escena = escena, nombre = nombre, oro = oro, plata = plata };
            if (i >= 0) l.niveles[i] = f; else l.niveles = (l.niveles ?? Array.Empty<ListaNiveles.Ficha>()).Append(f).ToArray();
            EditorUtility.SetDirty(l); AssetDatabase.SaveAssets();
        }
        // ------------------------------------------------------------ decorado automático
        /// <summary>Pone una pieza en una capa de forma que se vea en el punto p del juego cuando la cámara está centrada allí.</summary>
        static GameObject EnCapa(Nivel n, Catalogo.Pieza pieza, int capa, Vector2 p, float camY = 2f)
        {
            var c = Capa(n, capa); var lim = Marco(n);
            var cam = new Vector2(Mathf.Clamp(p.x, lim.xMin + 10f, Mathf.Max(lim.xMin + 10f, lim.xMax - 10f)), Mathf.Clamp(p.y + camY, lim.yMin + Camara.Alto * .5f, Mathf.Max(lim.yMin + Camara.Alto * .5f, lim.yMax - Camara.Alto * .5f)));
            var g = Poner(n, pieza, cam + (p - cam) / c.Factor, c);
            g.transform.localScale = Vector3.one;
            return g;
        }
        static Rect Marco(Nivel n) { n.terreno.CompressBounds(); var b = n.terreno.cellBounds; return new Rect(b.xMin, b.yMin, b.size.x, b.size.y); }

        public static void Decorar(Nivel n, int semilla)
        {
            foreach (var c in n.GetComponentsInChildren<CapaParallax>())
                foreach (var t in c.transform.Cast<Transform>().ToArray()) if (!t.name.StartsWith("Tutorial")) Undo.DestroyObjectImmediate(t.gameObject);
            var az = new System.Random(semilla); var m = n.LeerMapa(); var lim = Marco(n);
            GameObject Al(Catalogo.Grupo g, int capa, Vector2 p, float camY) { var l = Cat.piezas.Where(q => q.grupo == g).ToArray(); return EnCapa(n, l[az.Next(l.Length)], capa, p, camY); }
            // Se calcula con la cámara en su punto más desfavorable: al moverse, la pieza se esconde tras el bloque en vez de despegarse de él.
            float Caida(int x, int y) { int s = y; while (s > m.y0 && m[x, s - 1] != Celda.Muro) s--; return s - y + 2f; }

            // Pared lejana: cubre todo lo que la cámara puede llegar a ver.
            var lejos = Capa(n, 0); float f = lejos.Factor;
            float x0 = lim.xMin * f - 12f, x1 = lim.xMax * f + 12f, y0 = lim.yMin * f - 7f, y1 = lim.yMax * f + 7f;
            int k = 0;
            for (float y = y0 + 5.625f; y < y1 + 5.6f; y += 11.25f)
                for (float x = x0 + 10f; x < x1 + 10f; x += 20f, k++) Poner(n, Pieza($"Pared_{k % 3 + 1}"), new Vector3(x / f, y / f, 0f), lejos).transform.localScale = Vector3.one;

            // Maquinaria: en suelos y techos anchos, la media más tupida que la cercana.
            bool Hueco(int x, int y, int w, int h) { for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) if (m[x + i, y + j] == Celda.Muro || m[x + i, y + j] == Celda.Agarre) return false; return true; }
            bool Llano(int x, int y, int w) { for (int i = 0; i < w; i++) if (m[x + i, y] != Celda.Muro) return false; return true; }
            for (int capa = 1; capa <= 2; capa++)
                for (int y = m.y0 + 1; y < m.y0 + m.alto - 1; y++)
                    for (int x = m.x0 + 1; x < m.x0 + m.ancho - 6; x++)
                    {
                        if (Llano(x, y - 1, 5) && Hueco(x, y, 5, 5) && az.NextDouble() < (capa == 1 ? .75 : .5)) { Al(Catalogo.Grupo.FondoSuelo, capa, new Vector2(x + 2.5f, y - .3f), 4f); x += 5 + az.Next(4, 9) * capa; }
                        else if (Llano(x, y + 1, 5) && Hueco(x, y - 4, 5, 5) && az.NextDouble() < (capa == 1 ? .6 : .35)) { Al(Catalogo.Grupo.FondoTecho, capa, new Vector2(x + 2.5f, y + 1.5f), Caida(x + 2, y)); x += 5 + az.Next(4, 9) * capa; }
                    }

            // Plano de juego: plantas, lámparas y vigas.
            float ultimaLuz = -99f;
            for (int x = m.x0 + 1; x < m.x0 + m.ancho - 1; x++)
                for (int y = m.y0 + 1; y < m.y0 + m.alto - 1; y++)
                {
                    if (m[x, y] != Celda.Vacio) continue;
                    if (m[x, y + 1] == Celda.Muro && Hueco(x, y - 3, 1, 4))
                    {
                        if (x - ultimaLuz > 11f && Hueco(x - 1, y - 3, 3, 4)) { EnCapa(n, Pieza("Lampara_Techo"), 3, new Vector2(x + .5f, y + 1f)); ultimaLuz = x; }
                        else if (az.NextDouble() < .1) EnCapa(n, Pieza("Planta_Colgante"), 3, new Vector2(x + .5f, y + 1f));
                    }
                }
            // Primer plano: matas oscuras pegadas al borde inferior; pasan rápido y dan profundidad sin tapar el camino.
            for (float x = lim.xMin + 8f; x < lim.xMax - 6f; x += 14f + az.Next(0, 12))
            {
                int suelo = m.y0; while (suelo < m.y0 + m.alto - 1 && m[(int)x, suelo] != Celda.Vacio) suelo++;
                if (suelo - m.y0 >= 2) EnCapa(n, Pieza("Arbusto"), 4, new Vector2(x, suelo - 3.4f));
            }
        }

        // ------------------------------------------------------------ menús
        [MenuItem("UMA 2.5D/Reconstruir/3. Niveles de ejemplo y menú (desde los .txt)", priority = 102)]
        static void MenuTodos()
        {
            if (EditorUtility.DisplayDialog("Niveles de ejemplo", "Vuelve a crear las escenas de Claude/Escenas que tienen un .txt en Claude/Niveles. Se pierden los cambios hechos a mano en ellas.", "Crear de nuevo", "Cancelar")
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Todos();
        }
        /// <summary>Lo genera todo de una vez. Para la línea de comandos: -executeMethod Uma25.EditorTools.CreadorNiveles.DesdeCero</summary>
        public static void DesdeCero() { ConstructorAtlas.Construir(); ConstructorPiezas.Construir(); Todos(); }
        public static void Todos()
        {
            foreach (var r in Directory.GetFiles(Raiz + "Niveles", "*.txt").OrderBy(r => r, StringComparer.Ordinal)) DesdeTexto(r);
            var esc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConstructorInterfaz.Menu(ConstructorAtlas.Sprites(), ConstructorPiezas.Dato<ListaNiveles>("Niveles"));
            EditorSceneManager.SaveScene(esc, Escenas + Juego.Menu + ".unity");
        }

        [MenuItem("UMA 2.5D/Abrir el juego", priority = 0)]
        static void Abrir() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Escenas + Juego.Menu + ".unity"); }

        [MenuItem("UMA 2.5D/Crear ejecutable de Windows", priority = 50)]
        static void Compilar()
        {
            string ruta = EditorUtility.SaveFilePanel("Dónde guardar el juego", "", "UMA25.exe", "exe");
            if (ruta != "") Ejecutable(ruta);
        }
        /// <summary>Lista de escenas propia: no toca la del proyecto original.</summary>
        public static bool Ejecutable(string ruta)
        {
            var lista = ConstructorPiezas.Dato<ListaNiveles>("Niveles");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Escenas + Juego.Menu + ".unity" }.Concat(lista.niveles.Select(n => Escenas + n.escena + ".unity")).ToArray(),
                locationPathName = ruta, target = BuildTarget.StandaloneWindows64
            });
            Debug.Log($"Ejecutable: {r.summary.result}, {r.summary.totalSize / 1048576f:0.0} MB, {r.summary.totalTime.TotalSeconds:0} s");
            return r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
        }
    }
}
