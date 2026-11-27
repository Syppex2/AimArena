using UnityEngine;

// Opciones del jugador. Se guardan con PlayerPrefs, así se mantienen al cerrar el juego.
public static class Configuracion
{
    public static readonly string[] NombresDificultad = { "Fácil", "Normal", "Difícil" };
    public static readonly int[] Duraciones = { 30, 60, 90 };

    public static readonly string[] NombresColorMira = { "Cian", "Verde", "Amarillo", "Rosa", "Blanco", "Rojo" };
    public static readonly Color[] ColoresMira =
    {
        new Color(0.18f, 0.95f, 0.90f),
        new Color(0.30f, 1.00f, 0.35f),
        new Color(1.00f, 0.92f, 0.20f),
        new Color(1.00f, 0.35f, 0.75f),
        Color.white,
        new Color(1.00f, 0.25f, 0.25f)
    };

    // Grados que gira la cámara por cada unidad del eje "Mouse X" de Unity.
    // Ese eje entrega el movimiento del mouse multiplicado por 0,1, así que con
    // sensibilidad 1 la cámara gira 0,1 grados por cada "count" del mouse.
    public static float Sensibilidad
    {
        get => PlayerPrefs.GetFloat("cfg_sensibilidad", 0.5f);
        set => PlayerPrefs.SetFloat("cfg_sensibilidad", value);
    }

    // Campo de visión vertical de la cámara, en grados.
    public static float CampoVision
    {
        get => PlayerPrefs.GetFloat("cfg_fov", 70f);
        set => PlayerPrefs.SetFloat("cfg_fov", value);
    }

    public static float Volumen
    {
        get => PlayerPrefs.GetFloat("cfg_volumen", 0.7f);
        set { PlayerPrefs.SetFloat("cfg_volumen", value); AudioListener.volume = value; }
    }

    public static int ColorMira
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("cfg_color_mira", 0), 0, ColoresMira.Length - 1);
        set => PlayerPrefs.SetInt("cfg_color_mira", value);
    }

    public static float TamanoMira
    {
        get => PlayerPrefs.GetFloat("cfg_tamano_mira", 1f);
        set => PlayerPrefs.SetFloat("cfg_tamano_mira", value);
    }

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

    // La dificultad cambia el tamaño de los objetivos y su velocidad.
    public static float FactorTamano => new[] { 1.35f, 1f, 0.7f }[Dificultad];
    public static float FactorVelocidad => new[] { 0.75f, 1f, 1.35f }[Dificultad];

    public static Color Color => ColoresMira[ColorMira];

    // Equivalencias aproximadas con otros juegos (grados por count: CS2 0,022 y Valorant 0,07)
    public static float GradosPorCount => Sensibilidad * 0.1f;
    public static float EquivalenteCS => GradosPorCount / 0.022f;
    public static float EquivalenteValorant => GradosPorCount / 0.07f;

    public static void Guardar() => PlayerPrefs.Save();
}
