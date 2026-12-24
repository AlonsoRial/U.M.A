using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Uma25.EditorTools
{
    /// <summary>Lista de todo lo que se puede poner en un nivel. La lee el editor de niveles.</summary>
    public sealed class Catalogo : ScriptableObject
    {
        public enum Grupo { Terreno, Peligros, Mecanicas, FondoSuelo, FondoTecho, FondoPared, Vegetacion, Luces, Tutoriales }
        [Serializable]
        public struct Pieza
        {
            public string nombre; public Grupo grupo;
            public GameObject prefab; public TileBase tile;
            [TextArea] public string uso;
            public string origen;
            public Vector2 medidas; public int cuadros;
        }
        public Pieza[] piezas;

        public static Catalogo Cargar() => UnityEditor.AssetDatabase.LoadAssetAtPath<Catalogo>(ConstructorAtlas.Raiz + "Datos/Catalogo.asset");
    }
}
