<p align="center">
  <a href="CHANGELOG.md">English</a> · <b>Español</b>
</p>

# Historial de cambios

Todos los cambios importantes de Promoria se documentan en este archivo.

El formato se basa en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/)
y este proyecto sigue el [Versionado Semántico](https://semver.org/lang/es/).

## [0.7.0] - 2026-12-01

Exportaciones más rápidas y vídeos de la duración que quieras.

### Añadido

- **Exportar con la tarjeta gráfica**: Promoria comprueba si el codificador de NVIDIA (NVENC), AMD (AMF) o Intel
  (Quick Sync) del PC funciona y lo usa, lo que suele ser varias veces más rápido, sobre todo a 60 fps. Si la
  tarjeta falla con algún vídeo, se exporta con el procesador sin hacer nada. Se puede desactivar en Ajustes → General.
- **Duración total**: elige 15, 30, 45, 60 o 90 segundos y Promoria reparte el tiempo entre las escenas, dando a cada
  una al menos el tiempo de leer su texto y de hacer zoom, y más a las capturas que a las escenas de solo texto.

## [0.6.0] - 2026-12-01

Herramientas para que cada vídeo salga bien antes de publicarlo.

### Añadido

- **Rellenar desde GitHub**: pega la dirección de tu repositorio en Enlace y Promoria rellena el nombre, la
  descripción y el enlace de la app, encuentra el logo entre las imágenes del repositorio y toma su color.
- **Revisión antes de exportar**: Promoria avisa de escenas sin texto o con demasiado para leer, capturas que se
  verán borrosas, vídeos verticales o cuadrados de más de 3 minutos (que en YouTube ya no son Shorts), y de que
  falte el nombre, el logo o el enlace final. Puedes seguir editando o exportar igualmente.
- **Duplicar escena** con su botón o Ctrl+D, para enseñar la misma pantalla con otro texto u otro zoom.
- **Recortar capturas**: quédate solo con la parte que quieras. El recorte se guarda como imagen nueva y las
  zonas de enfoque se mueven con él.

### Cambiado

- **Tu propio archivo de música ahora suena en la vista previa**, y suena igual que en el vídeo exportado: se
  repite si es más corto que el vídeo, se desvanece al final, se iguala de volumen como la música compuesta y baja
  mientras habla la voz.
- Los botones para cambiar la imagen, recortarla y marcar las zonas de enfoque caben en dos filas.

## [0.5.0] - 2026-11-30

Clips de vídeo, una cámara que recorre tus pantallas y más movimiento en todo.

### Añadido

- **Clips de vídeo como escenas**: graba la ventana que tengas delante con Ctrl+Alt+R en el modo captura (hasta
  60 segundos, con el puntero del ratón y sin sonido), o añade tus propios archivos MP4, MOV, MKV, WebM, AVI o M4V.
  Funcionan como las capturas: zonas de enfoque, marco de portátil, cursor y textos con IA.
- **Hasta tres zonas de enfoque por escena**: la cámara hace zoom a la primera y luego viaja a las siguientes,
  alejándose un poco entre ellas. El cursor animado la sigue y hace clic en cada una.
- **Animaciones del texto**: Subir, Máquina de escribir, Palabra a palabra, Deslizar y Rebote.
- **Apertura con logo**: el vídeo puede empezar con el logo entrando girando, un anillo y un brillo, y el nombre
  de la app.
- **Fondos animados**: Fijo, Degradado que fluye, Partículas o Luces, con los colores del vídeo.
- **Exportación a 60 fps**, para vídeos más fluidos.
- **Deshacer y rehacer** con Ctrl+Z y Ctrl+Y, y botones en la barra superior.

### Cambiado

- La tarjeta del modo captura ya no aparece en las capturas ni en los clips.
- Las plantillas de marca también guardan la animación del texto, la apertura, el fondo y los fotogramas por segundo.
- Las escenas con más de una zona de enfoque se alargan si la cámara necesita tiempo.

## [0.4.0] - 2026-11-30

Música hecha para cada vídeo, un cursor animado y plantillas de marca.

### Añadido

- **Música compuesta por Promoria**: una pista original hecha a medida de cada vídeo, en cuatro estilos (Energía,
  Tech, Chill y Épico). El tempo se elige para que cada cambio de escena caiga a ritmo, el gancho empieza más suave,
  la pista sube antes del final y cierra con un acorde. *Otra variación* cambia la tonalidad, los acordes y el tempo.
  Sin licencias. La vista previa también la reproduce.
- **Volumen** para la música y para la voz, guardado con cada proyecto.
- **Cursor animado**: un puntero se desliza hasta la zona de enfoque y hace clic antes de que la cámara se acerque.
  Se puede activar y desactivar.
- **Plantillas de marca**: guarda el nombre, logo, color, enlace, descripción, formato, estilo, efectos, música y voz
  de una app, y aplícalos a un vídeo nuevo con un clic.

### Cambiado

- **La música bajo la voz** solo baja mientras la voz habla, de forma suave, y vuelve a subir para el final. Tu propio
  archivo de música baja de la misma forma.
- Un limitador evita que el audio sature al subir los volúmenes.
- Los proyectos de versiones anteriores conservan su propio archivo de música, o siguen sin música.

## [0.3.0] - 2026-11-30

Un editor nuevo, voces naturales y capturas más rápidas.

### Añadido

- **Voz natural**: los textos leídos por voces de Kokoro que funcionan en el PC tras una descarga única de 320 MB,
  o por voces de Gemini con la clave del usuario. Las escenas se alargan si su texto lo necesita y la música baja
  bajo la voz. La vista previa también reproduce la voz.
- **Modo captura**: Ctrl+Alt+P captura la ventana que tengas delante, en cualquier app, y la añade como escena; una
  pequeña tarjeta cuenta las capturas y detiene el modo.
- **Marco de portátil** para las capturas, que se puede activar y desactivar.
- **Resaltado**: un recuadro brillante y un foco marcan la zona de enfoque antes de que la cámara se acerque.
- **Exportar varios formatos a la vez**: marca los otros formatos para guardarlos junto al vídeo principal.
- **Atajos de teclado**: Ctrl+N, Ctrl+O, Ctrl+S y Ctrl+E.

### Cambiado

- **Nuevo editor**: tira de escenas a la izquierda, vista previa grande con controles de reproducción en el centro y
  un panel con las pestañas Escena, Vídeo y App a la derecha.
- **Ajustes** se abren ahora como un panel con las pestañas General, IA, Atajos y Acerca de, y botones Cancelar y
  Guardar.
- **Zoom**: la ventana entera crece hacia la cámara, con sus esquinas y su sombra, en lugar de recortarse.
- **Los vídeos verticales** dejan libre lo que tapan TikTok, Reels y Shorts.

## [0.2.0] - 2026-11-30

Más formas de hacer tu vídeo: tres formatos, cuatro estilos, transiciones, una escena final con tu logo
y actualizaciones desde la app.

### Añadido

- **Formatos**: vertical 9:16 (TikTok, Reels, Shorts), cuadrado 1:1 (Instagram) y horizontal 16:9 (YouTube),
  cada uno con su propia composición.
- **Estilos**: Moderno, Minimal claro, Neón y Degradado, cada uno con sus colores y su tipografía.
- **Transiciones** entre escenas: fundido, deslizar, zoom o corte.
- **Escena final**: el logo entra con un rebote y le siguen el nombre de la app, una frase final y el enlace
  de descarga en una píldora del color de la app. La IA escribe ahí su llamada a la acción.
- Campo **Enlace de descarga** de la app.
- **Arrastrar y soltar**: suelta capturas en la ventana para añadir escenas, o un archivo `.promoria` para abrirlo.
- **Reordenar escenas arrastrándolas** por su asa.
- **Cambios sin guardar**: el título muestra un punto, y Nuevo, Abrir y cerrar la ventana preguntan antes de
  perder cambios.
- **Actualizaciones desde la app**: Promoria busca una versión nueva al abrirse, y Ajustes → Acerca de puede
  descargarla e instalarla.

### Cambiado

- Los proyectos guardan las rutas de las capturas, el logo y la música respecto al archivo del proyecto, así
  que la carpeta de un proyecto se puede mover o compartir. Los proyectos antiguos se abren igual.
- La columna izquierda se divide en "Tu app" y "Vídeo".

## [0.1.0] - 2026-11-30

Primera versión de Promoria: convierte unas capturas de tu app en un vídeo promocional vertical.

### Añadido

- **Vídeos promocionales verticales**: MP4 de 1080×1920 a 30 fps, con fondo del color de la app, su
  logo y su nombre, textos animados, fundidos cortos entre escenas y música de fondo opcional que se
  repite y se desvanece. Se codifica con FFmpeg, que va incluido.
- **Escenas** a partir de capturas o solo de texto, cada una con su texto y su duración, que se
  pueden reordenar y quitar.
- **Zona de enfoque**: marca la parte importante de una captura y la cámara se acerca a ella después
  de mostrar la pantalla entera.
- **Capturar ventana**: elige cualquier ventana abierta y Promoria la captura, aunque esté detrás de
  otras, y guarda la imagen en `Imágenes\Promoria`.
- **Vista previa en directo** de la escena seleccionada y reproducción del vídeo entero.
- **Textos escritos por IA**: un gancho inicial, un texto por pantalla y una llamada a la acción
  final, en inglés o en español.
  - **IA local** con Qwen3 4B Instruct mediante LLamaSharp: funciona en la CPU, sin internet, tras una
    descarga única de 2,5 GB.
  - **IA en la nube** con OpenAI, Google Gemini o Claude usando la clave de API del usuario. Estas
    ven las capturas. Las claves se guardan cifradas para el usuario de Windows.
- **Color principal desde el logo**, editable a mano.
- **Proyectos** guardados como archivos `.promoria`, con un nombre sugerido para el vídeo exportado.
- Ventana de **Ajustes** con el idioma de la interfaz y el servicio de IA.
- Interfaz en inglés y español, con el idioma del sistema por defecto.
- Instalador para Windows y versión portable, los dos autónomos.
- Licencia MIT, README e historial de cambios bilingües y avisos de terceros.

### Seguridad

- Fijado `Tmds.DBus.Protocol` en la 0.21.3 para evitar la vulnerabilidad
  [GHSA-xrw6-gwf8-vvr9](https://github.com/advisories/GHSA-xrw6-gwf8-vvr9) heredada de Avalonia.

[0.7.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.7.0
[0.6.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.6.0
[0.5.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.5.0
[0.4.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.4.0
[0.3.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.3.0
[0.2.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.2.0
[0.1.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.1.0
