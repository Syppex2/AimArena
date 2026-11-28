using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// ¿QUÉ ES ESTO?
// El único lugar del juego que lee el teclado y el mouse.
// El resto del código no pregunta "¿se apretó la tecla W?", sino "¿el jugador quiere avanzar?".
// Así, si el jugador cambia sus teclas en Ajustes, todo sigue funcionando sin tocar nada más.
//
// ¿Y ESOS #if?
// Unity tiene dos sistemas para leer el teclado: el antiguo (Input Manager) y el nuevo (Input System).
// Las líneas #if eligen cuál usar al compilar. Este proyecto usa el antiguo;
// el nuevo queda como respaldo por si alguien cambia la configuración del proyecto.
public static class Entrada
{
    // Devuelve -1 (izquierda), 0 (nada) o 1 (derecha)
    public static float Horizontal()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        float d = Input.GetKey(Configuracion.Tecla(Configuracion.Accion.Derecha)) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f;
        float i = Input.GetKey(Configuracion.Tecla(Configuracion.Accion.Izquierda)) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f;
        return d - i;
#elif ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k == null) return 0f;
        return (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
#else
        return 0f;
#endif
    }

    // Devuelve -1 (atrás), 0 (nada) o 1 (adelante)
    public static float Vertical()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        float a = Input.GetKey(Configuracion.Tecla(Configuracion.Accion.Adelante)) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f;
        float b = Input.GetKey(Configuracion.Tecla(Configuracion.Accion.Atras)) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f;
        return a - b;
#elif ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k == null) return 0f;
        return (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
#else
        return 0f;
#endif
    }

    // Cuánto se movió el mouse en este frame.
    // OJO: NO se multiplica por Time.deltaTime. El mouse ya dice cuánto se movió desde el frame anterior;
    // si lo multiplicáramos por el tiempo, la cámara giraría distinto según los FPS del computador.
    public static float MouseX()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetAxisRaw("Mouse X");
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.delta.ReadValue().x * 0.1f : 0f;
#else
        return 0f;
#endif
    }

    public static float MouseY()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetAxisRaw("Mouse Y");
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.delta.ReadValue().y * 0.1f : 0f;
#else
        return 0f;
#endif
    }

    // Dónde está la flecha del mouse en la pantalla (en píxeles). La usan los gráficos para los tooltips.
    public static Vector2 PosicionMouse()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.mousePosition;
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Vector2.zero;
#endif
    }

    // Clic izquierdo apretado justo en este frame = un disparo
    public static bool Disparo()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0);
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return false;
#endif
    }

    // Clic izquierdo mantenido (para los modos de seguimiento)
    public static bool DisparoMantenido()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButton(0);
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
        return false;
#endif
    }

    public static bool Saltar()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(Configuracion.Tecla(Configuracion.Accion.Saltar));
#elif ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return false;
#endif
    }

    public static bool Escape()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#elif ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return false;
#endif
    }

    public static bool Reiniciar()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(Configuracion.Tecla(Configuracion.Accion.Reiniciar));
#elif ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return false;
#endif
    }

    // Enter: confirmar (por ejemplo, empezar el ejercicio elegido)
    public static bool Confirmar()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#elif ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
#else
        return false;
#endif
    }

    // Para cambiar una tecla en Ajustes: espera a que el jugador apriete cualquier tecla
    // y nos dice cuál fue. No acepta botones del mouse ni Esc (Esc sirve para cancelar).
    static KeyCode[] todasLasTeclas;
    public static bool TeclaApretada(out KeyCode tecla)
    {
        tecla = KeyCode.None;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (!Input.anyKeyDown) return false;
        if (todasLasTeclas == null) todasLasTeclas = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        foreach (KeyCode k in todasLasTeclas)
        {
            if (k == KeyCode.None || k == KeyCode.Escape) continue;
            if (k >= KeyCode.Mouse0 && k <= KeyCode.Mouse6) continue;
            if (k >= KeyCode.JoystickButton0) continue;
            if (Input.GetKeyDown(k)) { tecla = k; return true; }
        }
#endif
        return false;
    }

    // Nombre de una tecla para mostrarlo en pantalla, en español cuando hace falta
    public static string NombreTecla(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.Space: return "Espacio";
            case KeyCode.LeftShift: return "Shift izq.";
            case KeyCode.RightShift: return "Shift der.";
            case KeyCode.LeftControl: return "Ctrl izq.";
            case KeyCode.RightControl: return "Ctrl der.";
            case KeyCode.LeftAlt: return "Alt";
            case KeyCode.Tab: return "Tab";
            case KeyCode.Return: return "Enter";
            case KeyCode.Backspace: return "Retroceso";
            case KeyCode.CapsLock: return "Bloq Mayús";
            case KeyCode.UpArrow: return "Flecha arriba";
            case KeyCode.DownArrow: return "Flecha abajo";
            case KeyCode.LeftArrow: return "Flecha izq.";
            case KeyCode.RightArrow: return "Flecha der.";
        }
        string s = k.ToString();
        if (s.StartsWith("Alpha")) return s.Substring(5);      // Alpha1 -> 1
        if (s.StartsWith("Keypad")) return "Num " + s.Substring(6);
        return s;
    }
}
