Zona Muerta: Rondas
FPS de zombies por rondas en Unity 2022.3.62f3, PC primero. Dinámica propia Presión y Botín: cada baja paga dinero y puntos, la racha sube el multiplicador de botín hasta x2 pero también la presión de la horda (spawns más rápidos y más especiales). Mapa, nombres y diseño propios; assets externos con licencia libre anotados abajo.
Cómo se juega
Sobrevive rondas en un pueblo de noche con lluvia. Entre rondas hay 15 s de descanso de compra; la tienda también abre a media ronda.
Dinero inicial $800. Baja normal $60 y 100 puntos, headshot +$40 y +50, especial $250 y 300, Jefe $1,500 y 2,000, todo multiplicado por Presión y Botín. Fin de ronda: $500 + $50 por ronda y 250 + 25 por ronda en puntos.
Los puntos también se suman al perfil permanente y se ven al elegir personaje. Base lista para futura tienda de personajes del perfil.
Máquina expendedora roja junto a la zona de compra: subfusil $1,200, escopeta $1,800, rifle $2,700, francotirador $3,500, munición $300, granada $250, botiquín $300, placa de armadura $350, reparar barricadas $600.
Barra de 5 espacios: 1 pistola, 2 arma principal, 3 granadas, 4 botiquines, 5 placas. Cambio con teclas 1-5 o ruedita del ratón. Clic usa el consumible seleccionado.
Personajes: Soldado equilibrado (100 vida), Explorador rápido (80 vida, velocidad x1.2, +48 balas), Tanque (150 vida, 50 armadura, velocidad x0.85).
Controles: WASD moverse, mouse mirar, Shift correr, Ctrl/C agacharse, Espacio saltar, clic izquierdo disparar/usar, clic derecho apuntar, R recargar, E o B tienda, Esc/P pausa.
Zombies y rondas
Normal, Corredor rápido, Bruto tanque, Saltador que salta en arco, Escupidor a distancia con estela radioactiva y Explosivo gordo verde radioactivo que estalla con partículas.
Jefe cada 5 rondas: gigante, embestida, golpe de suelo en área e invoca 3 corredores cada 18 s. Entra primero con mitad de escolta.
Rondas largas: 10 + 6 por ronda. Vida, velocidad, tope activo (máx. 24) y probabilidad de especiales escalan con la ronda y la presión.
Barra de vida flotante sobre cada zombie al recibir daño; en el Jefe siempre visible.
Banner rojo RONDA N al empezar (RONDA N - JEFE en ronda de Jefe) y verde RONDA N LOGRADA al completar.
Mapa
Pueblo pequeño estilo propio inspirado en referencias de mapas urbanos: 6 casas repetidas de dos pisos con textura real de revoque, ventanas tapadas con tablas y vidrios rotos, techo plano con borde, plaza central con helicóptero caído como cobertura, dos carros encendidos con fuego y luz parpadeante, barriles, sacos de arena, barreras de concreto y cajas. Noche con niebla, lluvia fina, farolas naranjas y luz verde en la máquina expendedora. Cuatro barricadas reparables en las entradas, zona de compra al sur y 8 spawns fuera del perímetro. Mapa de 52 x 52 m jugables.
Menú, pausa y perfil
Menú principal con JUGAR, AJUSTES (volumen y sensibilidad guardados), CONTROLES y SALIR. Música tranquila de Suno solo en el menú; en partida suena ambiente de viento y horda lejana.
JUGAR abre ELIGE TU PERSONAJE con puntos del perfil, y CREAR PARTIDA carga la escena con pantalla de cargando real (progreso de AsyncOperation).
Pausa con ajustes, reiniciar y volver al menú. Al morir: FIN DEL JUEGO con ronda, bajas y puntos, y pantalla roja progresiva según daño y vida.
Armas y efectos
Cinco armas hitscan con modelo 3D en primera persona, sonido propio por arma, trazadoras visibles, fogonazo con imagen, chispas de impacto, barra central de recarga y retroceso.
Partículas con pool: sangre, radioactivo, explosiones y humo. Pantalla roja al recibir daño, permanente bajo 55% de vida y latente bajo 30%.
Sonidos de disparos, recarga, zombies, barricadas, rondas, compra, curación y fin de juego con AudioManager y reserva de 16 AudioSource.
Optimización
Pooling de zombies (24), trazadoras y partículas. IA NavMesh con recálculo 4 veces por segundo y tope de activos.
Colliders simples, modelos low-poly, luces puntuales sin sombras, Animator con CullUpdateTransforms, raycast con buffer reutilizable.
Interfaz OnGUI escalada por resolución (UiScale, base 720p).
Estructura
Escenas: Assets/Scenes/Menu.unity (0) y Assets/Scenes/Juego.unity (1).
Hierarchy Juego: Jugador (CharacterController, PlayerController, WeaponController, PlayerHealth, ShopController, InventoryController) con Main Camera hija; MapaBootstrap (MapBootstrap + NavMeshSurface); ZombiePool; RoundDirector; Economia; GameManager; AudioManager; Directional Light.
Hierarchy Menu: Main Camera, MenuPrincipal (MainMenuController), AudioManager.
Assets por Resources: Audio (OGG por carpetas y musica.mp3), Armas (FBX), Efectos (fogonazo.png, humo.png), Texturas (pared.jpg, suelo.jpg, ventana.jpg, puerta.jpg, Sunny1 Skybox).
Assets y licencias
Zombies: FREE Low Poly Survivor + Zombie de Soresa Assets (itch.io), gratis para proyectos personales y comerciales; no revender ni redistribuir los assets. Por esta licencia el repositorio se pondrá privado al final del proyecto.
Sonidos: Zombie Apocalypse Sound Effects – 96 SFX de SdavGha (itch.io), uso en juegos gratuito/comercial, sin redistribuir los archivos.
Armas 3D: Low Poly Stylized Gun Pack de Cenji (itch.io), uso personal y comercial permitido.
Skybox de día Sunny1: paquete Skyboxes clásico de Unity que el autor ya tenía guardado (hoy el mapa usa noche; queda en el proyecto).
Texturas: ambientCG CC0 — Plaster003 (paredes), Asphalt033 (calle), Wood030 (puerta). Ventana tapada con tablas generada con IA para este proyecto. Fogonazo y humo generados por código.
Música del menú: generada con Suno para este proyecto.
Plan
Terminar y pulir las oleadas con este mapa. 2. Más mapas de rondas. 3. Modo HISTORIA como apartado en el menú: mundo abierto grande con personas, misiones, zonas de zombies atacando gente, tiendas de armería y comida, comida y agua, inventario pequeño con objetos de valor para vender, zonas peligrosas, minimapa con zonas libres y de oleadas, ayudar/limpiar/defender por zona e historia principal por planear. 4. Más zombies/personajes realistas, personajes comprables con puntos del perfil, optimización, build y pulido final.
Changelog
2026-12-20: [PASO 17] Pueblo de casas repetidas pulido a noche con lluvia: mapa 52 m, casas de dos pisos con textura real, ventanas tapadas con tablas, techo plano con borde, carros encendidos con fuego y luz parpadeante (FlickerLight), helicóptero caído, más obstáculos y lluvia fina.
2026-12-20: [PASO 16] Skybox Sunny1 de día tipo CS probado y corregida luz ambiente/niebla; después el mapa pasó a noche con lluvia en el PASO 17.
2026-12-20: [PASO 15] Ambiente de viento y horda en partida; música tranquila de Suno solo en el menú principal.
2026-12-20: [PASO 14] Sonidos de rondas, Jefe, barricadas, gruñidos, ataques y fin de juego.
2026-12-20: [PASO 13] Partículas de sangre/radioactivo/explosión, Explosivo gordo, trazadoras, fogonazo con imagen, barra de recarga y pantalla roja de daño.
2026-12-20: [PASO 12] Barra de 5 espacios con teclas 1-5 y ruedita; granadas, botiquines y placas guardables desde la tienda.
2026-12-20: [PASO 11] Pack de 96 sonidos importado, AudioManager, sonidos de armas y modelos 3D de las 5 armas en primera persona.
2026-12-20: [PASO 10] Modelo zombie real con animaciones caminar/correr/atacar/golpe/morir, segundo aspecto del pool e interfaz escalada por resolución.
2026-12-20: [PASO 9] Perfil permanente con puntos, 3 personajes, cargando real y banners de ronda.
2026-12-20: [PASO 8] Menú principal, pausa, ajustes y fin de juego.
2026-12-20: [PASO 7] Economía, máquina expendedora, tienda, rondas largas y barra de vida flotante en zombies.
2026-12-20: [PASO 6b] Jefe cada 5 rondas. [PASO 6] Director de rondas, Presión y Botín y especiales.
2026-12-20: [PASO 5] Zombie base con pooling y NavMesh. [PASO 4] Arma hitscan y catálogo. [PASO 3] Mapa prototipo, barricadas y NavMesh. [PASO 2] Jugador FPS. [PASO 1] Proyecto, escenas y estructura.