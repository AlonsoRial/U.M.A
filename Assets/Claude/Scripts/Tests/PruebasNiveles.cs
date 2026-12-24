using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Uma25.EditorTools;

namespace Uma25.Tests
{
    public class PruebasNiveles
    {
        static IEnumerable<string> Escenas() => ConstructorPiezas.Dato<ListaNiveles>("Niveles").niveles.Select(n => n.escena);

        /// <summary>Un nivel que no se puede terminar no llega a la lista.</summary>
        [TestCaseSource(nameof(Escenas))]
        public void Se_puede_terminar(string escena)
        {
            var e = EditorSceneManager.OpenScene(ConstructorAtlas.Raiz + "Escenas/" + escena + ".unity", OpenSceneMode.Additive);
            try
            {
                var n = e.GetRootGameObjects().Select(g => g.GetComponent<Nivel>()).First(x => x);
                Assert.That(Validador.Comprobar(n, out var informe, out _), informe);
            }
            finally { EditorSceneManager.CloseScene(e, true); }
        }
    }
}
