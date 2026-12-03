# The Valley of Lost Statues

**Autor:** Adrián Mira García  
**Curso:** 2025-2026  
**Grado:** Diseño y Desarrollo de Videojuegos - Universidad Rey Juan Carlos  
**Tipo de proyecto:** Trabajo Fin de Grado  
**Plataforma:** PC  
**Motor:** Unity  
**Lenguaje de programación:** C#  
**Herramientas 3D:** Blender, ProBuilder y Polybrush  
**Herramientas visuales:** Shader Graph, Visual Effect Graph y sistema de partículas de Unity  
**Herramientas de cámara y animación:** Cinemachine y Animation Rigging  
**Control de versiones:** Git y GitHub  

## Prototipo jugable

Desarrollé individualmente este prototipo 3D de aventura y exploración ambiental en C# y Unity como Trabajo de Fin de Grado en la Universidad Rey Juan Carlos.

[Descargar el prototipo para Windows en itch.io](https://adrianmira.itch.io/the-valley-of-lost-statues-prototype). Extrae el ZIP y ejecuta el archivo del juego desde la carpeta extraída. Los controles se detallan en la sección **Cómo jugar**.

## Mecánicas y programación en C#

- **Manipulación del entorno.** El sistema ITMS permite seleccionar, mover, rotar y encajar objetos para resolver puzles. El tirachinas sirve tanto para activar objetivos como para el combate.
- **Progresión.** Los puzles de manipulación, rayos de luz y dianas se combinan con plataformas, checkpoints, transiciones de escena y purificación de cristales. El Jabalí Guardián cierra el recorrido.
- **Estructura del código.** Apliqué programación orientada a objetos, con clases abstractas, herencia, encapsulación y polimorfismo. También utilicé máquinas de estados para organizar comportamientos y corrutinas de Unity para secuencias que se desarrollan en el tiempo.

El código propio se encuentra en [`Assets/_Project/Scripts`](valley-of-lost-statues/Assets/_Project/Scripts), organizado por sistemas como jugador, cámara, enemigos, jefe, entorno e interfaz.

## Game Design Document

Este documento resume la información principal de diseño de *Valley of Lost Statues*, un prototipo jugable desarrollado como Trabajo Fin de Grado. Su objetivo es presentar el concepto del juego, sus mecánicas principales, el contexto narrativo, la dirección artística y el contenido implementado en la versión actual del prototipo.


## 1. Concepto general

*Valley of Lost Statues* es un prototipo de aventura y exploración ambiental en tercera persona con perspectiva isométrica. El jugador controla a un explorador que se adentra en un valle afectado por una energía corrupta, donde debe superar obstáculos, resolver puzles, enfrentarse a criaturas hostiles y purificar cristales para restaurar progresivamente el entorno.

El prototipo se centra en una zona de bosque deteriorada, utilizada como sección representativa del juego completo. Esta zona permite mostrar una progresión jugable con inicio, desarrollo y cierre, desde el aprendizaje de las mecánicas principales hasta el enfrentamiento final contra el Jabalí Guardián.

El diseño del juego se apoya en tres pilares principales:

- **Exploración:** Observar el entorno para descubrir caminos, objetos útiles y posibles soluciones.
- **Resolución de puzles:** Manipular elementos del escenario, activar mecanismos y combinar herramientas como el ITMS o el tirachinas.
- **Purificación:** Restaurar cristales para avanzar y mostrar visualmente la recuperación del valle.

El combate cumple una función complementaria que sirve para introducir tensión y reforzar la presencia de la corrupción dentro del valle.


## 2. Género y experiencia buscada

El prototipo se sitúa dentro de la aventura de exploración ambiental, combinando puzles, plataformas en 3D y combate ligero.

La experiencia está pensada para jugadores interesados en títulos accesibles, visuales y centrados en la observación del entorno. El juego busca que el jugador avance interpretando el escenario, probando soluciones y entendiendo poco a poco cómo interactuar con los elementos disponibles.

La dificultad no se plantea como elevada, ya que las mecánicas se introducen de forma progresiva, aumentando poco a poco la complejidad mediante nuevas combinaciones. El apartado visual también funciona como apoyo a la lectura del nivel, utilizando formas simples, siluetas reconocibles y colores diferenciados para identificar caminos, obstáculos, enemigos, objetos interactivos y elementos importantes.

## 3. Contexto narrativo

La historia de *Valley of Lost Statues* se sitúa en un valle que, en otro tiempo, estuvo habitado por una comunidad vinculada a la naturaleza del lugar. Aunque el juego no concreta si sus habitantes desaparecieron, abandonaron la zona o se extinguieron con el paso del tiempo, esta ausencia sirve como punto de partida para construir un entorno marcado por el misterio y el deterioro.

Tras la desaparición de esa comunidad, el valle queda expuesto a una energía de origen desconocido que altera su equilibrio natural. Esta fuerza debilita la vegetación, corrompe los cristales repartidos por el territorio y genera criaturas hostiles vinculadas a ellos.

El protagonista llega al valle como explorador, atraído por un lugar abandonado y marcado por restos de antiguas civilizaciones. Su objetivo inicial no parte de una misión heroica clara, pero al avanzar por el bosque, superar obstáculos y descubrir los cristales corruptos, termina interviniendo en la recuperación del entorno.

El valle funciona como un elemento narrativo activo. Su estado visual comunica el conflicto principal y su transformación permite mostrar el impacto de las acciones del jugador sin depender de grandes bloques de texto o diálogos.


## 4. Dirección artística

El estilo visual del prototipo utiliza una estética *low-poly*, con formas simples y volúmenes claros. Esta decisión permite mantener una lectura visual limpia, facilita la identificación de caminos y objetos importantes y encaja con el alcance de un proyecto desarrollado de forma individual.

El valle se representa mediante un contraste entre dos estados:

- **Estado corrupto:** Predominan tonos morados, rosados y azulados, asociados a una energía oscura ajena al equilibrio natural del bosque. La atmósfera es apagada, con presencia de niebla y ausencia casi total de vegetación.
- **Estado purificado:** El entorno recupera colores más cercanos a la naturaleza, como verdes, marrones y amarillos. La vegetación vuelve a aparecer y la atmósfera se vuelve más limpia.

Este cambio visual funciona como recompensa directa para el jugador y refuerza la idea de que sus acciones tienen efecto sobre el entorno.


## 5. Protagonista

El protagonista se plantea como un explorador ágil que se adentra en un valle desconocido, representado mediante una figura más ligera y aventurera.

Al utilizar una cámara isométrica en tercera persona, el personaje necesita ser reconocible incluso cuando aparece alejado en pantalla. Para ello se trabaja una silueta clara, reforzada por varios elementos visuales:

- Una prenda verde alrededor de los hombros, similar a una túnica corta o capa.
- Una mochila pequeña situada en un lateral, evitando una apariencia demasiado pesada.
- Herramientas visibles integradas en el diseño del personaje.
- Una paleta de colores cercana al estado natural del valle.

El protagonista utiliza dos herramientas principales:

- **Tirachinas:** Permite atacar enemigos y activar o romper elementos concretos del escenario.
- **Gafas ITMS:** Permiten entrar en un modo especial de manipulación del entorno.


## 6. Mecánicas principales

### Movimiento

El jugador puede moverse por un entorno 3D con desniveles, plataformas y obstáculos. El salto permite alcanzar zonas elevadas o superar elementos del camino, mientras que el movimiento busca ser claro y cómodo, evitando que la navegación dependa de una precisión excesiva.

### Tirachinas

El tirachinas permite atacar a distancia e interactuar con ciertos elementos del escenario. Para usarlo, el jugador mantiene pulsado el clic izquierdo para apuntar y lo suelta para disparar.

Se utiliza tanto en situaciones de combate como en puzles donde el jugador debe activar objetivos, romper obstáculos o modificar el estado de mecanismos.

### Patada

La patada funciona como acción defensiva de corto alcance y permite empujar enemigos y generar espacio cuando el jugador se encuentra en peligro.

### ITMS

El ITMS (*Interactive Terrain Manipulation System*) es una de las herramientas principales del prototipo. Se presenta como un modo especial donde el jugador puede manipular objetos concretos del escenario.

Durante este modo, el jugador puede:

- Seleccionar objetos manipulables.
- Mover objetos por el entorno.
- Rotar objetos para modificar su orientación.
- Encajar objetos en puntos concretos mediante **SnapPoints**.
- Ajustar la cámara para observar mejor el escenario.
- Resetear la posición de un objeto seleccionado.

El ITMS se utiliza principalmente para resolver puzles ambientales, abrir caminos, alcanzar nuevas zonas o completar mecanismos.

### Purificación

La purificación conecta el avance del jugador con la recuperación del valle. Cada cristal funciona como objetivo principal de una zona y al purificarlo, se completa el tramo jugable correspondiente y se activa la transformación visual del entorno.

El proceso no es instantáneo porque el jugador debe permanecer cerca del cristal mientras avanza la purificación. Si se aleja antes de completarla, el progreso se va reduciendo.


## 7. Puzles

Los puzles están integrados en el recorrido del nivel y no se presentan como desafíos aislados. Su función es organizar el avance del jugador y obligarle a observar el entorno, entender las herramientas disponibles y aplicar una solución.

En el prototipo aparecen varios tipos de puzles:

### Puzles de manipulación de objetos

Están relacionados con el uso del ITMS. El jugador debe mover, rotar o colocar objetos para modificar la disposición del escenario. Algunos de estos puzles se apoyan en **SnapPoints**, que permiten encajar objetos en posiciones concretas cuando cumplen las condiciones necesarias.

### Puzles de rayos de luz

Se basan en redirigir un haz luminoso hasta un receptor. Para resolverlos, el jugador debe observar la trayectoria del rayo, modificar la posición u orientación de ciertos elementos y comprobar cómo cambia el recorrido de la luz.

### Puzles de objetivos o dianas

Utilizan el tirachinas como herramienta de interacción. El jugador debe impactar elementos concretos del escenario para activar mecanismos, destruir objetos o provocar una reacción dentro del nivel.


## 8. Enemigos

Los enemigos se diseñan como criaturas alteradas por el estado corrupto del valle. Su presencia dificulta el acceso a los cristales y obliga al jugador a gestionar el combate antes de completar la purificación.

El diseño visual de los enemigos utiliza tonos morados y máscaras como elemento común. Estas máscaras ayudan a unificar su identidad dentro del prototipo y también tienen una función jugable porque los enemigos pueden refugiarse temporalmente en ellas cuando reciben suficiente daño.

Dentro del prototipo existen comportamientos diferenciados:

- **Enemigo estándar:** Comportamiento equilibrado entre protección del cristal y ataque al jugador.
- **Enemigo atacante:** Orientado a perseguir y presionar al jugador.
- **Enemigo defensor:** Centrado en proteger el cristal y bloquear el acceso a la zona de purificación.


## 9. Jabalí Guardián

El Jabalí Guardián funciona como enfrentamiento final del prototipo. Es una criatura de mayor tamaño vinculada a un cristal final de proporciones superiores al resto, lo que justifica su fuerza y peligrosidad dentro del contexto del juego.

Su acción principal es la embestida, donde El Jabalí Guardián detecta al jugador, se orienta hacia su posición y carga en línea recta. El enfrentamiento no se resuelve mediante daño directo, sino provocando que el Jabalí choque contra obstáculos del escenario.

Cuando el Jabalí Guardián queda aturdido el jugador puede acercarse al cristal final y avanzar en su purificación. De esta forma, el combate combina lectura del escenario, esquiva, uso de obstáculos y purificación.


## 10. Diseño de niveles

El prototipo está estructurado en tres niveles que muestran una progresión sencilla:

### Nivel 1

Introduce las mecánicas principales de forma guiada. El jugador aprende a moverse, saltar, utilizar el tirachinas, manipular objetos con el ITMS y comprender la relación entre obstáculos, puzles y purificación.

### Nivel 2

Combina las mecánicas aprendidas en situaciones más amplias. El jugador debe aplicar movimiento, tirachinas, ITMS y lectura visual del escenario para resolver puzles más elaborados y avanzar hasta el cristal de la zona.

### Nivel 3

Funciona como cierre del prototipo mediante el enfrentamiento contra el Jabalí Guardián. El nivel se organiza alrededor de una arena donde el jugador debe esquivar embestidas, utilizar obstáculos destructibles y purificar el cristal final durante las ventanas de oportunidad.


## 11. Cómo jugar

### Controles del jugador

| Acción | Tecla / entrada |
|---|---|
| Mover personaje | W / A / S / D |
| Saltar | Barra espaciadora |
| Apuntar con tirachinas | Mantener clic izquierdo |
| Disparar tirachinas | Soltar clic izquierdo |
| Patada | Clic derecho |
| Activar ITMS | I |

### Controles en modo ITMS

| Acción | Tecla / entrada |
|---|---|
| Seleccionar objeto | Clic izquierdo |
| Resetear posición | Clic derecho |
| Rotar objeto | Rueda del ratón |
| Rotar cámara | W / A / S / D |
| Zoom | E / Q |
| Mirar / mover cursor | Cursor del ratón |
| Salir del modo ITMS | I |

### Objetivo del jugador

El objetivo principal es avanzar por el bosque, resolver los obstáculos de cada zona y purificar los cristales corruptos. Cada cristal purificado transforma visualmente el entorno y permite continuar el recorrido.

En el nivel final, el jugador debe enfrentarse al Jabalí Guardián, provocar que choque contra obstáculos y aprovechar sus momentos de aturdimiento para completar la purificación del cristal final.


## 12. Estado del prototipo

El prototipo actual incluye:

- Zona de bosque jugable.
- Tres niveles conectados mediante progresión.
- Movimiento en 3D y salto.
- Sistema de tirachinas.
- Patada defensiva.
- Sistema ITMS para manipular objetos.
- Puzles de manipulación, rayos de luz y objetivos.
- Sistema de purificación de cristales.
- Transformación visual del entorno.
- Enemigos con comportamientos diferenciados.
- Enfrentamiento final contra el Jabalí Guardián.
- Interfaz reducida y feedback visual integrado.
- Menú de pausa, checkpoints y transición entre escenas.


## 13. Trabajo futuro

El prototipo funciona como una base jugable sobre la que se podrían desarrollar futuras versiones. Algunas posibles líneas de ampliación son:

- Recuperar la idea de las estatuas guardianas como elementos visuales y narrativos vinculados a la purificación.
- Ampliar el valle con nuevas zonas más allá del bosque.
- Añadir más tipos de enemigos y comportamientos.
- Desarrollar nuevos enfrentamientos finales.
- Ampliar la transformación del ecosistema con fauna, sonido ambiental y más variaciones visuales.
- Mejorar la optimización y la estructura interna de algunos sistemas.
- Incorporar más puzles y herramientas de interacción.
- Pulir animaciones, cámara, feedback visual y ritmo de los niveles.


## 14. Referentes

El diseño del prototipo toma como referencia varios juegos centrados en la exploración, la narrativa ambiental y la interacción con el entorno:

- *Journey*, por el uso del entorno como elemento narrativo y la importancia de la atmósfera.
- *RiME*, por la integración de puzles dentro del escenario y la lectura visual del entorno.
- *The Legend of Zelda: Breath of the Wild*, por la interacción con elementos del mundo y la resolución de situaciones mediante herramientas del jugador.


## 15. Créditos y contenido de terceros

Este proyecto utiliza algunos recursos y herramientas externas, respetando sus condiciones de uso y reconociendo su autoría correspondiente.

### Texturas

- **Handpainted Grass & Ground Textures FREE - Top-Down RPG Terrain Tool**  
  Texturas utilizadas como apoyo para algunas superficies del terreno del prototipo.  
  Disponible en Unity Asset Store:  
  https://assetstore.unity.com/packages/2d/textures-materials/nature/handpainted-grass-ground-textures-free-top-down-rpg-terrain-tool-187634

### Herramientas auxiliares

- **ShaderGraphToPNG**  
  Herramienta utilizada para generar capturas de pantalla de grafos de Shader Graph.  
  Repositorio original:  
  https://github.com/Cyanilux/ShaderGraphToPNG

Los recursos externos mencionados pertenecen a sus respectivos autores y se utilizan únicamente como parte del desarrollo y documentación del prototipo.

> Nota: la licencia del repositorio se aplica únicamente al contenido propio del proyecto. Los recursos y herramientas de terceros mantienen sus propias licencias y condiciones de uso.
