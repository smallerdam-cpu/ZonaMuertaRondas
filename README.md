# Zona Muerta: Rondas

Juego FPS de zombies por rondas en Unity, prototipo 100% jugable y optimizado. Inspiración de mecánicas: hordas y zombies especiales con ritmo de intensidad, más tienda de armas y economía por bajas. Mapa, nombres y assets propios o con licencia libre; no se usan mapas ni assets de otros juegos comerciales.

## Dinámica única: Presión y Botín

- Cada baja suma dinero y puntos. La racha de bajas sube el multiplicador de botín, pero también sube la presión: la horda entra más rápido y aparecen más zombies especiales.
- Entre rondas hay tiempo de compra limitado. Comprar mejor arma ayuda, pero gastar todo deja sin dinero para munición, armadura, botiquín o reparar barricadas.
- Las barricadas frenan a la horda y se pueden reparar con dinero. Si caen, los zombies entran por más lados.
- Headshot paga bono. Zombie especial paga mucho más.

## Economía y tienda

- Dinero inicial: $800.
- Baja normal: $60. Bono headshot: +$40. Zombie especial: $250.
- Fin de ronda: $500 + $50 por número de ronda.
- Puntos: marcador de partida, separado del dinero.
- Tienda con tecla B en zona de compra o entre rondas: subfusil $1,200, escopeta $1,800, rifle $2,700, francotirador $3,500, munición, armadura, granada y botiquín.
- Arma inicial: pistola.

## Zombies e IA

- Normal: camina o corre hacia el jugador, ataca barricadas si bloquean el camino.
- Corredor: rápido, poca vida.
- Bruto: lento, mucha vida, golpe fuerte.
- Saltador: se agacha y salta hacia el jugador.
- Escupidor: ataca a distancia con proyectil.
- Explosivo: al morir o acercarse explota y daña en área.
- Director de horda: controla intensidad con fases de calma, subida, pico de horda y descanso. Los zombies aparecen en puntos fuera de la vista del jugador.

## Rondas

- Cada ronda suben cantidad, vida, velocidad y probabilidad de especiales.
- Máximo de zombies activos a la vez para cuidar rendimiento; el resto espera en cola de aparición.
- Al terminar la ronda: bono, tiempo de compra y siguiente ronda.

## Optimización

- Object pooling para zombies, efectos y proyectiles: nada de crear y destruir en cada disparo o aparición.
- Tope de zombies activos y cola de spawn.
- IA con NavMesh y decisiones por intervalos, no cálculos pesados cada frame.
- Colliders simples, modelos low-poly, una sola luz principal y sombras controladas.
- Armas hitscan en el prototipo: disparo instantáneo con raycast, sin físicas de bala.

## Controles planeados

- WASD: moverse. Mouse: mirar. Shift: correr. Ctrl o C: agacharse. Espacio: saltar.
- Clic izquierdo: disparar. Clic derecho: apuntar. R: recargar. 1/2: cambiar arma.
- B: tienda. F: reparar barricada / interactuar. Esc: pausa y ajustes.

## Estructura del proyecto

- Escenas: `Assets/Scenes/Menu.unity` y `Assets/Scenes/Juego.unity`.
- Carpetas: `Assets/Scripts`, `Assets/Prefabs`, `Assets/Materials`, `Assets/Models`, `Assets/Animations`, `Assets/Audio`, `Assets/UI`.
- Unity 2022.3.62f3, plantilla 3D, PC primero.

## Assets y licencias

- Prototipo primero con primitivas; assets visuales después de que el juego funcione.
- Zombies y animaciones: packs gratuitos con licencia clara y Mixamo, verificando licencia de cada descarga.
- Armas y props: Kenney / Quaternius CC0 cuando aplique.
- Efectos: Particle System propio de Unity.
- Sonidos: fuentes gratuitas revisando licencia por archivo.
- Música: generada con Suno para este proyecto.
- Cada asset importado se anota aquí con fuente y licencia.

## Plan por pasos

1. Repositorio, proyecto Unity, carpetas, escenas Menu y Juego, Main Camera, README y primer push.
2. Jugador FPS: movimiento, mouse, salto, correr y cámara.
3. Mapa prototipo: suelo, paredes, barricadas, zona de compra, puntos de aparición y NavMesh.
4. Arma hitscan: disparo, daño, munición, recarga y cambio de arma.
5. Zombie base con pooling: vida, persecución, ataque y muerte.
6. Director de rondas y zombies especiales.
7. Economía, puntos y tienda de armas.
8. HUD, menú, pausa, ajustes de volumen y sensibilidad, salir.
9. Importar assets de zombies, armas y animaciones.
10. Efectos, sonidos y música con Suno.
11. Optimización, perfilado y build de entrega.
12. Pulido final y pruebas de partida completa.

## Estado

PASO 1: configuración de repositorio, proyecto, carpetas, escenas y Main Camera.

** Jugador

-Assets/Scripts/PlayerController.cs: controlador FPS con CharacterController. Gira el cuerpo con mouse X, la cámara con mouse Y con límite vertical, mueve según la dirección que mira, aplica gravedad y salto, y ajusta cápsula y cámara al agacharse.
-Hierarchy de Juego: Jugador con CharacterController y PlayerController; Main Camera como hija de Jugador; SueloProvisional para probar el movimiento antes del mapa del PASO 3.
-Esc libera el cursor en pruebas y clic en la ventana lo vuelve a bloquear. La pausa real llega en el paso de menú y ajustes.

## Changelog

- 2026-12-20: [PASO 1] Crear proyecto Zona Muerta: Rondas en Unity 2022.3.62f3, carpetas base, escenas Menu y Juego, Main Camera configurada, README y .gitignore.
-2026-12-20: [PASO 1] Crear proyecto Zona Muerta: Rondas en Unity 2022.3.62f3, carpetas base, escenas Menu y Juego, Main Camera configurada, README y .gitignore.
