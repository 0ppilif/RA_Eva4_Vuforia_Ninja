# Guion de defensa: Ninja Dog RA (versión corta)

## Antes de entrar

- [ ] Las 4 cartas impresas en papel mate: NINJA DOG, CORRER, SALTAR y SALUDAR.
- [ ] El celular cargado, con la app instalada y el permiso de cámara ya dado.
- [ ] Unity abierto en `Escena_Vuforia_Ninja`, con la ventana **Animator** a mano.
- [ ] Copia del APK y del proyecto (.zip o enlace al repositorio).

---

## 1. Demo en el celular (1 minuto)

1. Apunto a la carta **NINJA DOG**: aparece el ninja con humo y se activan los botones.
2. Toco **Correr** y corre. Toco **Saltar** y salta. Los repito.
3. Muestro las cartas **SALTAR** y **CORRER**: hacen lo mismo que los botones.
4. Tapo la carta ninja: el ninja desaparece y los botones se desactivan. La destapo y vuelve.

---

## 2. Explicación (2 minutos)

> «Vuforia reconoce la carta NINJA DOG y muestra el ninja encima. Cuando la ve o la pierde, avisa a mi script `ControladorPersonajeVuforia`. Ese script activa o desactiva los botones y cambia el texto.
>
> Los botones y las cartas de comando llaman al mismo método, `EjecutarAccion`. Ese método dispara un **Trigger** en el Animator. El Animator pasa de Idle a la animación pedida y vuelve solo a Idle, así que las acciones se pueden repetir sin bloquear nada.»

```
Carta ninja ─► Vuforia ─► ControladorPersonajeVuforia (aparece / desaparece)
Botón o carta de comando ─► EjecutarAccion ─► Animator (Trigger) ─► vuelve a Idle
```

### Qué mostrar en Unity

| Objeto | Qué decir |
|---|---|
| **ImageTarget_Ninja** | «Es la carta principal. Su *Default Observer Event Handler* avisa a mi script cuando la ve o la pierde.» |
| **Ninja** | «Es el modelo de Mixamo, hijo de la carta. Tiene el Animator y mi script.» |
| Ventana **Animator** | «Idle por defecto, 3 Triggers y retorno automático a Idle.» |
| **BtnAccion1** → *On Click* | «Cada botón llama a una acción del script.» |
| **ImageTarget_Correr** | «Las cartas de comando usan el script `CartaComandoVuforia`, que tiene un campo con la acción que dispara.» |

### Si te piden señalar código

| Pregunta | Dónde |
|---|---|
| ¿Qué pasa al ver o perder la carta? | `ControladorPersonajeVuforia` → `AlDetectarNinja` / `AlPerderNinja` |
| ¿Dónde se ejecuta una acción? | `ControladorPersonajeVuforia` → `EjecutarAccion` (el `switch` con `SetTrigger`) |
| ¿Cómo funciona una carta de comando? | `CartaComandoVuforia` → `Update` |

---

## 3. Decisiones que conviene justificar

1. **Triggers en el Animator:** se consumen solos y la animación no queda repitiéndose en bucle.
2. **Un solo método para botones y cartas:** los dos se comportan exactamente igual.
3. **Las cartas esperan 0,4 s antes de actuar:** así no se disparan por accidente al pasar frente a la cámara. Fue un problema real en las pruebas.
4. **Los botones se desactivan sin la carta ninja:** el usuario no puede pedir acciones a un personaje que no se ve.
5. **Android con API mínima 29 y 64 bits:** Vuforia 11 lo exige. Con API 26 el build fallaba.

---

## 4. Preguntas probables

- **¿Por qué el ninja aparece sin código?** Vuforia muestra y oculta solo a los hijos de la carta. Mi script agrega lo demás: botones, texto y humo.
- **¿Qué pasa si toco un botón sin la carta ninja?** Está desactivado. Si la orden llega de otra forma, el script la rechaza y avisa en pantalla.
- **¿Qué pasa si pierdo la carta a mitad de una animación?** El ninja vuelve a Idle y los botones se desactivan.
- **¿De dónde sacaste el modelo?** De Mixamo, de Adobe, que es gratuito. Está citado en el registro de cambios.
- **¿Usaste IA?** Sí, Claude, para el código y la configuración. Está declarado en el registro de recursos.
- **¿Qué son los scripts de `Assets/Editor`?** Herramientas para configurar la escena dentro de Unity. No van dentro del APK.
- **¿Por qué tres acciones?** Correr y Saltar cumplen el requisito. Saludar es un extra.

---

## 5. Si algo falla

| Problema | Solución |
|---|---|
| No reconoce la carta | Acércala a 25–40 cm y evita los reflejos. |
| Los botones están grises | Primero muestra la carta NINJA DOG. |
| La carta de comando no responde | Retírala 1 s y vuelve a mostrarla quieta. |
| La pantalla está negra | Levanta el celular: la cámara está mirando la mesa. |
