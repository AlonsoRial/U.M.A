using UnityEngine;

namespace Uma25
{
    /// <summary>
    /// Coloca una capa a su profundidad y la agranda lo justo para que se vea del mismo tamaño que en el plano de juego.
    /// Solo trabaja en el editor; en partida no gasta nada.
    /// </summary>
    [ExecuteAlways]
    public sealed class CapaParallax : MonoBehaviour
    {
        [Range(-8f, 60f), Tooltip("Negativo = delante de UMA. 0 = plano de juego. Cuanto más, más lejos y más lento")] public float profundidad;
        [Tooltip("Color que tiñe toda la capa: niebla para lo lejano, sombra para lo cercano")] public Color tinte = Color.white;
        public string capaDibujo = "Background";
        public int orden;

        /// <summary>1 = se mueve con el juego, menos de 1 = más lento, más de 1 = más rápido.</summary>
        public float Factor => Camara.Distancia / (Camara.Distancia + profundidad);

        public void Aplicar()
        {
            transform.position = new Vector3(0f, 0f, profundidad);
            transform.localScale = new Vector3(1f / Factor, 1f / Factor, 1f);
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true)) { r.color = tinte; r.sortingLayerName = capaDibujo; r.sortingOrder = orden; }
        }
#if UNITY_EDITOR
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this && !Application.isPlaying && !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) Aplicar(); };
#endif
    }
}
