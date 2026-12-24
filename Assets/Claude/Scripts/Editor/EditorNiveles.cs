using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uma25.EditorTools
{
    /// <summary>Ventana para construir niveles: eliges una pieza del catálogo y la pones en la escena, cada decorado en su capa de profundidad.</summary>
    public sealed class EditorNiveles : EditorWindow
    {
        [MenuItem("UMA 2.5D/Editor de niveles", priority = 1)]
        static void Abrir() => GetWindow<EditorNiveles>("Niveles UMA");

        Catalogo cat; Nivel nivel; Vector2 rollo;
        Catalogo.Grupo grupo; int pieza = -1, capa = 2, semilla = 1; bool borrar, voltear; string nombre = "Mi_Nivel", informe;

        void OnEnable() { cat = Catalogo.Cargar(); SceneView.duringSceneGui += EnEscena; }
        void OnDisable() => SceneView.duringSceneGui -= EnEscena;
        void OnHierarchyChange() { nivel = null; Repaint(); }
        static bool EsDecorado(Catalogo.Grupo g) => g > Catalogo.Grupo.Mecanicas;

        void OnGUI()
        {
            if (!cat) { EditorGUILayout.HelpBox("Falta el catálogo. Usa UMA 2.5D > Reconstruir > 1 y 2.", MessageType.Warning); return; }
            using (new EditorGUILayout.HorizontalScope())
            {
                nombre = EditorGUILayout.TextField(nombre);
                if (GUILayout.Button("Nivel nuevo", GUILayout.Width(100))) Nuevo();
            }
            if (!nivel) nivel = FindAnyObjectByType<Nivel>();
            if (!nivel) { EditorGUILayout.HelpBox("Abre una escena de nivel o crea una nueva.", MessageType.Info); return; }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Ver como en el juego")) VistaJuego();
                if (GUILayout.Button("Comprobar")) { bool bien = Validador.Comprobar(nivel, out informe, out _); informe = (bien ? "Correcto. " : "Revisar. ") + informe; }
                if (GUILayout.Button("Jugar")) EditorApplication.EnterPlaymode();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                semilla = EditorGUILayout.IntField("Variante del fondo", semilla);
                if (GUILayout.Button("Decorar solo", GUILayout.Width(100)) && EditorUtility.DisplayDialog("Decorar solo", "Quita el decorado actual de las 5 capas (los tutoriales se quedan) y pone uno nuevo. Se puede deshacer con Ctrl+Z.", "Decorar", "Cancelar"))
                    { Undo.RegisterFullObjectHierarchyUndo(nivel.gameObject, "Decorar"); CreadorNiveles.Decorar(nivel, semilla); CreadorNiveles.Registrar(nivel.gameObject); foreach (var c in nivel.GetComponentsInChildren<CapaParallax>()) foreach (Transform t in c.transform) Undo.RegisterCreatedObjectUndo(t.gameObject, "Decorar"); Marcar(); }
            }
            nivel.bateria = Mathf.Max(5f, EditorGUILayout.FloatField("Batería (segundos)", nivel.bateria));
            if (GUI.changed) Marcar();
            string esc = nivel.gameObject.scene.name;
            if (nivel.niveles.Indice(esc) < 0 && GUILayout.Button("Añadir este nivel al menú del juego"))
            {
                if (Validador.Comprobar(nivel, out informe, out var sol)) { CreadorNiveles.Apuntar(esc, esc.Replace('_', ' '), Mathf.Ceil(sol.segundos * 1.5f), Mathf.Ceil(sol.segundos * 2.2f)); informe = "Correcto. Añadido al menú. " + informe; }
                else informe = "Revisar. No lo añado hasta que se pueda terminar. " + informe;
            }
            if (!string.IsNullOrEmpty(informe)) EditorGUILayout.HelpBox(informe, informe.StartsWith("Correcto") ? MessageType.Info : MessageType.Warning);

            EditorGUILayout.Space();
            var g = (Catalogo.Grupo)EditorGUILayout.EnumPopup("Grupo", grupo);
            if (g != grupo) { grupo = g; pieza = -1; capa = g switch { Catalogo.Grupo.FondoPared => 0, Catalogo.Grupo.Vegetacion or Catalogo.Grupo.Luces => 3, _ => 2 }; }
            if (EsDecorado(grupo)) capa = EditorGUILayout.Popup("Capa de profundidad", capa, nivel.GetComponentsInChildren<CapaParallax>().OrderByDescending(c => c.profundidad).Select(c => $"{c.name}  (se mueve al {c.Factor * 100f:0} %)").ToArray());
            else borrar = EditorGUILayout.Toggle("Goma (o Mayús)", borrar);
            if (grupo != Catalogo.Grupo.Terreno) voltear = EditorGUILayout.Toggle("Voltear", voltear);

            rollo = EditorGUILayout.BeginScrollView(rollo);
            int cols = Mathf.Max(1, (int)(position.width / 92f)), n = 0;
            for (int i = 0; i < cat.piezas.Length; i++)
            {
                var p = cat.piezas[i]; if (p.grupo != grupo) continue;
                if (n % cols == 0) { if (n > 0) GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                n++;
                var img = AssetPreview.GetAssetPreview(Muestra(p));
                if (GUILayout.Toggle(pieza == i, new GUIContent(p.nombre.Replace('_', ' '), img, p.uso), Boton, GUILayout.Width(86), GUILayout.Height(92))) pieza = i; else if (pieza == i) pieza = -1;
            }
            if (n > 0) GUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.HelpBox(pieza >= 0 ? cat.piezas[pieza].uso + "\nClic para poner. Esc para soltar la pieza." : "Elige una pieza y haz clic en la escena.", MessageType.None);
        }
        static GUIStyle boton;
        static GUIStyle Boton => boton ??= new GUIStyle(GUI.skin.button) { imagePosition = ImagePosition.ImageAbove, fontSize = 9, wordWrap = true };
        static UnityEngine.Object Muestra(Catalogo.Pieza p) => p.tile is AutoTile a ? a.unico : p.tile is PinchoTile q ? q.cuadros[0] : p.prefab.GetComponentInChildren<SpriteRenderer>().sprite;

        void Nuevo()
        {
            string limpio = string.Concat(nombre.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-'));
            if (limpio == "" || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ConstructorAtlas.Raiz + "Escenas/" + limpio + ".unity")) { EditorUtility.DisplayDialog("Nivel nuevo", $"Ya hay un nivel llamado {limpio}. Escribe otro nombre.", "Vale"); return; }
            nivel = CreadorNiveles.NuevoVacio(limpio); informe = null; VistaJuego();
        }
        /// <summary>Misma apertura y distancia que la cámara del juego: el parallax se ve al desplazarse.</summary>
        void VistaJuego()
        {
            var v = SceneView.lastActiveSceneView; if (!v) return;
            v.in2DMode = false; v.orthographic = false; v.cameraSettings.fieldOfView = 30f; v.sceneLighting = true;
            v.LookAt(nivel.heroe.transform.position + Vector3.up * 2f, Quaternion.identity, Camara.Distancia * Mathf.Sin(15f * Mathf.Deg2Rad), false, true);
        }
        void Marcar() { PrefabUtility.RecordPrefabInstancePropertyModifications(nivel); EditorSceneManager.MarkSceneDirty(nivel.gameObject.scene); }

        void EnEscena(SceneView v)
        {
            if (pieza < 0 || !nivel || !cat || Application.isPlaying) return;
            var e = Event.current; var p = cat.piezas[pieza];
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { pieza = -1; e.Use(); Repaint(); return; }
            var c = EsDecorado(p.grupo) ? CreadorNiveles.Capa(nivel, capa) : null;
            // Corte del rayo del ratón con el plano de la capa: sirve igual en 2D y en perspectiva.
            float z = c ? c.profundidad : 0f;
            var rayo = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (Mathf.Abs(rayo.direction.z) < 1e-4f) return;
            Vector3 q = rayo.origin + rayo.direction * ((z - rayo.origin.z) / rayo.direction.z);
            var celda = new Vector3Int(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y), 0);
            bool goma = borrar || e.shift;

            var ap = p.prefab ? p.prefab.GetComponent<Maquina>() : null;
            Vector3 pos = c ? q : new Vector3(celda.x + (p.medidas.x % 2f == 0f && ap is not Sierra ? 0f : .5f), celda.y + (ap is Punto || ap is Ascensor || ap is Bichejo ? 0f : ap is Piston ? .75f : .5f), 0f);
            Handles.color = goma && !c ? Color.red : Color.cyan;
            if (p.tile) Handles.DrawWireCube(celda + new Vector3(.5f, .5f, 0f), new Vector3(1, 1, 0));
            else Handles.DrawWireCube(pos, (Vector3)p.medidas / (c ? c.Factor : 1f));
            v.Repaint();

            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(id);
            if (e.button != 0 || e.alt || (e.type != EventType.MouseDown && !(e.type == EventType.MouseDrag && p.tile))) return;
            if (p.tile)
            {
                foreach (var t in new[] { nivel.terreno, nivel.rojo, nivel.azul, nivel.peligros }) Undo.RegisterCompleteObjectUndo(t, "Pintar casillas");
                CreadorNiveles.Pintar(nivel, celda, goma ? null : p.tile);
            }
            else if (goma && !c)
            {
                var cerca = nivel.GetComponentsInChildren<Maquina>().Where(m => Vector2.Distance(m.transform.position, q) < 1.5f).OrderBy(m => Vector2.Distance(m.transform.position, q)).FirstOrDefault();
                if (cerca) Undo.DestroyObjectImmediate(cerca.gameObject);
            }
            else
            {
                var g = CreadorNiveles.Poner(nivel, p, pos, c);
                if (c) g.transform.localScale = Vector3.one;
                if (voltear) foreach (var r in g.GetComponentsInChildren<SpriteRenderer>()) r.flipX = true;
                CreadorNiveles.Registrar(g); Undo.RegisterCreatedObjectUndo(g, "Poner " + p.nombre); Selection.activeGameObject = g;
            }
            Marcar(); e.Use();
        }
    }
}
