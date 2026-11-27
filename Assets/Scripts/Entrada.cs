using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

// Lee teclado y mouse en un solo lugar.
// El proyecto usa el Input Manager clásico (Input.GetAxis), igual que en las clases.
// Si alguien cambia el proyecto al Input System nuevo, se usa ese sin tocar el resto del código.
public static class Entrada
{
    public static float Horizontal()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetAxisRaw("Horizontal");
#elif ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k == null) return 0f;
        return (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
#else
        return 0f;
#endif
    }

    public static float Vertical()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetAxisRaw("Vertical");
#elif ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        if (k == null) return 0f;
        return (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
#else
        return 0f;
#endif
    }

    // Movimiento del mouse (sin multiplicar por Time.deltaTime: el mouse ya entrega
    // cuánto se movió en este frame, así la puntería no depende de los FPS).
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

    // Clic izquierdo presionado en este frame (disparo).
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

    // Clic izquierdo mantenido (modos de seguimiento).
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
        return Input.GetKeyDown(KeyCode.Space);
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

    // Tecla R: reiniciar el modo.
    public static bool Reiniciar()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.R);
#elif ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return false;
#endif
    }
}
