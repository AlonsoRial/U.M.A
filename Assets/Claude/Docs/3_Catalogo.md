# Catálogo de piezas

Lo genera `UMA 2.5D > Reconstruir > 2. Piezas y catálogo`; no lo edites a mano.
Medidas en casillas (1 casilla = 32 px). Las rutas de origen parten de la carpeta del arte original.

## Terreno

| Pieza | Medidas | Cuadros | Uso | Dibujo original |
|---|---|---|---|---|
| Muro | 1 x 1 | 1 | Suelo y paredes. Elige solo bordes y esquinas; el interior se oscurece. | `TilesSet/Tileset UMA_diffusemap.png` |
| Agarre | 1 x 1 | 1 | Igual que Muro, con franjas amarillas en los lados: UMA se cuelga y salta de pared en pared. | `TilesSet/Tileset UMA_diffusemap.png` |
| Rojo | 1 x 1 | 1 | Sólido con la polaridad roja (la inicial). También se puede agarrar. | `Switch/pk_redplattaform_tile.png` |
| Azul | 1 x 1 | 1 | Sólido con la polaridad azul. También se puede agarrar. | `Switch/pk_blueplattaform_tile.png` |

## Peligros

| Pieza | Medidas | Cuadros | Uso | Dibujo original |
|---|---|---|---|---|
| Pinchos_Arriba | 1 x 1 | 40 | Pinchos fijos. Se pintan: 100 pinchos cuestan lo mismo que uno. | `hz_pinchos/hz_pinchos idel3-Sheet.png` |
| Pinchos_Abajo | 1 x 1 | 40 | Pinchos fijos. Se pintan: 100 pinchos cuestan lo mismo que uno. | `hz_pinchos/hz_pinchos idel3-Sheet.png` |
| Pinchos_Izquierda | 1 x 1 | 40 | Pinchos fijos. Se pintan: 100 pinchos cuestan lo mismo que uno. | `hz_pinchos/hz_pinchos idel3-Sheet.png` |
| Pinchos_Derecha | 1 x 1 | 40 | Pinchos fijos. Se pintan: 100 pinchos cuestan lo mismo que uno. | `hz_pinchos/hz_pinchos idel3-Sheet.png` |
| Sierra | 2 x 2 | 14 | Mata al tocarla. Con Destino distinto de (0,0) va y viene; Periodo es el tiempo de ida y vuelta. | `hz_sierra/Sierras spritesheet.png` |
| Pinchos_Ritmo | 2 x 1 | 40 | Pinchos que salen y se esconden; asoman un poco antes de salir. Van justo encima de un suelo. | `hz_pinchos/hz_pinchos idel3-Sheet.png` |
| Tuberia | 3 x 1 | 33 | Se calienta, arde y se enfría. Se pone sobre casillas de Muro: el suelo lo hace el muro. | `hz_tuberías/Tuberia caliente -Sheet.png` |
| Piston | 3 x 1.5 | 14 | Tiembla, cae y aplasta. Destino es cuánto baja. Se coloca con la cabeza arriba. | `hz_pistones/hz_Piston_Grande_Prepara.png` |
| Torreta | 1 x 2 | 8 | Apunta si ve a UMA, avisa 0,4 s y dispara. Los bloques le tapan la vista. | `hz_torreta/hz_Torreta Cañon Disparo-Sheet.png` |

## Mecanicas

| Pieza | Medidas | Cuadros | Uso | Dibujo original |
|---|---|---|---|---|
| Plataforma | 3 x 1 | 1 | Va y viene llevando a UMA. Destino = recorrido. | `PlataformaMovimiento/pk_plataform_tile_diffuse.png` |
| Punto_Control | 3 x 1 | 10 | Punto de control. Su base va a la altura del suelo. | `UMA_Checkpoint/Checkpoint-Sheet.png` |
| Tornillo | 0.5 x 0.5 | 8 | Recogible: +3 s de batería. El original traía el dibujo sin usar. | `hz_torreta/Tornillo-Sheet.png` |
| Ascensor | 4 x 6 | 40 | Salida del nivel. Su base va a la altura del suelo. | `Ascensor 2/Ascensor-Sheet.png` |
| Bichejo | 1.5 x 2 | 20 | Ambiente: huye cuando UMA se acerca. Voltéalo con Flip X. | `LIttle_UMA/Sprites` |

## FondoSuelo

| Pieza | Medidas | Cuadros | Uso | Dibujo original |
|---|---|---|---|---|
| Maquina_Suelo_1 | 5.8 x 3.9 | 12 | Maquinaria apoyada en el suelo. Capas Cercana y Media. | `BG1/Bg_Animado_Abajo_1-Sheet.png` |
| Maquina_Suelo_2 | 8.9 x 4.9 | 12 | Maquinaria apoyada en el suelo. Capas Cercana y Media. | `BG1/Bg_Animado_Abajo_2-Sheet.png` |
| Maquina_Suelo_3 | 4.1 x 1.4 | 12 | Maquinaria apoyada en el suelo. Capas Cercana y Media. | `BG1/Bg_Animado_Abajo_3-Sheet.png` |
| Maquina_Suelo_4 | 4.1 x 2.9 | 12 | Maquinaria apoyada en el suelo. Capas Cercana y Media. | `BG1/Bg_Animado_Abajo_4-Sheet.png` |
| Maquina_Suelo_5 | 4 x 2.6 | 12 | Maquinaria apoyada en el suelo. Capas Cercana y Media. | `BG1/Bg_Animado_Abajo_5-Sheet.png` |
| Maquina_Suelo_6 | 3.9 x 2.5 | 12 | Maquinaria apoyada en el suelo. Capas Cercana y Media. | `BG1/Bg_Animado_Abajo_6-Sheet.png` |
| Maquina_Suelo_7 | 3.9 x 0.7 | 12 | Maquinaria apoyada en el suelo. Capas Cercana y Media. | `BG1/Bg_Animado_Abajo_7-Sheet.png` |
| Maquina_Suelo_8 | 3.5 x 1.7 | 12 | Maquinaria apoyada en el suelo. Capas Cercana y Media. | `BG1/Bg_Animado_Abajo_8-Sheet.png` |

## FondoTecho

| Pieza | Medidas | Cuadros | Uso | Dibujo original |
|---|---|---|---|---|
| Maquina_Techo_1 | 4.1 x 1.4 | 12 | Maquinaria colgada del techo. Capas Cercana y Media. | `BG1/Bg_Animado_Arriba_1-Sheet.png` |
| Maquina_Techo_2 | 4.1 x 2.5 | 12 | Maquinaria colgada del techo. Capas Cercana y Media. | `BG1/Bg_Animado_Arriba_2-Sheet.png` |
| Maquina_Techo_3 | 4 x 2.6 | 12 | Maquinaria colgada del techo. Capas Cercana y Media. | `BG1/Bg_Animado_Arriba_3-Sheet.png` |
| Maquina_Techo_4 | 3.9 x 1.6 | 12 | Maquinaria colgada del techo. Capas Cercana y Media. | `BG1/Bg_Animado_Arriba_4-Sheet.png` |
| Maquina_Techo_5 | 3.9 x 0.7 | 12 | Maquinaria colgada del techo. Capas Cercana y Media. | `BG1/Bg_Animado_Arriba_5-Sheet.png` |
| Maquina_Techo_6 | 3.5 x 1.7 | 12 | Maquinaria colgada del techo. Capas Cercana y Media. | `BG1/Bg_Animado_Arriba_6-Sheet.png` |

## FondoPared

| Pieza | Medidas | Cuadros | Uso | Dibujo original |
|---|---|---|---|---|
| Pared_1 | 20 x 11.3 | 1 | Pared de 20 x 11,25 casillas que encaja con las otras dos. Capa Lejana. | `BG2/BG_Tileable_sheet.png` |
| Pared_2 | 20 x 11.3 | 1 | Pared de 20 x 11,25 casillas que encaja con las otras dos. Capa Lejana. | `BG2/BG_Tileable_sheet.png` |
| Pared_3 | 20 x 11.3 | 1 | Pared de 20 x 11,25 casillas que encaja con las otras dos. Capa Lejana. | `BG2/BG_Tileable_sheet.png` |
| Viga | 1 x 1 | 1 | Columna metálica. Estírala con Size (modo Tiled). Capa Juego o Cercana. | `TilesSet/Tileset UMA_diffusemap.png` |

## Vegetacion

| Pieza | Medidas | Cuadros | Uso | Dibujo original |
|---|---|---|---|---|
| Planta_Colgante | 1.3 x 1.9 | 1 | Cuelga de un borde. Capa Juego. | `TilesSet/Tileset UMA_diffusemap.png` |
| Hierba | 1.3 x 0.9 | 1 | Tapa el canto de una casilla de suelo. Capa Juego. | `TilesSet/Tileset UMA_diffusemap.png` |
| Arbusto | 2.9 x 2.9 | 1 | Mata de 3x3. Queda bien en la capa Delante. | `TilesSet/Tileset UMA_diffusemap.png` |

## Luces

| Pieza | Medidas | Cuadros | Uso | Dibujo original |
|---|---|---|---|---|
| Lampara_Techo | 0.8 x 0.3 | 1 | Lámpara con luz real. Pocas a la vez en pantalla: cada luz cuesta. | `TilesSet/Tileset UMA_diffusemap.png` |
| Lampara_Muro | 0.8 x 0.7 | 1 | Lámpara de pared con luz real. | `TilesSet/Tileset UMA_diffusemap.png` |

## Tutoriales

| Pieza | Medidas | Cuadros | Uso | Dibujo original |
|---|---|---|---|---|
| Tutorial_Salto | 5.1 x 3.8 | 18 | Pantalla que enseña la tecla. Capa Cercana. | `Tutoriales/sprites/Tutorial_Salto-Sheet.png` |
| Tutorial_Dash | 5.1 x 3.8 | 18 | Pantalla que enseña la tecla. Capa Cercana. | `Tutoriales/sprites/Tutorial_Dash-Sheet.png` |
| Tutorial_Agarrarse | 5.1 x 3.8 | 18 | Pantalla que enseña la tecla. Capa Cercana. | `Tutoriales/sprites/Tutorial_Agarrarse-Sheet.png` |
| Tutorial_Cambio | 5.1 x 3.8 | 18 | Pantalla que enseña la tecla. Capa Cercana. | `Tutoriales/sprites/Tutorial_Cambio-Sheet.png` |

## UMA

Van en el atlas `Juego` y los usa el prefab `UMA`: quieto (40 cuadros), correr (8), salto (12), doble salto (12), dash (13), agarrarse (1), muerte (13) y renacer (10).

## Arte original que no uso

| Dibujo | Motivo |
|---|---|
| `Pantalla de Carga/` (30720 x 360) | Los niveles cargan sin espera |
| `Tutoriales/Tutorial_Movimiento` | Es una copia de `Tutorial_Dash` |
| `UMA_Run/UMA Correr`, `UMA_lateral/` | Versiones anteriores de UMA |
| `GameObject/TorretaInf`, `TorretaSup` | Versión anterior de la torreta |
| `Menus/Boton(96x32)`, `cruz`, `sonido 1 y 2`, botones sueltos de PLAY y EXIT | El menú nuevo usa `Boton(400x70)` |
| `Inicio/Titulo UMA_ILUSTRACION + TITULO` | Uso la ilustración y el título por separado |
| `Erick/Playground/` | Pruebas y un paisaje de parallax con otro estilo |

## Sonido

| Archivo | Uso |
|---|---|
| `SFX/UMA_Jump`, `dash`, `caida`, `switch`, `UMA_Pasos`, `respawn_audio`, `explosion-47163` | Los mismos, desde su carpeta original |
| `Claude/Audio/tema.ogg`, `ascensor.ogg` | `Theme_UMA.wav` y `ascensor.wav` comprimidos (28 MB pasan a 1,3 MB) |
| `Claude/Audio/tornillo`, `disparo`, `punto`, `meta` | Nuevos, hechos por código |
| `Musica/prueba/nier.mp3` | Sin usar: parece música comercial |
