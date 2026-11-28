using UnityEngine;

// ¿QUÉ ES ESTO?
// Aquí se guardan las opciones que el jugador elige: sensibilidad, colores de la mira,
// teclas, volumen, etc.
//
// ¿CÓMO SE GUARDAN?
// Con PlayerPrefs, que es como una libreta que Unity guarda en el computador.
// Cada opción tiene un nombre (por ejemplo "cfg_fov") y un valor. Si el jugador
// cierra el juego y lo vuelve a abrir, las opciones siguen ahí.
//
// Cada opción está escrita como una "propiedad" con get y set:
//   get  = leer el valor (si nunca se guardó, se usa el valor por defecto)
//   set  = guardar un valor nuevo
public static class Configuracion
{
    public static readonly string[] NombresDificultad = { "Fácil", "Normal", "Difícil" };
    public static readonly int[] Duraciones = { 30, 60, 90 };

    public static readonly string[] NombresColorMira = { "Lima", "Cian", "Verde", "Amarillo", "Rosa", "Blanco", "Rojo" };
    public static readonly Color[] ColoresMira =
    {
        new Color(0.78f, 0.94f, 0.29f),
        new Color(0.18f, 0.95f, 0.90f),
        new Color(0.30f, 1.00f, 0.35f),
        new Color(1.00f, 0.92f, 0.20f),
        new Color(1.00f, 0.35f, 0.75f),
        Color.white,
        new Color(1.00f, 0.25f, 0.25f)
    };

    // ---------- Puntería ----------

    // Cuántos grados gira la cámara por cada unidad del eje "Mouse X" de Unity.
    // Ese eje entrega el movimiento del mouse multiplicado por 0,1. Por eso, con
    // sensibilidad 1, la cámara gira 0,1 grados por cada "count" (el paso más pequeño que mide el mouse).
    public static float Sensibilidad
    {
        get => PlayerPrefs.GetFloat("cfg_sensibilidad", 0.5f);
        set => PlayerPrefs.SetFloat("cfg_sensibilidad", value);
    }

    // DPI = cuántos "counts" manda el mouse por cada pulgada que lo mueves (lo dice la caja del mouse)
    public static int Dpi
    {
        get => PlayerPrefs.GetInt("cfg_dpi", 800);
        set => PlayerPrefs.SetInt("cfg_dpi", value);
    }

    // Campo de visión vertical, en grados: qué tanto "ancho" de mundo ve la cámara
    public static float CampoVision
    {
        get => PlayerPrefs.GetFloat("cfg_fov", 70f);
        set => PlayerPrefs.SetFloat("cfg_fov", value);
    }

    // Si está activado, mover el mouse hacia arriba hace mirar hacia abajo (como en los aviones)
    public static bool InvertirY
    {
        get => PlayerPrefs.GetInt("cfg_invertir_y", 0) == 1;
        set => PlayerPrefs.SetInt("cfg_invertir_y", value ? 1 : 0);
    }

    // Juegos desde los que se puede convertir la sensibilidad, y cuántos grados gira cada uno por count.
    // (Esos números son conocidos en la comunidad: los juegos con motor Source usan 0,022, Valorant 0,07, etc.)
    public static readonly string[] JuegosConversion = { "Valorant", "CS2", "Apex Legends", "Overwatch 2", "Call of Duty" };
    public static readonly float[] GradosPorCountJuego = { 0.07f, 0.022f, 0.022f, 0.0066f, 0.0066f };

    // Si en otro juego usas "valor" de sensibilidad, ¿qué sensibilidad te da el mismo giro aquí?
    // Misma idea: grados por count de ese juego dividido por los nuestros (0,1 por cada punto de sensibilidad).
    public static float SensDesdeJuego(int juego, float valor) => valor * GradosPorCountJuego[juego] / 0.1f;

    // Lo mismo, pero partiendo de los centímetros por vuelta y el DPI
    public static float SensDesdeCm(float cmPor360, int dpi)
    {
        float counts = cmPor360 / 2.54f * Mathf.Max(1, dpi);   // Cuántos counts manda el mouse en esa distancia
        return 360f / Mathf.Max(1f, counts) / 0.1f;
    }

    // Cálculos para comparar con otros juegos.
    // Cada juego gira la cámara una cantidad fija de grados por count: CS2 0,022, Valorant 0,07 y Overwatch 0,0066.
    // Si dividimos nuestros grados por count por los de ese juego, obtenemos la sensibilidad equivalente.
    public static float GradosPorCount => Sensibilidad * 0.1f;
    public static float EquivalenteCS => GradosPorCount / 0.022f;
    public static float EquivalenteValorant => GradosPorCount / 0.07f;
    public static float EquivalenteOverwatch => GradosPorCount / 0.0066f;
    public static float EquivalenteEn(int juego) => GradosPorCount / GradosPorCountJuego[juego];

    // Centímetros que hay que mover el mouse para dar una vuelta completa (360 grados).
    // Es la forma más usada para comparar sensibilidades entre juegos.
    // 360 / grados por count = counts por vuelta; dividido por el DPI = pulgadas; por 2,54 = centímetros.
    public static float CmPor360 => 360f / Mathf.Max(0.0001f, GradosPorCount) / Mathf.Max(1, Dpi) * 2.54f;

    // ---------- Mira ----------

    public static readonly string[] NombresEstiloMira = { "Cruz", "Punto", "Círculo", "Círculo y cruz", "En T", "En X", "Esquinas" };
    public static int EstiloMira
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("cfg_estilo_mira", 0), 0, NombresEstiloMira.Length - 1);
        set => PlayerPrefs.SetInt("cfg_estilo_mira", value);
    }

    public static int ColorMira
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("cfg_color_mira2", 0), 0, ColoresMira.Length - 1);
        set => PlayerPrefs.SetInt("cfg_color_mira2", value);
    }
    public static Color Color => ColoresMira[ColorMira];

    public static float TamanoMira
    {
        get => PlayerPrefs.GetFloat("cfg_tamano_mira", 1f);
        set => PlayerPrefs.SetFloat("cfg_tamano_mira", value);
    }

    public static float GrosorMira
    {
        get => PlayerPrefs.GetFloat("cfg_grosor_mira", 2f);
        set => PlayerPrefs.SetFloat("cfg_grosor_mira", value);
    }

    public static float SeparacionMira
    {
        get => PlayerPrefs.GetFloat("cfg_separacion_mira", 4f);
        set => PlayerPrefs.SetFloat("cfg_separacion_mira", value);
    }

    public static bool PuntoMira
    {
        get => PlayerPrefs.GetInt("cfg_punto_mira", 1) == 1;
        set => PlayerPrefs.SetInt("cfg_punto_mira", value ? 1 : 0);
    }

    public static bool ContornoMira
    {
        get => PlayerPrefs.GetInt("cfg_contorno_mira", 1) == 1;
        set => PlayerPrefs.SetInt("cfg_contorno_mira", value ? 1 : 0);
    }

    // ---------- Audio y video ----------

    public static float Volumen
    {
        get => PlayerPrefs.GetFloat("cfg_volumen", 0.7f);
        set { PlayerPrefs.SetFloat("cfg_volumen", value); AudioListener.volume = value; }
    }

    // Volumen de la música (aparte de los efectos)
    public static float VolumenMusica
    {
        get => PlayerPrefs.GetFloat("cfg_volumen_musica", 0.35f);
        set => PlayerPrefs.SetFloat("cfg_volumen_musica", value);
    }

    // Pequeño "golpe" visual de la cámara al disparar (no mueve tu punto de mira)
    public static bool Retroceso
    {
        get => PlayerPrefs.GetInt("cfg_retroceso", 1) == 1;
        set => PlayerPrefs.SetInt("cfg_retroceso", value ? 1 : 0);
    }

    public static bool MostrarFps
    {
        get => PlayerPrefs.GetInt("cfg_mostrar_fps", 0) == 1;
        set => PlayerPrefs.SetInt("cfg_mostrar_fps", value ? 1 : 0);
    }

    // Máximo de imágenes por segundo. 0 = sin límite.
    public static readonly int[] LimitesFps = { 60, 144, 240, 0 };
    public static int IndiceLimiteFps
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("cfg_limite_fps", 2), 0, LimitesFps.Length - 1);
        set { PlayerPrefs.SetInt("cfg_limite_fps", value); AplicarFps(); }
    }

    public static void AplicarFps()
    {
        int limite = LimitesFps[IndiceLimiteFps];
        Application.targetFrameRate = limite == 0 ? -1 : limite;   // -1 le dice a Unity "sin límite"
    }

    // ---------- Partida ----------

    public static int Dificultad
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("cfg_dificultad", 1), 0, 2);
        set => PlayerPrefs.SetInt("cfg_dificultad", value);
    }

    public static int IndiceDuracion
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("cfg_duracion", 1), 0, Duraciones.Length - 1);
        set => PlayerPrefs.SetInt("cfg_duracion", value);
    }

    public static int Duracion => Duraciones[IndiceDuracion];

    // La dificultad cambia el tamaño de los objetivos y su velocidad (las reglas no cambian).
    public static float FactorTamano => new[] { 1.35f, 1f, 0.7f }[Dificultad];
    public static float FactorVelocidad => new[] { 0.75f, 1f, 1.35f }[Dificultad];

    // ---------- Teclas ----------
    // Cada acción tiene una tecla que el jugador puede cambiar en Ajustes > Controles.
    // KeyCode es la lista de teclas de Unity; la guardamos como número.

    public enum Accion { Adelante, Atras, Izquierda, Derecha, Saltar, Reiniciar }
    public static readonly string[] NombresAccion = { "Avanzar", "Retroceder", "Izquierda", "Derecha", "Saltar", "Reiniciar partida" };
    static readonly KeyCode[] teclasPorDefecto = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.Space, KeyCode.R };

    public static KeyCode Tecla(Accion a) => (KeyCode)PlayerPrefs.GetInt("cfg_tecla_" + a, (int)teclasPorDefecto[(int)a]);
    public static void CambiarTecla(Accion a, KeyCode k) => PlayerPrefs.SetInt("cfg_tecla_" + a, (int)k);

    public static void RestablecerTeclas()
    {
        for (int i = 0; i < teclasPorDefecto.Length; i++) PlayerPrefs.DeleteKey("cfg_tecla_" + (Accion)i);
    }

    public static void Guardar() => PlayerPrefs.Save();
}
