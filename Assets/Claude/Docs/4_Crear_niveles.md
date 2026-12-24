# Crear niveles

Abre `UMA 2.5D > Editor de niveles`.

## Paso a paso

1. Escribe un nombre y pulsa **Nivel nuevo**. Sale una sala con UMA, la salida y un fondo.
2. Pulsa **Ver como en el juego**: la vista de escena pasa a la misma perspectiva que la cámara y verás el parallax al desplazarte.
3. Elige un **Grupo**, elige una pieza y haz clic en la escena. Las casillas se pintan arrastrando.
4. Mueve a UMA (objeto `UMA`) al punto de salida.
5. Pulsa **Comprobar**. El editor juega el nivel solo y dice si se puede terminar, cuánto tarda y si todos los puntos de control llevan a la salida.
6. Pulsa **Añadir este nivel al menú del juego**. Solo lo añade si se puede terminar.

La goma borra casillas y máquinas; con Mayús se activa al momento. El decorado se borra seleccionándolo y pulsando Supr. Ctrl+Z deshace todo.

## Capas de profundidad

Cada capa está a una distancia real de la cámara, así que el parallax sale de la perspectiva y no cuesta nada en partida.

| Capa | Profundidad | Se mueve al | Para qué |
|---|---|---|---|
| 1_Lejana | 26 | 45 % | Paredes de fondo |
| 2_Media | 13 | 62 % | Maquinaria |
| 3_Cercana | 5 | 81 % | Maquinaria y tutoriales |
| 4_Juego | 0 | 100 % | Plantas y lámparas pegadas a los bloques |
| 5_Delante | -5 | 131 % | Siluetas que pasan por delante |

Para cambiar una capa, selecciónala y mueve **Profundidad** o **Tinte** en el Inspector: su contenido se recoloca solo.

**Decorar solo** rellena las cinco capas siguiendo el terreno. Cambia el número de *Variante del fondo* para probar otra combinación.

## Ajustar las máquinas

Todas comparten tres campos en el Inspector:

- **Periodo**: segundos de un ciclo completo.
- **Fase**: de 0 a 1, para que varias no vayan a la vez. Dos prensas con fase 0 y 0,5 se alternan.
- **Destino**: hasta dónde llega. Se dibuja en amarillo en la escena.

La tubería va encima de casillas de Muro: el muro es el suelo y la tubería solo quema.

## Medidas útiles

| Movimiento | Casillas |
|---|---|
| Salto completo | 3,5 de alto |
| Salto y doble salto | 6 de alto |
| Dash | 3,8 de largo |
| Pantalla visible | 20 × 11,25 |

Deja media casilla de margen en alto y una en largo en el camino principal.

## Niveles en texto

Los tres niveles de ejemplo salen de los mapas de `Claude/Niveles/*.txt`, donde cada letra es una casilla. `UMA 2.5D > Reconstruir > 3` vuelve a crear esas escenas desde el texto y **borra lo que hayas cambiado a mano en ellas**. Tus propios niveles no se tocan.

## Límites

- **Comprobar** no simula las balas de las torretas. Prueba esas zonas jugando.
- El menú muestra seis niveles como máximo.
- Las lámparas usan luz real: procura no pasar de cuatro o cinco en pantalla.
