# UMA 2.5D

## La idea

UMA despierta con la batería contada. Cada nivel es una carrera corta hasta el ascensor: los tornillos dan 3 segundos más de batería y se desvían del camino fácil. Terminar rápido da medalla de oro, plata o bronce.

Es para un jugador. Los paquetes de red del proyecto siguen instalados, sin usar.

| Nivel | Enseña | Oro |
|---|---|---|
| 1. Despertar | Doble salto, dash, agarrarse a las franjas | 22 s |
| 2. Polaridad | Cambio de color, plataforma móvil, tuberías | 23 s |
| 3. La prensa | Pinchos con ritmo, prensas, torretas y colores a la vez | 30 s |

## Qué cambia en cada mecánica

| Mecánica | Antes | Ahora |
|---|---|---|
| Correr | Velocidad fija, más lenta al caer | Aceleración muy corta: arranca y frena en menos de una décima |
| Salto | El impulso espera a la animación | Sale en el mismo paso en que se pulsa. Altura exacta (3,5 casillas), regulable al soltar |
| Perdones | Ninguno | Saltar justo después de un borde, pulsar antes de caer y esquivar esquinas |
| Dash | Lo corta una animación, 1 s de espera | Dura 0,16 s exactos con la pausa inicial que pedía `NotasCelestes.txt`; se recarga al tocar suelo o pared |
| Dash y salto | — | Saltar durante el dash conserva parte del impulso |
| Pared | 0,7 s sin control tras saltar | 0,14 s. Aguanta 1 s y luego resbala. Solo en franjas amarillas y bloques de color |
| Polaridad | Podía dejar a UMA dentro de un bloque | La aparta, o rechaza el cambio si no hay hueco |
| Pinchos con tiempo | Aparecen de golpe | Asoman antes de salir |
| Pistón | Cae por física | Avisa temblando, cae y se puede calcular su momento exacto |
| Torreta | Dispara sin avisar | Avisa 0,4 s y deja de apuntar: se puede esquivar |
| Tornillos | Dibujados, sin usar | Dan batería |
| Morir | Vuelve al punto de control | Un segundo hasta volver a jugar |
| Sin tiempo | Vuelve al menú | Repite el nivel |
| Teclas | Editables | Editables, y además mando y A/D |

Los números del movimiento están en `Datos/Ajustes.asset` y se pueden cambiar con el juego en marcha.

## El 2.5D

La cámara es de perspectiva. Los bloques tienen grosor real y cada capa del fondo está a su distancia, así que el parallax lo hace la propia perspectiva sin ningún script. Las capas lejanas se agrandan lo justo para que su dibujo mantenga el tamaño.

## Cómo está hecho

- **Un solo bucle.** `Nivel` tiene el único `FixedUpdate` del juego y mueve a UMA y a las máquinas que están cerca de la cámara.
- **Sin Physics2D.** `Mapa` guarda el nivel como una matriz de casillas y los choques se leen de ahí.
- **El movimiento es una función pura.** `Motor.Paso` recibe el estado y las teclas, y devuelve el estado siguiente. Por eso se puede probar sin abrir una escena, y el validador puede jugar miles de partidas en menos de un segundo.
- **Las máquinas dependen solo del reloj.** Sierras, prensas, plataformas, tuberías y pinchos calculan su posición a partir del tiempo: nunca se desincronizan.
- **Tres atlas.** Todos los dibujos caben en tres texturas a tamaño completo, sin las hojas borrosas del original.
- **Casillas que se eligen solas.** `AutoTile` compone las 47 combinaciones de bordes y esquinas a partir del tileset.

| Archivo | Responsable de |
|---|---|
| `Motor`, `Mapa`, `Ajustes` | Movimiento y choques |
| `Nivel` | Reglas, tiempo, muerte y puntos de control |
| `Heroe`, `Camara`, `Sonido`, `Interfaz` | Controles y dibujo de UMA, cámara, audio y marcador |
| `Maquina` y sus hijas | Peligros y mecánicas |
| `CapaParallax`, `Relieve`, `AutoTile`, `PinchoTile`, `Animado` | Escenario |
| `Juego`, `ListaNiveles`, `MenuPrincipal`, `Opciones` | Guardado, menú y opciones |

Para añadir una máquina: una clase que herede de `Maquina`, su línea en `ConstructorPiezas.Maquinas` y ejecutar `Reconstruir > 2`. Aparece sola en el editor de niveles.

## Rendimiento

Medido el 24-12-2026 en el mismo PC, con ejecutables de desarrollo a 1920 × 1080 y UMA quieta al empezar el nivel.

| | Original (Part1 / Part2) | Nuevo (niveles 1 / 2 / 3) |
|---|---|---|
| Ejecutable | 468 MB | 199 MB |
| Memoria total | 324 / 311 MB | 250 / 251 / 252 MB |
| Texturas en memoria | 78 / 70 MB | 36 MB |
| Audio en memoria | 19 MB | 3 MB |
| Scripts (`Update`) y animación por frame | 1,4 / 2,4 ms | 0,2 / 0,1 / 0,1 ms |
| Hilo principal por frame | 9,6 / 15,2 ms | 7,8 / 5,3 / 4,5 ms |
| GPU por frame | 2,6 / 2,3 ms | 1,2 / 1,5 / 2,0 ms |
| Llamadas de dibujo | 33 / 39 | 37 / 43 / 45 |
| Cambios de material (SetPass) | 45 / 44 | 37 / 40 / 37 |
| Animators / colisionadores 2D | 58 y 63 / 64 y 82 | 0 y 0 |

Cómo leerlo:

- **Lo firme es la memoria, el tamaño y el trabajo de scripts y animación.** El hilo principal varía mucho entre pasadas: el nivel 1 dio 2,8 ms en una y 7,8 en otra, y el original solo se midió una vez con este medidor. Sirve como orientación, no como cifra exacta.
- **Las llamadas de dibujo no bajan.** El nuevo dibuja algo más por el grosor de los bloques y las cinco capas.
- **La tasa de frames no se comparó:** los dos iban a unos 13 ms por frame, que parece el límite de la pantalla.
- **Basura de memoria:** quedan unos 900 bytes por frame que siguen ahí con todos los scripts del juego apagados. No salen de este código.
