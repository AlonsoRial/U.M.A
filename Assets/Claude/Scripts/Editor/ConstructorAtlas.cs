using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Uma25.EditorTools
{
    /// <summary>
    /// Junta los PNG originales en tres atlas: Juego (con mapa de normales), Fondo e Interfaz.
    /// Lee los archivos a tamaño completo: Unity importa las hojas de más de 2048 px encogidas y salen borrosas.
    /// </summary>
    public static class ConstructorAtlas
    {
        public const string Raiz = "Assets/Claude/", Arte = Raiz + "Arte/";
        const string G = "Assets/GameAssets(Art)/", U = G + "UMA/", H = "Assets/Prefabs/Hazards & CheckPoint/Hazards con Tiempo/";
        const string Tiles = G + "TilesSet/Tileset UMA_diffusemap.png", TilesN = G + "TilesSet/UMA_Tiles_normalmap.png";

        sealed class Lienzo
        {
            public int w, h; public Color32[] p;
            public Lienzo(int w, int h) { this.w = w; this.h = h; p = new Color32[w * h]; }
            /// <summary>y = 0 es la fila de arriba, como en el PNG.</summary>
            public Color32 this[int x, int y] { get => p[(h - 1 - y) * w + x]; set => p[(h - 1 - y) * w + x] = value; }
            public Lienzo Recorte(int x, int y, int ancho, int alto)
            {
                var r = new Lienzo(ancho, alto);
                for (int j = 0; j < alto; j++) for (int i = 0; i < ancho; i++) if (x + i < w && y + j < h) r[i, j] = this[x + i, y + j];
                return r;
            }
            public void Encima(Lienzo o) { for (int i = 0; i < p.Length; i++) if (o.p[i].a > 127) p[i] = o.p[i]; }
        }

        sealed class Cuadro { public string nombre; public Lienzo color, normal; public Vector2 ancla; public Vector4 borde; public int px, py; }

        static readonly Dictionary<string, Lienzo> cache = new Dictionary<string, Lienzo>();
        static Lienzo Abrir(string ruta)
        {
            if (cache.TryGetValue(ruta, out var l)) return l;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(ruta));
            l = new Lienzo(t.width, t.height) { p = t.GetPixels32() };
            UnityEngine.Object.DestroyImmediate(t);
            return cache[ruta] = l;
        }
        static string Buscar(string carpeta, string patron) => Directory.GetFiles(carpeta, patron, SearchOption.AllDirectories)[0].Replace('\\', '/');

        [MenuItem("UMA 2.5D/Reconstruir/1. Atlas de sprites", priority = 100)]
        public static void Construir()
        {
            cache.Clear();
            Directory.CreateDirectory(Arte);
            Guardar("Juego", CuadrosJuego(), 2048, true);
            Guardar("Fondo", CuadrosFondo(), 4096, false);
            Guardar("Interfaz", CuadrosInterfaz(), 1024, false);
            cache.Clear();
            AssetDatabase.Refresh();
        }

        // ---------------------------------------------------------------- Qué entra en cada atlas

        /// <summary>Corta una hoja en cuadros. El ancla va en píxeles desde arriba a la izquierda de cada cuadro.</summary>
        static void Hoja(List<Cuadro> l, string nombre, string ruta, int w, int h, int desde, int n, float ax, float ay, string normal = null, bool recorta = true)
        {
            var img = Abrir(ruta); var nor = normal != null ? Abrir(normal) : null;
            int cols = img.w / w;
            for (int i = 0; i < n; i++)
            {
                int k = desde + i, x = k % cols * w, y = k / cols * h;
                Pieza(l, n == 1 ? nombre : $"{nombre}_{i}", img.Recorte(x, y, w, h), nor?.Recorte(x, y, w, h), new Vector2(ax, ay), recorta);
            }
        }
        static void Pieza(List<Cuadro> l, string nombre, Lienzo c, Lienzo n, Vector2 ancla, bool recorta = true, Vector4 borde = default)
        {
            int x1 = 0, y1 = 0, x2 = c.w - 1, y2 = c.h - 1;
            if (recorta)
            {
                x1 = c.w; y1 = c.h; x2 = y2 = -1;
                for (int y = 0; y < c.h; y++) for (int x = 0; x < c.w; x++)
                    if (c[x, y].a > 0) { x1 = Math.Min(x1, x); x2 = Math.Max(x2, x); y1 = Math.Min(y1, y); y2 = Math.Max(y2, y); }
                if (x2 < 0) { x1 = y1 = x2 = y2 = 0; }
            }
            int w = x2 - x1 + 1, h = y2 - y1 + 1;
            l.Add(new Cuadro { nombre = nombre, color = c.Recorte(x1, y1, w, h), normal = n?.Recorte(x1, y1, w, h), borde = borde, ancla = new Vector2((ancla.x - x1) / w, 1f - (ancla.y - y1) / h) });
        }

        static List<Cuadro> CuadrosJuego()
        {
            var l = new List<Cuadro>();
            // UMA: el ancla son los pies, medida por cuadro de referencia de cada hoja.
            Hoja(l, "uma_quieto", U + "UMA_idle/UMA_idel_diffisemap.png", 48, 64, 0, 40, 24, 64, U + "UMA_idle/UMA_idel_normalmap.png");
            Hoja(l, "uma_correr", U + "UMA_Run2/Correr Uma 64x64px 8fr-Sheet.png", 64, 64, 0, 8, 45, 64);
            Hoja(l, "uma_salto", U + "UMA_Salto/UMA Salto.png", 64, 128, 7, 5, 34, 78);
            Hoja(l, "uma_doble", U + "UMA_DobleSalto/UMA Salto Doble(64x160px_12fr).png", 64, 160, 5, 6, 34, 65);
            Hoja(l, "uma_dash", U + "UMA_Dash/UMA Dash.png", 180, 64, 3, 6, 157, 64);
            Hoja(l, "uma_muro", U + "UMA_Muro/UMA Agarrarse.png", 64, 128, 0, 1, 43, 76);
            Hoja(l, "uma_muerte", U + "UMA_Death/Muerte generica UMA (220x220px_13fr).png", 220, 220, 1, 12, 109, 140);
            Hoja(l, "uma_renacer", U + "UMA_Respawn/Uma_Respawn-Sheet (140x140_10fr).png", 140, 140, 4, 6, 113, 128);
            Hoja(l, "punto_renacer", U + "UMA_Respawn/Pila_Cadaveres-Sheet (140x140_10fr).png", 140, 140, 0, 10, 83, 126);
            Hoja(l, "punto", U + "UMA_Checkpoint/Checkpoint-Sheet(96x40px_10fr).png", 96, 40, 0, 10, 53, 38);
            Hoja(l, "ascensor", U + "Ascensor 2/Ascensor-Sheet(140x200px_40fr).png", 140, 200, 0, 40, 70, 165);
            // Ascensor vacío: un cuadro cualquiera borrando a UMA del hueco.
            var vacio = Abrir(U + "Ascensor 2/Ascensor-Sheet(140x200px_40fr).png").Recorte(12 * 140, 0, 140, 200);
            for (int y = 90; y < 164; y++) for (int x = 35; x < 103; x++) vacio[x, y] = default;
            Pieza(l, "ascensor_vacio", vacio, null, new Vector2(70, 165));
            // Peligros
            Hoja(l, "pincho", H + "hz_pinchos/hz_pinchos idel3-Sheet(32x32_40fr).png", 32, 32, 0, 40, 16, 16, null, false);
            Hoja(l, "piston", H + "hz_pistones/hz_Piston_Grande_Prepara(96x96_14fr)_diffuse.png", 96, 320, 0, 14, 48, 296, H + "hz_pistones/hz_Piston_Grande_Prepara(96x96_14fr)_normalmap.png");
            foreach (var c in l.Where(c => c.nombre.StartsWith("piston")).ToArray()) SoloCabeza(l, c);
            Hoja(l, "sierra", H + "hz_sierra/Sierras spritesheet(64x64_14fr).png", 64, 64, 0, 14, 32, 32);
            Hoja(l, "torreta", Buscar(H + "hz_torreta", "hz_Torreta*.png"), 64, 90, 0, 8, 32, 43);
            Hoja(l, "torreta_base", H + "hz_torreta/hz_Base torreta (32x32).png", 32, 32, 0, 1, 16, 16);
            Hoja(l, "bala", H + "hz_torreta/Tornillo Caliente-Sheet (16x16_8fr).png", 16, 16, 0, 8, 8, 8);
            Hoja(l, "tornillo", H + "hz_torreta/Tornillo-Sheet(16x16_8fr).png", 16, 16, 0, 8, 8, 8);
            // La tubería ocupa las 22 filas de abajo; las de arriba son chispas.
            Hoja(l, "tuberia", Buscar(H, "Tuberia*.png"), 32, 32, 0, 33, 16, 10, null, false);
            Hoja(l, "plataforma", "Assets/Prefabs/PlataformaMovimiento/pk_plataform_tile_diffuse.png", 32, 32, 0, 1, 16, 16, "Assets/Prefabs/PlataformaMovimiento/pk_plataform_tile_normal.png", false);
            Hoja(l, "bloque_rojo", "Assets/Prefabs/Switch/pk_redplattaform_tile.png", 32, 32, 0, 1, 16, 16, null, false);
            Hoja(l, "bloque_azul", "Assets/Prefabs/Switch/pk_blueplattaform_tile.png", 32, 32, 0, 1, 16, 16, null, false);
            Hoja(l, "bichejo_quieto", Buscar("Assets/Prefabs/LIttle_UMA/Sprites", "12*.png"), 48, 64, 0, 12, 24, 64);
            Hoja(l, "bichejo_correr", "Assets/Prefabs/LIttle_UMA/Sprites/Correr Bichejo-Sheet 48x64.png", 46, 55, 0, 8, 24, 55);
            // Decorado cercano, sacado del tileset
            Trozo(l, "planta_colgante", 408, 318, 48, 68, 24, 2);
            Trozo(l, "hierba", 504, 318, 48, 34, 24, 2);
            Trozo(l, "arbusto", 270, 302, 100, 98, 50, 50);
            Trozo(l, "viga", 416, 128, 32, 32, 16, 16, false);
            Trozo(l, "lampara_techo", 320, 96, 32, 10, 16, 0);
            Trozo(l, "lampara_muro", 480, 128, 32, 32, 16, 16);
            // Casillas
            Autotiles(l);
            Lados(l, "lado_muro", Abrir(Tiles).Recorte(6 * 32, 6 * 32, 32, 20));
            Lados(l, "lado_rojo", Abrir("Assets/Prefabs/Switch/pk_redplattaform_tile.png"));
            Lados(l, "lado_azul", Abrir("Assets/Prefabs/Switch/pk_blueplattaform_tile.png"));
            Lados(l, "lado_plataforma", Abrir("Assets/Prefabs/PlataformaMovimiento/pk_plataform_tile_diffuse.png"));
            // Punto suave para el polvo
            var polvo = new Lienzo(4, 4); for (int i = 0; i < 16; i++) polvo.p[i] = Color.white;
            Pieza(l, "polvo", polvo, null, new Vector2(2, 2), false);
            return l;
        }

        /// <summary>El pistón mide 320 px casi todos iguales: se guarda la columna una vez y 14 cabezas.</summary>
        static void SoloCabeza(List<Cuadro> l, Cuadro c)
        {
            if (c.nombre == "piston_0")
                l.Add(new Cuadro { nombre = "piston_columna", color = c.color.Recorte(0, 0, 96, 32), normal = c.normal.Recorte(0, 0, 96, 32), ancla = new Vector2(.5f, 0f) });
            c.nombre = c.nombre.Replace("piston_", "piston_cabeza_");
            c.color = c.color.Recorte(0, 272, 96, 48); c.normal = c.normal.Recorte(0, 272, 96, 48);
            c.ancla = new Vector2(.5f, .5f);
        }
        static void Trozo(List<Cuadro> l, string nombre, int x, int y, int w, int h, float ax, float ay, bool recorta = true) =>
            Pieza(l, nombre, Abrir(Tiles).Recorte(x, y, w, h), Abrir(TilesN).Recorte(x, y, w, h), new Vector2(ax, ay), recorta);

        static List<Cuadro> CuadrosFondo()
        {
            var l = new List<Cuadro>();
            foreach (var ruta in Directory.GetFiles(G + "Backgrounds/BG1", "Bg_Animado_*.png").OrderBy(r => r, StringComparer.Ordinal))
            {
                var img = Abrir(ruta);
                string nombre = Path.GetFileNameWithoutExtension(ruta).Replace("Bg_Animado_", "maquina_").Replace("-Sheet", "").ToLowerInvariant();
                Hoja(l, nombre, ruta, img.w / 12, img.h, 0, 12, img.w / 24f, nombre.Contains("arriba") ? 0 : img.h);
            }
            for (int i = 0; i < 3; i++) Hoja(l, $"pared_{i}", G + "Backgrounds/BG2/BG_Tileable_sheet.png", 640, 360, i, 1, 320, 180, null, false);
            // "Movimiento" se omite: su hoja es una copia exacta de la de Dash.
            foreach (var t in new[] { "Agarrarse", "Dash", "Salto", "Switch" })
                Hoja(l, "tutorial_" + t.ToLowerInvariant(), G + $"Backgrounds/Tutoriales/sprites/Tutorial_{t}-Sheet.png", 182, 152, 0, 18, 91, 152);
            return l;
        }

        static List<Cuadro> CuadrosInterfaz()
        {
            var l = new List<Cuadro>();
            void Una(string n, string r, bool rec = true, Vector4 b = default) { var i = Abrir(r); Pieza(l, n, i, null, new Vector2(i.w * .5f, i.h * .5f), rec, b); }
            Una("ilustracion", G + "Inicio/Titulo UMA_ILUSTRACION.png", false);
            Una("titulo", G + "Inicio/U.M.A._Titulo_suelto.png");
            Una("panel", G + "Menus/Fondo_menu.png", false, new Vector4(28, 40, 28, 40));
            Una("boton", G + "Menus/Boton(400x70).png", true, new Vector4(24, 14, 24, 24));
            Una("icono_tornillo", H + "hz_torreta/Tornillo-Sheet(16x16_8fr).png");
            l[l.Count - 1] = Recorta16(l[l.Count - 1]);
            var blanco = new Lienzo(4, 4); for (int i = 0; i < 16; i++) blanco.p[i] = Color.white;
            Pieza(l, "blanco", blanco, null, new Vector2(2, 2), false);
            return l;
        }
        static Cuadro Recorta16(Cuadro c)
        {
            var img = Abrir(H + "hz_torreta/Tornillo-Sheet(16x16_8fr).png").Recorte(0, 0, 16, 16);
            return new Cuadro { nombre = c.nombre, color = img, ancla = new Vector2(.5f, .5f) };
        }

        // ---------------------------------------------------------------- Casillas compuestas

        /// <summary>
        /// El tileset trae un marco 3x3 y esquinas sueltas. De ahí salen las 47 combinaciones de vecinos,
        /// con y sin franjas de agarre, incluidas las que nadie había dibujado (plataformas y columnas de 1 casilla).
        /// </summary>
        static void Autotiles(List<Cuadro> l)
        {
            var hojas = new[] { Abrir(Tiles), Abrir(TilesN) };
            var centro = new Vector2(16, 16);
            for (int agarre = 0; agarre < 2; agarre++)
                for (int lados = 0; lados < 16; lados++)
                    for (int rinc = 0; rinc < 16; rinc++)
                    {
                        bool i = (lados & 1) != 0, r = (lados & 2) != 0, u = (lados & 4) != 0, d = (lados & 8) != 0;
                        if (((rinc & 1) != 0 && !(i && u)) || ((rinc & 2) != 0 && !(r && u)) || ((rinc & 4) != 0 && !(i && d)) || ((rinc & 8) != 0 && !(r && d))) continue;
                        var sal = new Lienzo[2];
                        for (int k = 0; k < 2; k++)
                        {
                            var h = hojas[k]; var t = sal[k] = new Lienzo(32, 32);
                            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                            {
                                int c = !i && !r ? (x < 16 ? 0 : 2) : !i ? 0 : !r ? 2 : 1;
                                int f = !u && !d ? (y < 16 ? 0 : 2) : !u ? 0 : !d ? 2 : 1;
                                t[x, y] = h[(5 + c) * 32 + x, (6 + f) * 32 + y];
                            }
                            if ((rinc & 1) != 0) t.Encima(h.Recorte(13 * 32, 7 * 32, 32, 32));
                            if ((rinc & 2) != 0) t.Encima(h.Recorte(14 * 32, 7 * 32, 32, 32));
                            if ((rinc & 4) != 0) t.Encima(h.Recorte(13 * 32, 8 * 32, 32, 32));
                            if ((rinc & 8) != 0) t.Encima(h.Recorte(14 * 32, 8 * 32, 32, 32));
                            if (agarre == 1 && !i) t.Encima(h.Recorte(9 * 32, 4 * 32, 32, 32));
                            if (agarre == 1 && !r) t.Encima(h.Recorte(11 * 32, 4 * 32, 32, 32));
                        }
                        Pieza(l, $"{(agarre == 1 ? "agarre" : "muro")}_{lados}_{rinc}", sal[0], sal[1], centro, false);
                    }
            int n = 0;
            foreach (var (c, f) in new[] { (6, 7), (1, 7), (2, 7), (3, 7), (3, 8), (1, 6) })
                Pieza(l, $"relleno_{n++}", hojas[0].Recorte(c * 32, f * 32, 32, 32), hojas[1].Recorte(c * 32, f * 32, 32, 32), centro, false);
        }

        /// <summary>Texturas de los lados en relieve, con la sombra hacia el fondo ya pintada (arriba = delante).</summary>
        static void Lados(List<Cuadro> l, string nombre, Lienzo muestra)
        {
            foreach (var (suf, luz) in new[] { ("arriba", .95f), ("lateral", .62f), ("abajo", .4f) })
            {
                var t = new Lienzo(32, 32);
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    float f = luz * Mathf.Lerp(1f, .22f, y / 31f);
                    Color c = muestra[x * muestra.w / 32, y * muestra.h / 32];
                    c.r *= f; c.g *= f; c.b *= f; c.a = 1f;
                    t[x, y] = c;
                }
                Pieza(l, $"{nombre}_{suf}", t, null, new Vector2(16, 16), false);
            }
        }

        // ---------------------------------------------------------------- Empaquetar e importar

        static void Guardar(string nombre, List<Cuadro> cuadros, int ancho, bool normales)
        {
            // Los cuadros repetidos comparten sitio.
            var unicos = new Dictionary<Hash128, Cuadro>();
            foreach (var c in cuadros)
            {
                var h = Hash128.Compute(c.color.p); h.Append(c.color.w); if (c.normal != null) h.Append(c.normal.p);
                if (unicos.TryGetValue(h, out var o)) { c.color = o.color; continue; }
                unicos[h] = c;
            }
            const int sep = 2;
            int x = sep, y = sep, fila = 0;
            foreach (var c in unicos.Values.OrderByDescending(c => c.color.h).ThenByDescending(c => c.color.w))
            {
                if (x + c.color.w + sep > ancho) { x = sep; y += fila + sep * 2; fila = 0; }
                c.px = x; c.py = y; x += c.color.w + sep * 2; fila = Math.Max(fila, c.color.h);
            }
            int alto = Mathf.NextPowerOfTwo(y + fila + sep);
            if (alto > 8192) throw new Exception($"El atlas {nombre} no cabe: {alto} px");
            var sitio = unicos.Values.ToDictionary(c => c.color, c => new Vector2Int(c.px, c.py));

            var a = new Lienzo(ancho, alto); var b = normales ? new Lienzo(ancho, alto) : null;
            if (b != null) for (int i = 0; i < b.p.Length; i++) b.p[i] = new Color32(128, 128, 255, 255);
            foreach (var c in unicos.Values)
                for (int j = -1; j <= c.color.h; j++) for (int i = -1; i <= c.color.w; i++) // 1 px de borde repetido: sin rayas entre casillas
                {
                    int sx = Mathf.Clamp(i, 0, c.color.w - 1), sy = Mathf.Clamp(j, 0, c.color.h - 1);
                    a[c.px + i, c.py + j] = c.color[sx, sy];
                    if (b != null && c.normal != null && c.normal[sx, sy].a > 0) b[c.px + i, c.py + j] = c.normal[sx, sy];
                }

            string rutaN = Arte + nombre + "_normales.png", ruta = Arte + nombre + ".png";
            if (b != null)
            {
                Escribir(b, rutaN);
                AssetDatabase.ImportAsset(rutaN);
                var ti = (TextureImporter)AssetImporter.GetAtPath(rutaN);
                ti.textureType = TextureImporterType.NormalMap; Comun(ti, TextureImporterFormat.BC5);
                ti.SaveAndReimport();
            }
            Escribir(a, ruta);
            AssetDatabase.ImportAsset(ruta);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 32; imp.alphaIsTransparency = true;
            Comun(imp, TextureImporterFormat.BC7);
            var ajustes = new TextureImporterSettings(); imp.ReadTextureSettings(ajustes);
            ajustes.spriteMeshType = SpriteMeshType.FullRect; ajustes.spriteGenerateFallbackPhysicsShape = false;
            imp.SetTextureSettings(ajustes);
            if (b != null) imp.secondarySpriteTextures = new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaN) } };

            var fab = new SpriteDataProviderFactories(); fab.Init();
            var datos = fab.GetSpriteEditorDataProviderFromObject(imp); datos.InitSpriteEditorDataProvider();
            var rects = cuadros.Select(c =>
            {
                var s = sitio[c.color];
                return new SpriteRect
                {
                    name = c.nombre, alignment = SpriteAlignment.Custom, pivot = c.ancla, border = c.borde,
                    rect = new Rect(s.x, alto - s.y - c.color.h, c.color.w, c.color.h),
                    spriteID = new GUID(Hash128.Compute(nombre + "/" + c.nombre).ToString()) // mismo id al reconstruir: no se rompen referencias
                };
            }).ToArray();
            datos.SetSpriteRects(rects);
            datos.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            datos.Apply();
            imp.SaveAndReimport();
            Debug.Log($"Atlas {nombre}: {cuadros.Count} sprites, {unicos.Count} únicos, {ancho}x{alto}");
        }
        static void Comun(TextureImporter t, TextureImporterFormat f)
        {
            t.filterMode = FilterMode.Point; t.mipmapEnabled = false; t.maxTextureSize = 8192; t.wrapMode = TextureWrapMode.Clamp;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 8192, format = f });
        }
        static void Escribir(Lienzo l, string ruta)
        {
            var t = new Texture2D(l.w, l.h, TextureFormat.RGBA32, false);
            t.SetPixels32(l.p);
            File.WriteAllBytes(ruta, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
        }

        public static Dictionary<string, Sprite> Sprites()
        {
            var d = new Dictionary<string, Sprite>();
            foreach (var n in new[] { "Juego", "Fondo", "Interfaz" })
                foreach (var s in AssetDatabase.LoadAllAssetsAtPath(Arte + n + ".png").OfType<Sprite>()) d[s.name] = s;
            return d;
        }
    }
}
