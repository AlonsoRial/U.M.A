using UnityEngine;
using UnityEngine.Tilemaps;

namespace Uma25
{
    /// <summary>Casilla sólida que elige sola su dibujo según las vecinas (bordes, esquinas, rincones) y oscurece el interior.</summary>
    [CreateAssetMenu(menuName = "UMA 2.5D/Auto tile")]
    public sealed class AutoTile : TileBase
    {
        public Celda tipo = Celda.Muro;
        [Tooltip("Vista previa y dibujo si no hay variantes")] public Sprite unico;
        [Tooltip("Índice = lados + rincones × 16")] public Sprite[] variantes;
        public Sprite[] rellenos;

        public override void RefreshTile(Vector3Int p, ITilemap m)
        {
            for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) m.RefreshTile(p + new Vector3Int(x, y, 0));
        }

        public override void GetTileData(Vector3Int p, ITilemap m, ref TileData d)
        {
            d.sprite = unico; d.color = Color.white; d.transform = Matrix4x4.identity;
            d.flags = TileFlags.LockAll; d.colliderType = Tile.ColliderType.None;
            if (variantes == null || variantes.Length == 0) return;

            bool H(int x, int y) => m.GetTile(p + new Vector3Int(x, y, 0)) != null;
            bool i = H(-1, 0), r = H(1, 0), u = H(0, 1), b = H(0, -1);
            int lados = (i ? 1 : 0) | (r ? 2 : 0) | (u ? 4 : 0) | (b ? 8 : 0);
            // Un rincón solo cuenta si sus dos lados están llenos.
            int rinc = (i && u && !H(-1, 1) ? 1 : 0) | (r && u && !H(1, 1) ? 2 : 0) | (i && b && !H(-1, -1) ? 4 : 0) | (r && b && !H(1, -1) ? 8 : 0);
            d.sprite = variantes[lados + rinc * 16];
            if (lados != 15 || rinc != 0) return;

            uint h = (uint)(p.x * 73856093 ^ p.y * 19349663);
            h = (h ^ (h >> 13)) * 1274126177u;
            d.sprite = rellenos[(h >> 8) % 7 < 4 ? 0 : (h >> 16) % (uint)rellenos.Length];
            bool hondo = H(-2, 0) && H(2, 0) && H(0, 2) && H(0, -2) && H(-2, -2) && H(2, 2) && H(-2, 2) && H(2, -2);
            d.color = hondo ? new Color(.42f, .38f, .5f) : new Color(.74f, .7f, .78f);
        }
    }
}
