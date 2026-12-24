using UnityEngine;

namespace Uma25
{
    /// <summary>Todos los números del movimiento. Unidades: casillas (32 px) y segundos.</summary>
    [CreateAssetMenu(menuName = "UMA 2.5D/Ajustes")]
    public sealed class Ajustes : ScriptableObject
    {
        [Header("Correr")]
        public float velCorrer = 9f;
        public float acelSuelo = 110f;
        public float acelAire = 70f;
        [Tooltip("Cuánto tarda en perder la velocidad extra del dash")] public float frenoExceso = 30f;

        [Header("Salto")]
        public float alturaSalto = 3.5f;
        public float tiempoCima = .36f;
        public float alturaDoble = 2.5f;
        [Tooltip("Cae más rápido de lo que sube")] public float gravedadCaida = 1.5f;
        public float caidaMax = 19f;
        [Range(0, 1), Tooltip("Velocidad que conserva al soltar el botón")] public float corteSalto = .45f;
        [Tooltip("Por debajo de esta velocidad, media gravedad: flota un poco en la cima")] public float umbralCima = 3.5f;
        public float coyote = .1f;
        public float buffer = .12f;
        public int saltosAire = 1;

        [Header("Muro")]
        [Tooltip("Segundos colgado sin resbalar")] public float tiempoAgarre = 1f;
        public float velResbalar = 4f;
        public Vector2 saltoMuro = new Vector2(9.5f, 17f);
        public float bloqueoMuro = .14f;
        public float coyoteMuro = .1f;

        [Header("Dash")]
        public float velDash = 24f;
        public float tiempoDash = .16f;
        [Tooltip("Congelado al empezar: lo pedía NotasCelestes.txt")] public float pausaDash = .04f;
        public float esperaDash = .25f;

        [Header("Perdones")]
        [Tooltip("Casillas que se corre solo para no chocar con una esquina")] public float correccionEsquina = .4f;

        public float Gravedad => 2f * alturaSalto / (tiempoCima * tiempoCima);
        public float VelSalto => 2f * alturaSalto / tiempoCima;
        public float VelDoble => Mathf.Sqrt(2f * Gravedad * alturaDoble);
    }
}
