using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Uma25
{
    /// <summary>
    /// Da grosor a los bloques: genera los lados que ve una cámara en perspectiva. Todo el Tilemap es una sola malla y una sola llamada de dibujo.
    /// Sin Tilemap, hace una caja del tamaño indicado (plataformas, pistones).
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class Relieve : MonoBehaviour
    {
        /// <summary>UMA está en z = 0: los bloques salen un poco hacia delante y el resto hacia el fondo.</summary>
        public const float Frente = -.4f, Fondo = 1.6f;
        public Tilemap mapa;
        public Vector2 caja = new Vector2(3f, 1f);
        [Tooltip("La sombra hacia el fondo ya va pintada en estas texturas")] public Sprite arriba;
        public Sprite lateral, abajo;
        public string capa = "Playground";
        public int orden = -10;

        Mesh malla;
        public bool Visible { set => GetComponent<MeshRenderer>().enabled = value; }

        static readonly List<Vector3> v = new List<Vector3>();
        static readonly List<Vector2> uv = new List<Vector2>();
        static readonly List<int> tri = new List<int>();

        void OnEnable()
        {
            var r = GetComponent<MeshRenderer>();
            r.sortingLayerName = capa; r.sortingOrder = orden;
            Generar();
#if UNITY_EDITOR
            Tilemap.tilemapTileChanged += Cambio;
#endif
        }
        void OnDisable()
        {
#if UNITY_EDITOR
            Tilemap.tilemapTileChanged -= Cambio;
#endif
            if (malla) { if (Application.isPlaying) Destroy(malla); else DestroyImmediate(malla); }
        }
#if UNITY_EDITOR
        bool pendiente;
        void Cambio(Tilemap t, Tilemap.SyncTile[] _)
        {
            if (t != mapa || pendiente) return;
            pendiente = true;
            UnityEditor.EditorApplication.delayCall += () => { pendiente = false; if (this) Generar(); };
        }
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this && isActiveAndEnabled) Generar(); };
#endif

        public void Generar()
        {
            if (!arriba) return;
            v.Clear(); uv.Clear(); tri.Clear();
            if (mapa)
            {
                mapa.CompressBounds();
                var c = mapa.cellBounds;
                foreach (var p in c.allPositionsWithin)
                {
                    if (!mapa.HasTile(p)) continue;
                    var o = new Vector2(p.x, p.y);
                    if (p.y + 1 < c.yMax && !mapa.HasTile(p + Vector3Int.up)) Cara(o + Vector2.up, Vector2.right, Vector3.up, arriba);
                    if (p.y > c.yMin && !mapa.HasTile(p + Vector3Int.down)) Cara(o, Vector2.right, Vector3.down, abajo);
                    if (p.x > c.xMin && !mapa.HasTile(p + Vector3Int.left)) Cara(o, Vector2.up, Vector3.left, lateral);
                    if (p.x + 1 < c.xMax && !mapa.HasTile(p + Vector3Int.right)) Cara(o + Vector2.right, Vector2.up, Vector3.right, lateral);
                }
            }
            else
            {
                var o = -caja * .5f;
                Cara(o + Vector2.up * caja.y, Vector2.right * caja.x, Vector3.up, arriba);
                Cara(o, Vector2.right * caja.x, Vector3.down, abajo);
                Cara(o, Vector2.up * caja.y, Vector3.left, lateral);
                Cara(o + Vector2.right * caja.x, Vector2.up * caja.y, Vector3.right, lateral);
            }

            if (!malla) malla = new Mesh { name = "Relieve", hideFlags = HideFlags.HideAndDontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            malla.Clear();
            malla.SetVertices(v); malla.SetUVs(0, uv); malla.SetTriangles(tri, 0);
            GetComponent<MeshFilter>().sharedMesh = malla;
        }

        void Cara(Vector2 o, Vector2 largo, Vector3 normal, Sprite s)
        {
            int i = v.Count;
            Rect r = s.textureRect;
            Vector2 px = s.texture.texelSize, a = r.min * px, b = r.max * px;
            Vector3 p = o, l = largo;
            v.Add(p + Vector3.forward * Frente); v.Add(p + Vector3.forward * Fondo);
            v.Add(p + l + Vector3.forward * Fondo); v.Add(p + l + Vector3.forward * Frente);
            uv.Add(new Vector2(a.x, b.y)); uv.Add(new Vector2(a.x, a.y)); uv.Add(new Vector2(b.x, a.y)); uv.Add(new Vector2(b.x, b.y));
            bool directa = Vector3.Dot(Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]), normal) > 0f;
            if (directa) { tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3); }
            else { tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i); tri.Add(i + 3); tri.Add(i + 2); }
        }
    }
}
