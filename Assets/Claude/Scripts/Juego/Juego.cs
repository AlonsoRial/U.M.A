using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Uma25
{
    /// <summary>Partida guardada y cambio de escena.</summary>
    public static class Juego
    {
        [Serializable] public class Marca { public string escena; public float tiempo; public int tornillos; }
        [Serializable]
        public class Guardado
        {
            public float musica = .7f, efectos = .8f;
            public string teclas = "";
            public List<Marca> marcas = new List<Marca>();
        }

        const string Clave = "uma25";
        public const string Menu = "Menu_25";
        static Guardado datos;
        public static Guardado Datos => datos ??= JsonUtility.FromJson<Guardado>(PlayerPrefs.GetString(Clave, "{}")) ?? new Guardado();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Limpiar() => datos = null;

        public static void Guardar() { PlayerPrefs.SetString(Clave, JsonUtility.ToJson(Datos)); PlayerPrefs.Save(); }
        public static Marca Mejor(string escena) => Datos.marcas.Find(m => m.escena == escena);

        /// <summary>Devuelve true si es récord.</summary>
        public static bool Apuntar(string escena, float tiempo, int tornillos)
        {
            var m = Mejor(escena);
            if (m == null) Datos.marcas.Add(m = new Marca { escena = escena, tiempo = float.MaxValue });
            bool record = tiempo < m.tiempo;
            m.tiempo = Mathf.Min(m.tiempo, tiempo); m.tornillos = Mathf.Max(m.tornillos, tornillos);
            Guardar();
            return record;
        }

        public static string Reloj(float s) => $"{(int)s / 60}:{s % 60f:00.00}";

        public static void AplicarTeclas(InputActionAsset a)
        {
            if (!string.IsNullOrEmpty(Datos.teclas)) a.LoadBindingOverridesFromJson(Datos.teclas);
        }

        public static void Cargar(string escena)
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            // En el editor funciona aunque la escena no esté en la lista de build.
            if (!Application.CanStreamedLevelBeLoaded(escena))
                foreach (var g in UnityEditor.AssetDatabase.FindAssets($"{escena} t:Scene"))
                {
                    var ruta = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
                    if (System.IO.Path.GetFileNameWithoutExtension(ruta) != escena) continue;
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ruta, new LoadSceneParameters(LoadSceneMode.Single));
                    return;
                }
#endif
            SceneManager.LoadScene(escena);
        }
    }
}
