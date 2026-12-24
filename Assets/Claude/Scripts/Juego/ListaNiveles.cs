using System;
using UnityEngine;

namespace Uma25
{
    /// <summary>Orden de los niveles y tiempos de medalla.</summary>
    [CreateAssetMenu(menuName = "UMA 2.5D/Lista de niveles")]
    public sealed class ListaNiveles : ScriptableObject
    {
        [Serializable] public struct Ficha { public string escena, nombre; public float oro, plata; }
        public Ficha[] niveles;
        public int Indice(string escena) => Array.FindIndex(niveles, f => f.escena == escena);
    }
}
