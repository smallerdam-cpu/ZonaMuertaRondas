Zona Muerta: Rondas
FPS de zombies por rondas en Unity 2022.3.62f3, PC primero. Dinámica propia Presión y Botín: cada baja paga dinero y puntos, la racha sube el multiplicador de botín hasta x2 pero también la presión de la horda (spawns más rápidos y más especiales). Mapa, nombres y diseño propios; assets externos con licencia libre anotados abajo.
Cómo se juega
Sobrevive rondas en un pueblo de noche con lluvia. Entre rondas hay 15 s de descanso de compra; la tienda aparece lejos del jugador y una flecha verde con la distancia guía hasta ella. La tienda también abre a media ronda.
Dinero inicial $800. Baja normal $60 y 100 puntos, headshot +$40 y +50, especial $250 y 300, Jefe $1,500 y 2,000, todo multiplicado por Presión y Botín. Fin de ronda: $500 + $50 por ronda y 250 + 25 por ronda en puntos.
Los puntos también se suman al perfil permanente y se ven al elegir personaje. Base lista para futura tienda de personajes del perfil.
Máquina expendedora roja (se mueve a la esquina más lejana al terminar cada ronda): subfusil $1,200, escopeta $1,800, rifle $2,700, francotirador $3,500, munición $300, granada $250, botiquín $300, placa de armadura $350, reparar barricadas $600.
Barra de 5 espacios: 1 pistola, 2 arma principal, 3 granadas, 4 botiquines, 5 placas. Cambio con teclas 1-5 o ruedita del ratón. Clic usa el consumible seleccionado.
Personajes: Soldado equilibrado (100 vida), Explorador rápido (80 vida, velocidad x1.2, +48 balas), Tanque (150 vida, 50 armadura, velocidad x0.85).
Controles: WASD moverse, mouse mirar, Shift correr, Ctrl/C agacharse, Espacio saltar, clic izquierdo disparar/usar, clic derecho apuntar, R recargar, F admirar el arma, E o B tienda, Esc/P pausa.
Zombies y rondas
Modelos Polyy.AI CC0 por tipo: 5 aspectos normales, Corredor, Explosivo gordo y Bruto/Jefe, con Avatar Humanoid propio para reusar las animaciones.
Normal, Corredor rápido, Bruto tanque, Saltador que salta en arco, Escupidor a distancia con estela radioactiva y Explosivo gordo verde radioactivo que estalla con partículas.
Jefe cada 5 rondas: gigante, embestida, golpe de suelo en área e invoca 3 corredores cada 18 s. Entra primero con mitad de escolta.
Rondas largas: 10 + 6 por ronda. Vida, velocidad, tope activo (máx. 24) y probabilidad de especiales escalan con la ronda y la presión.
Sin barra de vida: números de daño rojos flotantes (cabeza más grandes) y puntos de baja amarillos al centro.
Banner rojo RONDA N al empezar (RONDA N - JEFE en ronda de Jefe) y verde RONDA N LOGRADA al completar.
Mapa
Pueblo estilo propio inspirado en referencias de mapas urbanos: avenida central, 10 casas de dos pisos con porche, chimenea, tanque, clima y escombros, callejones de 6 m entre casas y 4 edificios grandes de 12 a 18 m en las esquinas con ventanas encendidas. Helicóptero caído como cobertura, carros con humo que explotan a disparos y quedan en fuego, tambores rojos explosivos en cadena, sacos de arena, barreras y cajas. Noche con cielo de estrellas, niebla, lluvia fina y farolas naranjas. Cuatro barricadas reparables en las entradas y 8 spawns fuera del perímetro. Mapa de 76 x 76 m jugables.
Menú, pausa y perfil
Menú principal con JUGAR, AJUSTES (volumen y sensibilidad guardados), CONTROLES y SALIR. Música tranquila de Suno solo en el menú; en partida suena ambiente de viento y horda lejana.
JUGAR abre ELIGE TU PERSONAJE con puntos del perfil, y CREAR PARTIDA carga la escena con pantalla de cargando real (progreso de AsyncOperation).
Pausa con ajustes, reiniciar y volver al menú. Al morir: FIN DEL JUEGO con ronda, bajas y puntos, y pantalla roja progresiva según daño y vida.
Armas y efectos
Cinco armas hitscan con modelo 3D y brazos en primera persona (cámara exclusiva del arma, no traspasa paredes), sonido propio por arma, trazadoras visibles, fogonazo con imagen, chispas de impacto, barra central de recarga, retroceso y animaciones procedurales de recarga, granada, curación, placa y admirar el arma con F. Tienda estilo catálogo con iconos de armas.
Partículas con pool: sangre, radioactivo, explosiones y humo. Pantalla roja al recibir daño, permanente bajo 55% de vida y latente bajo 30%.
Sonidos de disparos, recarga, zombies, barricadas, rondas, compra, curación y fin de juego con AudioManager y reserva de 16 AudioSource.
Optimización
Pooling de zombies (24), trazadoras y partículas. IA NavMesh con recálculo 4 veces por segundo y tope de activos.
Materiales y texturas del mapa compartidos con caché, static batching en casas/edificios, sombras solo hasta 38 m, máximo 2 luces por píxel y detalles chicos sin proyectar sombra.
Colliders simples, modelos low-poly, luces puntuales sin sombras, Animator con CullUpdateTransforms, raycast con buffer reutilizable.
Interfaz OnGUI escalada por resolución (UiScale, base 720p).
Estructura
Escenas: Assets/Scenes/Menu.unity (0) y Assets/Scenes/Juego.unity (1).
Hierarchy Juego: Jugador (CharacterController, PlayerController, WeaponController, PlayerHealth, ShopController, InventoryController) con Main Camera hija; MapaBootstrap (MapBootstrap + NavMeshSurface); ZombiePool; RoundDirector; Economia; GameManager; AudioManager; Directional Light.
Hierarchy Menu: Main Camera, MenuPrincipal (MainMenuController), AudioManager.
Assets por Resources: Audio (OGG por carpetas y musica.mp3), Armas (FBX), Efectos (fogonazo.png, humo.png), Texturas (pared.jpg, suelo.jpg, ventana.jpg, puerta.jpg, tambor.jpg, Sunny1 y StarryNight Skybox). Modelos: Assets/Models/ZombiesPolyy (GLB) y fuego Assets/Vefects/Free Fire VFX.
Assets y licencias
Zombies actuales: 3D Zombies Pack de Polyy.AI (itch.io), CC0. Avatar Humanoid creado con script de Editor propio (CrearAvatarHumanoide) mapeando huesos Mixamo.
Zombies anteriores: FREE Low Poly Survivor + Zombie de Soresa Assets (itch.io), gratis para proyectos personales y comerciales; no revender ni redistribuir los assets. Por esta licencia el repositorio se pondrá privado al final del proyecto.
Fuego de carros: Free Fire VFX de Vefects (Unity Asset Store, gratis, Built-in).
Puerta vieja y tambor rojo: texturas generadas para este proyecto.
Sonidos: Zombie Apocalypse Sound Effects – 96 SFX de SdavGha (itch.io), uso en juegos gratuito/comercial, sin redistribuir los archivos.
Armas 3D: Low Poly Stylized Gun Pack de Cenji (itch.io), uso personal y comercial permitido.
Skybox de día Sunny1: paquete Skyboxes clásico de Unity que el autor ya tenía guardado (hoy el mapa usa noche; queda en el proyecto).
Texturas: ambientCG CC0 — Plaster003 (paredes), Asphalt033 (calle), Wood030 (puerta). Ventana tapada con tablas generada con IA para este proyecto. Fogonazo y humo generados por código.
Música del menú: generada con Suno para este proyecto.
Plan
Terminar y pulir las oleadas con este mapa. 2. Más mapas de rondas. 3. Modo HISTORIA como apartado en el menú: mundo abierto grande con personas, misiones, zonas de zombies atacando gente, tiendas de armería y comida, comida y agua, inventario pequeño con objetos de valor para vender, zonas peligrosas, minimapa con zonas libres y de oleadas, ayudar/limpiar/defender por zona e historia principal por planear. 4. Más zombies/personajes realistas, personajes comprables con puntos del perfil, optimización, build y pulido final.
Changelog
2026-12-22: [REFACTOR] Mejoras de estabilidad fusionadas a main (0f4d5d9): pooling de zombies devuelto tras morir, explosiones sin daño doble, caché de estilos GUI e iconos, materiales compartidos de partículas, PlayerPrefs diferido y fixes de tienda y arma.
2026-12-22: [PASO 49] Menú Oleadas reordenado: mapa Pueblo grande con imagen capturada del editor, dificultad en tarjetas a la derecha, Mapa 2/3 próximamente y selector de personaje en ventana propia.
2026-12-22: [PASO 46-48] Herramienta de editor PrevisualizarMapa: ver el mapa sin Play y capturar su imagen para la tarjeta Pueblo (Assets/Resources/Mapas/pueblo.png); no entra al juego.
2026-12-22: [PASO 44-45] Brazos en primera persona con manga y manos, animaciones procedurales de recarga, granada, curación y placa (los dos brazos suben al centro) y admirar el arma con F.
2026-12-22: [PASO 42-43] Fix pose T en Bruto/Jefe y especiales: Animator del modelo activo y Avatar de respaldo con aviso si falta o es inválido.
2026-12-21: [PASO 40-41] Tienda estilo catálogo con iconos de armas (Assets/Resources/Iconos), códigos y precios; fix warning CS0414 del login.
2026-12-21: [PASO 39] Cámara exclusiva del arma en primera persona: ya no traspasa casas, helicóptero ni paredes.
2026-12-21: [PASO 35-38] Sin barra de vida en zombies: números de daño rojos flotantes (cabeza más grandes) y puntos de baja amarillos al centro tipo arcade; pausa en tarjetas igual que el menú principal; sesión activa al volver al menú desde pausa o muerte, login solo al abrir el juego; destello de explosión sin error al cambiar de escena.
2026-12-21: [PASO 31-34] Login local con usuario y contraseña (hash SHA256, Windows y navegador), Crear usuario / Ingresar según exista cuenta, carga de sesión y barra de usuario con puntos del perfil y dinero de historia; pausa y fin de juego con estilo del menú.
2026-12-21: [PASO 30] Modelos mate sin brillo, niebla cerrada 8-42 m, tienda oscura estilo menú, granada ovalada con tapa y palanca, y textura de sangre para partículas.
2026-12-21: [PASO 29] Gráficos con identidad: materiales mate sin especular, luna fría débil, niebla más cerrada, farolas suaves y viñeta cinematográfica.
2026-12-21: [PASO 28] Pantalla de carga centrada con mínimo de 2.8 s, avance suave y consejos.
2026-12-21: [PASO 26-27] Intro del helicóptero: sonido de choque, mirada que se desvanece, ojo que abre suave, jugador bloqueado ~3.6 s y después RONDA 1.
2026-12-21: [PASO 25] Menú principal en tarjetas oscuras con acento rojo: Modo Historia próximamente (mundo abierto, crear/cargar), Oleadas con menú propio de dificultad Fácil/Normal/Pesadilla con efecto real, mapa Pueblo (Mapa 2 y 3 próximamente), personaje e iniciar; Configuración y Tienda del perfil.
2026-12-21: [PASO 24] Optimización de sombras y luces: shadow distance 38 m, 2 luces por píxel y detalles sin proyectar sombra.
2026-12-21: [PASO 23] Optimización del mapa: materiales/texturas compartidos con caché, static batching y estilos GUI cacheados.
2026-12-21: [PASO 22] Mapa grande 76 x 76 m con avenida, callejones, 10 casas y 4 edificios de esquina; spawners y barricadas al nuevo perímetro; tienda lejos que se mueve cada ronda con flecha guía y distancia.
2026-12-21: [PASO 21] Casas mejoradas por código: zócalo, franja entre pisos, cornisa, porche con postes, ventanas laterales, clima, tubo, chimenea, tanque, escombros y puerta de madera vieja. Se probó y descartó una casa modelada en SketchUp.
2026-12-21: [PASO 20] Free Fire VFX de Vefects como fuego de carros, material de partículas transparente (sin cuadrados) y skybox nocturno de estrellas.
2026-12-21: [PASO 19] Explosiones reales con daño en área, tambores rojos explosivos en cadena y carros con humo que explotan y quedan en fuego.
2026-12-21: [PASO 18] Zombies Polyy.AI CC0: 8 modelos GLB con glTFast, Avatar Humanoid por script de Editor y pool por tipo.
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