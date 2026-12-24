# U.M.A. original

Plataformas 2D de precisión del equipo Los Magios (versión 1.0.1). UMA es un robot que corre, salta, se agarra a paredes, hace dash y cambia de polaridad para llegar al ascensor antes de quedarse sin tiempo.

Esto describe el proyecto tal como está el 24-12-2026. No he cambiado ningún archivo fuera de `Assets/Claude`.

## Ficha técnica

| | |
|---|---|
| Unity | 6000.6.8f1, migrado desde 2022.3.37f1 |
| Render | URP con el renderizador 2D, luces 2D, color lineal |
| Entrada | Input System 1.20 |
| Interfaz | uGUI y TextMeshPro |
| Física | Physics2D, 50 pasos por segundo |
| Paquetes sin uso en el juego | Netcode, Multiplayer Services, Multiplayer Play Mode, Transport, Visual Scripting |

## Recorrido del juego

`Inicio` → `Part1` → `PC1` (pantalla de carga) → `Part2` → `PC2` (pantalla de carga). Son las cinco escenas de la build.

Las otras ocho escenas son pruebas o están vacías: `Bichos autistas`, `MENUS ALONSO`, `Nivel 2`, `Test Bug Muerte`, `TesteoAlonso`, `TesteoErick`, `Erick/Playground/Menu` y la muestra de Input System.

| Prefabs colocados | Part1 | Part2 |
|---|---|---|
| Pinchos con tiempo | 30 | 10 |
| Sierras | 2 | 40 |
| Pistones | 3 | 5 |
| Torretas | 0 | 3 |
| Bloques rojos / azules | 3 / 2 | 3 / 3 |
| Puntos de control | 4 | 3 |
| Bichejos | 3 | 0 |

La tubería caliente tiene prefab, pero no aparece como tal en ninguno de los dos niveles.

## Controles

Flechas para moverse, flecha arriba o Espacio para saltar, Z para el dash, X para cambiar de color, Esc o P para la pausa.

## Movimiento de UMA (`Scripts/PlayerController.cs`)

| Valor | Original |
|---|---|
| Velocidad al correr / al caer | 12 / 8 |
| Fuerza de salto | 12 |
| Gravedad | escala 1,8, y suma 10 por segundo al caer |
| Caída máxima | 15 |
| Salto de pared | (8, 15), 0,7 s sin control |
| Dash | 20, espera de 1 s |
| Cápsula | 1,05 × 2 |
| Cámara | tamaño ortográfico 6,5 |

Parte del movimiento la lanzan eventos de animación, no el código:

- **Salto:** pulsar la tecla activa la animación, y el impulso llega cuando esta ejecuta su evento `Salto`. Es un retraso entre la tecla y el salto.
- **Dash:** termina con el evento `DetenerDash` de `UMA_Dash`, o al pulsar salto. Si se retoca esa animación, cambia el dash.
- **Muerte y regreso:** eventos `RespawnTime` y `UDC`.

## Scripts

| Script | Qué hace |
|---|---|
| `PlayerController` | Movimiento, muerte, puntos de control, pausa y sonido, en 495 líneas |
| `MovimientosPruebas` | Versión anterior del jugador, sin uso en las escenas |
| `Menu` | Pausa, opciones y cuenta atrás |
| `Audio_Script` | Fuentes de audio y volumen |
| `SwtichScript` | Bloque rojo o azul |
| `PlataformaEnMovimiento` | Plataforma entre puntos |
| `PullDownObject` | Pistón que cae y sube |
| `HazardsTiempo` (clase `HazardPinchos`) | Pinchos que aparecen y desaparecen |
| `tuberiaBehabiour` | Tubería que quema |
| `Turret` y `Bullet` | Torreta y bala |
| `CheckPoint_Script` | Animación del punto de control |
| `BichoBehaviour` | Bichejo que huye |
| `Ascensor_Scrip`, `Ascensor_Scrip2`, `Fascensor`, `PantallaCarga` | Menú inicial, salida de nivel y cargas |
| `Parallax`, `ParallaxController`, `ParallaxRepeating` | Tres intentos de parallax |
| `ResetearTodosBinding`, `RebindSaveLoad` | Cambio de teclas |
| `Globales`, `InicioPlay`, `AnimatorController`, `playerBehaviour` | Vacíos o de prueba |

## Problemas encontrados

**Afectan al jugador**

1. **El parallax no funciona.** `Parallax.cs` escribe `FixUpdate` en vez de `FixedUpdate` y Unity nunca lo llama. `Part1` lo usa en cinco capas.
2. **Varias hojas se ven borrosas.** Miden más de 2048 px de ancho y se importan con ese máximo, así que Unity las encoge: pantalla de carga (30720 px), ascensor (5600), fondos BG1, tutoriales (3276) y muerte (2860).
3. **El tutorial de movimiento enseña la tecla equivocada.** `Tutorial_Movimiento` es una copia exacta de `Tutorial_Dash`: muestra Z en lugar de las flechas.
4. **Quedarse sin tiempo manda al menú principal**, no al principio del nivel.

**Rendimiento**

5. Todo el audio se importa descomprimido en memoria, incluido el tema principal (27 MB).
6. Cada bloque de color actualiza colisión, color y luces en todos los frames, aunque nadie cambie de polaridad.
7. Cada bala se crea y se destruye. Buscar pared reserva memoria (`OverlapBoxAll`) y se hace varias veces por frame, igual que buscar suelo.
8. El reloj reescribe su texto en todos los frames, aunque solo cambia una vez por segundo.

**Riesgos al tocar el código**

9. `PlayerController` usa `_audio` en `Awake`, antes de buscarlo en `Start`: falla si no está asignado en el Inspector.
10. La plataforma se mueve por `transform` y sin `Rigidbody2D`, y la cámara sigue en `Update` a un cuerpo que se mueve en `FixedUpdate`: provoca tirones.
11. La tubería cambia su propia etiqueta para avisar de que quema.

**Antes de publicar**

12. `Musica/prueba/nier.mp3` parece música comercial. No he comprobado la licencia; conviene quitarla si no la tienes.
13. `respawn_audio 1.wav` es una copia exacta de `respawn_audio.wav`.
