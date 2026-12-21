# Registro de cambios del proyecto

Proyecto: Evaluación Sumativa 4, Realidad Aumentada con Vuforia (Unity 6000.5.7f1, URP, Android).

## 20-12-2026: revisión de las partes 3A y 3B

### Estado encontrado

| Elemento | Estado |
|---|---|
| Base `NinjaAR` con 4 cartas (`carta_ninja`, `carta_correr`, `carta_saltar`, `carta_saludar`), 0.10 × 0.15 m | Correcto |
| `ImageTarget_Ninja` → `carta_ninja`, filtro *Tracked or Extended Tracked*, posición 0,0,0 | Correcto |
| `ImageTarget_Correr` → `carta_correr`, filtro *Tracked*, posición 0.2,0,0 | Correcto |
| `ImageTarget_Saltar` → `carta_saltar`, filtro *Tracked*, posición -0.2,0,0 | Correcto |
| `ImageTarget_Saludar` → `carta_saludar`, filtro *Tracked*, posición 0.4,0,0 | Correcto |
| Licencia de Vuforia y *Max Simultaneous Tracked Images* = 4 | Correcto |
| `Ninja.fbx` (personaje Mixamo *Ninja*, malla `Ch24`): rig Humanoid con avatar propio de 52 huesos | Correcto |
| Texturas extraídas a `Assets/Materials` (Diffuse, Normal, Glossiness, Specular) | Correcto |
| `Ninja.fbx` tenía 4 clips (Idle, Correr, Saltar, Saludar) creados sobre su propia toma en T-pose | **Incorrecto**: no contenían las animaciones reales |
| `Idle.fbx`, `Correr.fbx`, `Saltar.fbx`, `Saludar.fbx`: rig Generic, sin avatar copiado, clip llamado `mixamo.com`, sin Loop Time ni Bake Into Pose | **Incompleto** |
| `Ninja` en la escena: hijo de `ImageTarget_Ninja`, pero en posición 3.6,0,3.6, sin rotar y con escala 1 (1,8 m) | **Incorrecto** |
| Cubo de prueba dentro de `ImageTarget_Ninja` con escala 1 (1 m) | Sobraba |

### Correcciones aplicadas

Se agregó la herramienta de editor `Assets/Editor/ConfiguradorNinjaEditor.cs`. Al estar en una carpeta `Editor`, no se incluye en el APK. Usa la API oficial `ModelImporter` de Unity, es decir, las mismas opciones del Inspector. Se ejecuta automáticamente una vez al volver a Unity y queda en el menú **Herramientas RA → Configurar ninja y animaciones**. Escribe su resultado en la *Console* con el prefijo `[ConfiguradorNinja]`.

1. **`Assets/Models/Ninja.fbx`**: se mantiene Humanoid con *Create From This Model* y se quitan los clips. Es solo el personaje.
2. **`Assets/Animations/*.fbx`**: en cada archivo se aplica:
   - Rig **Humanoid**, *Avatar Definition* **Copy From Other Avatar**, *Source* = avatar de `Ninja`.
   - Clip renombrado a `Idle`, `Correr`, `Saltar` o `Saludar`.
   - **Loop Time** (y *Loop Pose*) en `Idle` y `Correr`. `Saltar` y `Saludar` se reproducen una vez.
   - **Bake Into Pose** en *Root Transform Rotation*, *Position (Y)* y *Position (XZ)*, con *Based Upon: Original*. Así el ninja no gira ni se sale de la carta, y el salto conserva su altura, porque *Apply Root Motion* está desactivado.
   - *Materials → Material Creation Mode: None*: en estos archivos solo interesa la animación.
3. **Escena `Escena_Vuforia_Ninja`**:
   - `Ninja`: Position `0, 0, 0`, Rotation `0, 180, 0` (mira hacia quien sostiene la carta), Scale `0.05` (unos 9 cm sobre una carta de 15 cm).
   - Animator: *Apply Root Motion* desactivado y *Culling Mode* = **Always Animate**.
   - Se eliminó el cubo de prueba.
   - Se guarda la escena, salvo que ya tuviera cambios sin guardar. En ese caso hay que guardarla con Ctrl+S.

### Notas

- `Idle.fbx`, `Saltar.fbx` y `Saludar.fbx` se descargaron *With Skin* (unos 53 MB cada uno). Funcionan igual. La malla extra no entra al APK porque la escena no la usa.
- Vuforia descarta la carta durante el Play del editor si no hay cámara real. El equipo solo tiene *OBS Virtual Camera*, y Unity no logra iniciarla (`Couldn't config the stream!`). Al conectar una webcam hay que elegirla en `VuforiaConfiguration → Play Mode → Camera Device`.

## 21-12-2026: revisión de la parte 3C (Animator) y de la prueba con cámara

### Estado encontrado

| Elemento | Estado |
|---|---|
| Configurador ejecutado: 6 líneas OK, cubo eliminado y escena guardada | Correcto |
| Webcam real en *Play Mode → Camera Device* (`GENERAL WEBCAM`) | Correcto |
| Las 4 cartas reconocidas en Play (`TRACKED -- NORMAL` para `carta_ninja`, `carta_correr`, `carta_saltar` y `carta_saludar`) | Correcto |
| `AC_Ninja.controller`: Triggers `Correr`, `Saltar` y `Saludar`; estado por defecto `Idle` | Correcto |
| Any State → Correr / Saltar / Saludar: sin *Exit Time*, duración 0.1, *Can Transition To Self*, condición con su Trigger | Correcto |
| Correr → Idle (*Exit Time* 3), Saltar → Idle y Saludar → Idle (*Exit Time* 0.9), duración 0.2, sin condiciones | Correcto |
| `AC_Ninja` asignado al Animator de `Ninja` | Correcto |
| `Correr.fbx` con el avatar copiado del ninja | **Error de importación**: `Rig Error: Copied Avatar Rig Configuration mis-match` |

### Causa y corrección

`Correr.fbx` se descargó de Mixamo a las 22:50, antes de seleccionar al personaje Ninja (22:55). Por eso trae el esqueleto del personaje por defecto de Mixamo, con piernas de otro largo (hasta 95 mm de diferencia en el pie). Al copiarle el avatar del ninja, Unity marca un error rojo cada vez que importa el archivo, por ejemplo cuando el docente abre el proyecto por primera vez.

En `ConfiguradorNinjaEditor.cs` (versión 2), `Correr.fbx` pasa a usar **su propio avatar humanoide** (*Create From This Model*, mapeo automático). El sistema Humanoid traslada el movimiento al ninja igual que antes, sin el error. Si el mapeo automático fallara, el script vuelve a copiar el avatar del ninja y lo avisa en la *Console*. Las otras tres animaciones se descargaron con el Ninja seleccionado, así que conservan el avatar copiado.

### Observación sobre la prueba con cámara

En la captura de las 23:51 el ninja aparece "acostado" y en pose T. Ambas cosas eran esperables:
- **Pose T:** el `AC_Ninja` se creó y asignó a las 23:56, después de la captura.
- **"Acostado":** el ninja se para perpendicular a la carta, como sobre una mesa. Si la carta se sostiene vertical frente a la cámara, se ve desde arriba. Con la carta sobre la mesa o inclinada, se ve de pie.

**Verificación posterior:** el configurador v2 se ejecutó con todas las líneas OK, incluida `Correr.fbx: Humanoid (avatar propio)`, y no volvió a aparecer ningún *Rig Error*.

## 21-12-2026: revisión de la fase 4 (interfaz, scripts y eventos)

### Estado encontrado (escena guardada a las 01:09)

| Elemento | Estado | Efecto |
|---|---|---|
| Scripts en el Ninja y en las 3 cartas de comando, con su acción y controlador | ✅ | — |
| Eventos de las 3 cartas de comando (found → `AlDetectarCarta`, lost → `AlPerderCarta`, filtro *Tracked*) | ✅ | — |
| Campos del controlador (Animator, 3 botones, TxtEstado) | ✅ | — |
| **On Click () de los 3 botones vacío** | ❌ | Los botones no hacían nada |
| **`EjecutarAccion1/2/3` conectados al "found" de `ImageTarget_Ninja`** en lugar de a los botones | ❌ | Al detectar la carta ninja, el personaje corría solo |
| **Dos *Default Observer Event Handler* en `ImageTarget_Ninja`** (uno vacío con *Tracked or Extended Tracked* y otro con eventos y *Tracked, Extended Tracked or Limited*) | ❌ | Avisos duplicados y filtro distinto al pedido |
| **Botón extra "Button"** en el centro del Canvas, con `BtnAccion1/2/3` como hijos suyos | ❌ | Botones de 160 × 30 anclados al centro, no abajo |
| **Textos de los botones con "Button"**: se renombró el objeto hijo, no su texto | ❌ | Los 3 botones decían "Button" |
| **`EventSystem` + `InputSystemUIInputModule` también en el Canvas** | ❌ | Dos EventSystem; la *Console* repetía *"There are 2 event systems in the scene"* en cada frame |
| `TxtEstado` anclado al centro (no arriba) | ⚠️ | El texto tapaba al personaje |

### Por qué la animación "cambiaba sola"

1. **Al deslizar las imágenes en el celular**, durante el deslizamiento se ven dos cartas a la vez. Vuforia alcanzaba a reconocer la siguiente (en el log aparecen `carta_saludar` y `carta_saltar` en *TRACKED* casi en el mismo instante) y su acción interrumpía la que se estaba mostrando.
2. **Reflejos de la pantalla del celular:** una carta pasaba de *TRACKED* a *EXTENDED_TRACKED* y de vuelta a *TRACKED* (por ejemplo `carta_saltar` en el log). Cada regreso, pasado el enfriamiento de 2 s, volvía a disparar la acción.
3. Al detectar la carta ninja se disparaba Correr por el evento mal conectado.

### Correcciones aplicadas

- **Nuevo `Assets/Editor/ConfiguradorInterfazEditor.cs`** (se ejecuta solo una vez al volver a Unity; también en *Herramientas RA → Configurar interfaz y eventos*):
  - deja un solo EventSystem, con `InputSystemUIInputModule`;
  - mueve `BtnAccion1/2/3` directo bajo el Canvas, abajo al centro, 320 × 120 y con los textos *Correr*, *Saltar* y *Saludar*; elimina el botón sobrante "Button", que no tenía acciones;
  - conecta *On Click ()* → `EjecutarAccion1/2/3`;
  - ancla `TxtEstado` arriba al centro, en negrita y sin bloquear toques;
  - deja un solo handler en `ImageTarget_Ninja`, con *Tracked or Extended Tracked*: found → `AlDetectarNinja`, lost → `AlPerderNinja` (ya no dispara acciones);
  - revisa las 3 cartas de comando: un handler con filtro *Tracked*, script con su acción y eventos conectados.
- **`CartaComandoVuforia.cs`:**
  - *Confirmación:* la carta debe verse estable 0,4 s antes de actuar. Esto filtra las cartas que aparecen un instante al deslizar.
  - *Rearme:* la carta debe salir de cámara al menos 1 s antes de poder dispararse de nuevo. Esto filtra los parpadeos por reflejos.
- **`ControladorPersonajeVuforia.cs`:** si Vuforia repite el aviso de "carta ninja detectada" o "perdida", se ignora, para no cortar la animación en curso.

## 21-12-2026: fase 5 (Android y APK)

### Error encontrado

El build fallaba en 5 segundos y no generaba ningún APK. El mensaje está en `Logs/Editor.log`:

> `BuildFailedException: Vuforia Engine requires a Minimum Android API level of Android 10.0 (API Level 29).`

**Causa:** el *Minimum API Level* estaba en 26 (Android 8), el valor recomendado al inicio de la guía. Ese valor era incorrecto: **Vuforia Engine 11.4 exige como mínimo API 29 (Android 10)** y cancela el build antes de compilar. Es la única regla de Android que Vuforia valida al compilar; la escala (1,1,1) de los 4 ImageTargets también se revisó y está correcta.

### Ajustes revisados y corregidos

| Ajuste | Antes | Ahora |
|---|---|---|
| Minimum API Level | 26 ❌ | **29 (Android 10)** |
| Default Orientation | Auto Rotation ⚠️ | **Landscape Left** (la interfaz es 1920 × 1080) |
| Escenas del build | `SampleScene` (desactivada) + `Escena_Vuforia_Ninja` | Solo `Escena_Vuforia_Ninja` |
| Application Entry Point | Activity ✅ | Activity |
| Company / Product / Versión | INACAP · Ninja Dog RA · 1.0 ✅ | sin cambios |
| IL2CPP · ARM64 · solo OpenGLES3 · Target API automático | ✅ | sin cambios |
| Package name | `cl.inacap.ra.eva4.vuforia` ✅ | sin cambios |

### Herramienta nueva

`Assets/Editor/ConfiguradorAndroidEditor.cs` aplica los ajustes anteriores y compila `Builds/NinjaDogRA.apk`. Está en el menú **Herramientas RA**:
- **Configurar ajustes de Android**: solo aplica los ajustes.
- **Compilar APK e instalar en el celular**: aplica los ajustes, compila e instala en el celular conectado por USB.

El resultado queda en `Builds/resultado_build.txt`. La carpeta `Builds/` está en `.gitignore`, así que el APK no se sube al repositorio.

### Dispositivo de prueba

CUBOT X70: Android 13 (API 33), arm64-v8a, OpenGL ES 3.2. Cumple todos los requisitos.

### Resultado del build y de la prueba (02:23)

- **Build exitoso** en 18 min 20 s, con 0 errores. Las 4 advertencias son informativas de IL2CPP y clang. El APK pesa 66 MB.
- **Instalado y abierto** en el CUBOT X70 por USB: versión 1.0, minSdk 29, targetSdk 36.
- **Permiso de cámara:** la app lo pide al iniciar y se concedió ("Mientras la app está en uso").
- **Vuforia** se inicia sin error de licencia, carga la base `NinjaAR` con las 4 cartas y abre la cámara trasera (cámara 0).
- **Interfaz** en horizontal: el texto "Apunta la cámara a la carta NINJA DOG" aparece arriba y los botones Correr, Saltar y Saludar abajo, desactivados (grises) hasta detectar la carta ninja.
- Mensajes del log revisados que **no son errores del proyecto**:
  - `ClassNotFoundException … AssetPackManager`: Unity lo busca, pero el proyecto no usa Play Asset Delivery.
  - `Additional Lights Cookie Format … Falling back`: aviso de URP sin efecto en la escena.
  - `[QT] file does not exist`: mensaje del sistema del fabricante.
- Durante la prueba remota el celular estaba boca arriba sobre la mesa (acelerómetro Z = 9,95 m/s²), así que la cámara trasera veía la mesa y el fondo salía negro. No es un error.

### Prueba física en el celular (02:26–02:27)

Según el log del dispositivo (`adb logcat`), en un minuto se reconocieron las **4 cartas** en *TRACKED -- NORMAL*: `carta_ninja`, `carta_correr`, `carta_saltar` y `carta_saludar`, varias veces cada una y alternándose. No hubo excepciones ni errores de Unity o Vuforia. La app se cerró a las 02:27:09 porque el usuario la deslizó fuera de la lista de apps recientes (*remove task*), no por un fallo. El estudiante confirmó la prueba como lista.

## 21-12-2026: auditoría contra la rúbrica (C1–C8)

| Criterio | Evidencia en el proyecto | Estado |
|---|---|---|
| **C1 · Image Target (10)** | Base `NinjaAR` con 4 cartas de 10 × 15 cm. Las 4 se reconocieron en *TRACKED* con la webcam y con el celular. `ImageTarget_Ninja` usa *Tracked or Extended Tracked* para que el ninja no parpadee. | ✅ Falta **imprimir las cartas** (lo exige la entrega) |
| **C2 · Objeto 3D (10)** | Ninja de Mixamo, Humanoid, hijo de `ImageTarget_Ninja`, escala 0,05 (unos 9 cm sobre la carta), rotado 180° hacia la cámara y sin *root motion*. | ✅ *Normal map* corregido (antes estaba importado como color) |
| **C3 · Acción 1: Correr (15)** | Trigger `Correr`, desde un botón o una carta. Vuelve a Idle a los 3 s y se puede repetir. | ✅ |
| **C4 · Acción 2: Saltar (15)** | Trigger `Saltar`, animación claramente distinta. Además está **Saludar** como tercera acción. | ✅ |
| **C5 · Controles (10)** | 3 botones con texto claro + 3 cartas de comando. Los botones se desactivan si no se ve la carta ninja. | ✅ |
| **C6 · Android (15)** | APK 1.0 instalado y probado en el CUBOT X70, con las 4 cartas reconocidas. | ✅ Recompilado e instalado con las mejoras (06:23) |
| **C7 · Creatividad (10)** | Tema Ninja Dog con cartas estilo juego de cartas. Antes: botones grises por defecto, ícono de Unity y sin efectos, que corresponde a nivel "Habilitado". | ✅ Mejorado: colores, ícono, franja y humo (ver abajo) |
| **C8 · Integración (10)** | Respuesta coherente al detectar y perder la carta (texto, botones, Idle). Los triggers se limpian. Las cartas tienen confirmación y rearme. Sin errores en la Console ni en el celular. | ✅ |

### Mejoras aplicadas (`Assets/Editor/ConfiguradorPresentacionEditor.cs`)

- **Texturas (C2):**
  - `Ch24_1001_Normal` ahora es *Normal Map*. Antes Unity lo leía como color y el relieve del traje quedaba mal sombreado.
  - `Glossiness` y `Specular` ya no usan sRGB, porque son datos y no color.
- **Ícono de la app (C7):** `Assets/Art/IconoApp.png`, un recorte de la cara del Ninja Dog de la carta principal.
- **Botones (C7):** usan los colores de la ilustración de la carta (Correr rojo `#B5432A`, Saltar turquesa `#1E8A8C`, Saludar verde `#2F7A45`) con texto blanco en negrita.
- **Franja de estado (C7):** una franja azul marino semitransparente detrás de `TxtEstado`, para que el texto se lea sobre la imagen de la cámara.
- **Efecto de aparición (C7):** `EfectoHumoNinja`, una nube de humo de partículas que se reproduce cuando aparece el ninja (nube ninja). Está asignado al campo *Efecto Aparicion* del controlador.

### Aplicación y nuevo APK (06:20–06:24)

- Unity ejecutó `ConfiguradorPresentacionEditor` con las 5 mejoras en **OK** y guardó la escena.
- Se recompiló con *Herramientas RA → Compilar APK e instalar en el celular*:
  - Resultado **Succeeded** en 4 min 15 s, con 0 errores y 1 advertencia.
  - `Builds/NinjaDogRA.apk` pesa 66 MB y se instaló en el CUBOT X70 a las 06:23:57.
- Verificación en el celular:
  - La captura muestra los botones rojo, turquesa y verde, la franja azul marino con «¡SALTAR! (desde botón)» y el ninja saltando sobre la carta.
  - El ícono incluido en el APK es la cara del Ninja Dog.
  - En logcat la app no registra excepciones. Las líneas con `InvokeWithExceptionHandling` son el rastro normal de los mensajes de estado de Vuforia, no errores.

### Pendientes de entrega (decisión del estudiante)

- **Imprimir las 4 cartas** a 10 × 15 cm, en papel mate para evitar reflejos.
- **Repositorio:** `github.com/0ppilif/RA_Eva4_Vuforia_Ninja` es **público** y solo tiene los 2 commits iniciales. `Assets/Resources/VuforiaConfiguration.asset` contiene la **clave de licencia de Vuforia**: antes de subir el proyecto conviene dejar el repositorio privado e invitar al docente, o entregar el proyecto comprimido.
- Conservar `Builds/NinjaDogRA.apk`, que la entrega exige como copia.

## Recursos externos usados

| Recurso | Origen | Licencia |
|---|---|---|
| Personaje *Ninja* y animaciones *Fighting Idle*, *Running*, *Jump*, *Waving* | Adobe Mixamo, https://www.mixamo.com | Uso libre de regalías en proyectos personales, comerciales y educativos (términos de Adobe Mixamo) |
| Cartas `carta_ninja`, `carta_correr`, `carta_saltar`, `carta_saludar` | Material entregado por el docente | Uso académico |
| Vuforia Engine 11.4.4 | https://developer.vuforia.com | Licencia de desarrollo (Basic) |
| Ícono de la app (`Assets/Art/IconoApp.png`) | Recorte de la ilustración de `carta_ninja`, entregada por el docente | Uso académico |
| Partículas de humo | Material `ParticlesUnlit` incluido en Universal Render Pipeline (Unity) | Incluido con Unity |
| Asistencia de IA | Claude (Anthropic), usado como guía paso a paso, para revisar la configuración y para escribir los scripts de editor, que el estudiante revisó y probó | Herramienta de apoyo, identificada según las condiciones de entrega |
