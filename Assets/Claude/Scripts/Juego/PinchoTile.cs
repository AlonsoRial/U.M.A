using UnityEngine;
using UnityEngine.Tilemaps;

namespace Uma25
{
    /// <summary>Pinchos fijos: se pintan como una casilla más. La animación la lleva el propio Tilemap.</summary>
    public sealed class PinchoTile : TileBase
    {
        public Celda tipo = Celda.PinchoArriba;
        public Sprite[] cuadros;

        public override void GetTileData(Vector3Int p, ITilemap m, ref TileData d)
        {
            float g = tipo == Celda.PinchoAbajo ? 180f : tipo == Celda.PinchoIzq ? 90f : tipo == Celda.PinchoDer ? -90f : 0f;
            d.sprite = cuadros[0]; d.color = Color.white; d.flags = TileFlags.LockAll;
            d.transform = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, g));
        }
        public override bool GetTileAnimationData(Vector3Int p, ITilemap m, ref TileAnimationData d)
        {
            d.animatedSprites = cuadros; d.animationSpeed = 14f;
            return true;
        }
    }
}
