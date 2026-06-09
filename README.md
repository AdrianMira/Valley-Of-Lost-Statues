# tfg-valley-of-lost-statues

# Game Design Document (GDD) - The

# Valley of Lost Statues

**Autor:** Adrián Mira García

# Curso: 2025-2026 | Grado en Diseño y Desarrollo de Videojuegos - URJC


## 1. Introducción

El presente documento, Game Design Document (GDD), tiene como propósito
detallar los aspectos conceptuales, técnicos y artísticos del proyecto _The Valley of
Lost Statues_ , desarrollado como Trabajo Fin de Grado en Diseño y Desarrollo de
Videojuegos por Adrián Mira García durante el curso 2025-2026 en la Universidad
Rey Juan Carlos.
El objetivo principal del documento es definir de forma estructurada todos los
elementos que conforman el proyecto, desde la idea conceptual hasta su
implementación técnica en el prototipo jugable. Además, el GDD busca mostrar la
coherencia entre las decisiones de diseño, la narrativa ambiental y los sistemas
técnicos utilizados.
**Resumen del proyecto:**
_The Valley of Lost Statues_ es un videojuego de aventura y exploración ambiental
con elementos de puzzle y combate ligero, ambientado en un valle corrompido por
una energía maldita. El jugador asume el papel de un explorador cuya misión es
purificar los cristales del entorno para restaurar la vida del valle. A través de la
exploración, la resolución de puzzles y la interacción con el entorno, el jugador

## experimenta una narrativa centrada en la transformación del mundo.


## 2. Información General

### 2.1. Género del juego

_The Valley of Lost Statues_ pertenece al género de aventura y exploración
ambiental, combinando mecánicas de desplazamiento libre, resolución de puzzles
físicos mediante objetos del entorno y combate ligero contra criaturas corrompidas.
El énfasis se centra en la atmósfera, la narrativa ambiental y la recompensa visual
derivada de las acciones del jugador, más que en la acción directa o la progresión
numérica.

### 2.2. Público objetivo

El juego está dirigido a jugadores que disfrutan de experiencias contemplativas
y narrativas, donde la exploración y la ambientación tienen un papel fundamental.
El público objetivo abarca:

- Jugadores de entre 16 y 35 años, con interés en títulos de exploración,
simbolismo ambiental y puzzles.
- Aficionados a juegos como _Journey_ , _Rime_ , _The Legend of Zelda: Breath of the
Wild_ o _Abzû_.
- Personas interesadas en experiencias inmersivas y sensoriales, donde la
emocionalidad visual y el descubrimiento progresivo del entorno son el motor
principal.

### 2.3. Plataformas y herramientas

**Plataforma principal:** PC (Windows)
**Motor de desarrollo:** Unity (C#)
**Herramientas complementarias:**

- Blender: Modelado 3D, rigging y exportación de assets.
- Adobe Photoshop: Creación de texturas, concept art y diseño 2D.
- Shader Graph (Unity): Implementación de efectos visuales y shaders.


- Audacity: Edición de audio ambiental y efectos sonoros.
- Git y GitHub: Control de versiones del proyecto.


## 3. Concepto Central

### 3.1. Resumen

_The Valley of Lost Statues_ es un juego de aventura y exploración ambiental con
elementos de puzzle y combate ligero, ambientado en un valle que ha sido
corrompido por una energía petrificante. El jugador encarna a un joven geólogo e
investigador de fenómenos extraños, cuya curiosidad y vocación científica lo llevan a
adentrarse en el valle con el objetivo de restaurar su equilibrio natural.
A lo largo del juego, el jugador explora el valle, resuelve puzzles y se enfrenta a
criaturas corrompidas que protegen los cristales. Al interactuar con estos cristales
mediante su equipo especializado, puede despertar las estatuas que funcionan como
guardianes, restaurando la vida del entorno y desbloqueando la armonía perdida del
valle.
El core loop del juego se basa en la exploración del entorno, la resolución de
acertijos, la activación de cristales y la revitalización de cada área, generando una
progresión natural que combina descubrimiento, desafío y recompensa visual y
sonora.

### 3.2. Historia / Lore

Hace siglos, el valle fue un lugar sagrado conocido como el Valle de las Estatuas
Dormidas. Sus antiguos pobladores construyeron enormes estatuas que servían
como guardianes de un fenómeno natural muy especial: una energía capaz de
petrificar temporalmente la flora y la fauna. Estas estatuas no eran meras
decoraciones; absorbían la energía negativa y mantenían el equilibrio del valle,
protegiendo su ecosistema y asegurando que la vida pudiera desarrollarse con
normalidad.
Con el paso del tiempo, los pobladores abandonaron el valle y dejaron que la
naturaleza siguiera su curso. Sin la presencia de los humanos y la activación


constante de las estatuas, estas comenzaron a hundirse lentamente en el suelo. Al
perder su capacidad de controlar la energía, el valle quedó parcialmente petrificado,
y surgieron zonas donde nada crecía ni sobrevivía, convirtiéndose en áreas inertes y
silenciosas.
Las estatuas representan protección, memoria y equilibrio del valle. El jugador,
al restaurarlas mediante la activación de los cristales, devuelve la armonía al
entorno y revela los secretos que el valle ha acumulado a lo largo del tiempo. Esta
mecánica de purificación no solo tiene un impacto visual y sonoro, sino que también
refuerza la sensación de que cada acción del jugador contribuye de manera tangible
a la recuperación del ecosistema.

### 3.3. Protagonista y equipo

El protagonista es un joven geólogo e investigador, curioso, metódico y
aventurero, cuyo enfoque no es heroico ni épico, sino científico y exploratorio. Su
objetivo no es derrotar a un villano, sino comprender la causa de la petrificación y
restaurar la vida del valle.
Para cumplir su misión, dispone de un equipo sencillo pero funcional,
compuesto por:

- **Mochila:** Para transportar objetos y mantener herramientas básicas a mano.
- **Tirachinas:** Herramienta principal de interacción con enemigos y objetos del
entorno.
- **ITMS (Interactive Terrain Mapping System):** Dispositivo que permite
medir, analizar y manipular la energía petrificante de estatuas y cristales,
integrándose con el HUD y los puzzles del juego.

### 3.4. Objetivo final

El objetivo del juego es claro y lineal: **activar los cristales → despertar las
estatuas → restaurar el valle**. Cada acción sigue esta progresión narrativa y


jugable, proporcionando una experiencia intuitiva y satisfactoria, donde el impacto
del jugador sobre el entorno es tangible y gratificante.

### 3.5. Diseño de niveles

El diseño de niveles sigue un esquema lineal con zonas conectadas, donde el
jugador debe avanzar hacia los bosses atravesando distintos puzzles y obstáculos
ambientales. Cada nivel combina exploración y resolución de acertijos, utilizando
elementos del terreno, estatuas y cristales de manera coherente con la narrativa.
La progresión visual y sonora refuerza el sentido de avance: conforme el
jugador resuelve los desafíos, el valle recupera su vitalidad. Cada área funciona como
una pieza única del valle, con los bosses actuando como hitos de progreso, sin

## recurrir a modularidad forzada.


## 4. Jugabilidad

### 4.1. Perspectiva y cámara

_The Valley of Lost Statues_ se desarrolla con una vista isométrica en 3D,
permitiendo al jugador apreciar el entorno completo y los elementos interactivos
desde una perspectiva elevada.

### 4.2. Mecánicas del personaje

El jugador controla al protagonista con movimiento libre en tercera persona,
pudiendo recorrer, explorar y superar obstáculos naturales. Las mecánicas
principales incluyen:

- **Movimiento y salto:** El personaje puede moverse en todas las direcciones. El
salto permite superar pequeñas superficies u obstáculos, ofreciendo verticalidad y
acceso a zonas inaccesibles.
- **Uso del tirachinas:** Sirve para enfrentarse a enemigos y activar elementos
del entorno. Al mantener pulsado el botón de disparo, la tensión aumenta,
incrementando alcance y precisión. Mientras se apunta, el jugador no puede saltar ni
dar patadas, pero sí moverse para ajustar el ángulo.
- **Patada:** Sirve para alejar enemigos o interactuar con objetos, empujando
elementos o activando mecanismos cercanos. No se puede usar mientras se apunta
con el tirachinas.
**Sistema de estados del personaje:**
- Andar / Explorar: Movimiento libre y salto.
- Apuntar con tirachinas: Permite movimiento mientras se ajusta el tiro,
restringiendo salto y patada.
- Dar patada: Interacción física con enemigos u objetos.

### 4.3. Interactive Terrain Manipulation System (ITMS)


**Concepto general:** Permite manipular objetos del entorno para resolver
puzzles, superar obstáculos o crear caminos temporales. Ofrece control limitado
pero guiado, manteniendo libertad dentro de las reglas.
**Modo de funcionamiento:**

- Activación: Solo en zonas seguras, sin enemigos cercanos.
- Movimiento de objetos: Apilables para escaleras improvisadas, rotables para
orientar estatuas.
- Snapping: Objetos encajan automáticamente en posiciones predefinidas si
están correctamente orientados.
- Restricciones: No todos los objetos son movibles; algunas interacciones
requieren pasos adicionales.
**Tipos de puzzles:** Colocación de objetos, apilamiento, construcción de caminos

## o puentes, orientación de objetos y encaje de piezas.


## 4.4. Bosses

Los bosses representan manifestaciones de la energía corrompida del valle. Son
obstáculos dinámicos que impiden la purificación de los cristales hasta que el
jugador interactúa estratégicamente.

### 4.4.1. Jabalí Guardián (Bosque)

**Naturaleza:** Criatura terrestre corrompida, representa fuerza bruta y agresión
natural.
**Apariencia:** Jabalí con placas de piedra y vetas de energía oscura; colmillos
parcialmente cristalizados.
**Comportamiento:** Patrulla zona cercana al cristal, embiste rocas y obstáculos.
**Forma de noquear:** Usar objetos del entorno para desorientarlo; aprovechar
momentos de aturdimiento para purificar el cristaal.

### 4.4.2. Gran Ave (Montaña)

**Naturaleza:** Ser aéreo que simboliza energía descontrolada en alturas.
**Apariencia:** Ave majestuosa, parcialmente petrificada, plumas con vetas de
energía oscura y translúcidas.
**Comportamiento:** Desplazamiento rápido y ráfagas de viento que alteran la
movilidad del jugador.
**Forma de noquear:** Aturdir con tirachinas, usando tensión prolongada y
posicionamiento estratégico para abrir ventana de purificación.

### 4.4.3. Sombra Acuática (Río)

**Naturaleza:** Ser ligado a la energía petrificante de corrientes del valle.
**Apariencia:** Criatura acuática estilizada, oscura y translúcida, formas fluidas
que cambian constantemente.
**Comportamiento:** Saltos estratégicos generando ondas expansivas; patrón
anticipable.


**Forma de noquear:** Anticipar saltos y usar objetos/entorno para protegerse;

## el tercer salto deja abierta la purificación del cristal.


## 6. Estilo Visual y Artístico

### 6.1. Estética e Inspiración

Estilo low-poly con cell shading, de corte cartoon, claridad visual y efectos de
shaders sobre follaje y naturaleza.
Inspiración en:

- _Journey_ : Paisajes desérticos amplios y sensación de descubrimiento.
- _The Legend of Zelda: Breath of the Wild_ : Interacción con entorno y colores
saturados.
- _Rime_ : Narrativa ambiental sin diálogos.
- _Moonlightwr 2_ : Siluetas simples y coherencia low-poly cartoon.

### 6.2. Escenario

**Estado inicial:** Paleta complementaria al personaje (amarillento y morado),
lagos rojizos, rocas, árboles secos, vegetación escasa, fauna petrificada.
**Estado restaurado:** Colores verdes y azules, ríos cristalinos, vegetación y
fauna activas, feedback visual y sonoro del impacto del jugador.

### 6.3. Personaje

Protagonista simple, reconocible, estilo cartoon low-poly.
**Equipamiento:** Tirachinas, ITMS, mochila.
**Animaciones:** Exploración, salto, uso del ITMS y tirachinas.

### 6.4. Narrativa Ambiental

Narrativa transmitida por evolución del mundo:

- **Visual:** Cristales purificados transforman entorno.
- **Sonoro:** Música pasa de tonos melancólicos a optimistas; sonidos de fauna y
viento.


- **Feedback directo:** Transformaciones visibles y coherentes con acciones del
jugador.

## 7. Prototipo TFG – Zona Bosque

**Contenido del prototipo:**

1. Escenario bosque funcional.
2. Puzzle de estatuas con ITMS.
3. Interacción con antorchas.
4. Combate básico.
5. Enemigo estándar con IA simple.
6. Boss “Jabalí Guardián”.
7. Sistema de daño y reinicio.
8. Feedback visual y sonoro tras purificación.
**Objetivo Técnico:** Demostrar diseño modular, implementación del gameplay
principal y sistema de purificación como core mechanic.


