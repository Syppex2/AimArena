using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Identidad visual del juego: colores, tipografías y formatos de números y fechas.
// Todas las pantallas toman sus valores de aquí para verse como una sola aplicación.
public static class Estilo
{
    // Paleta: fondos casi negros con un tinte azul, grises fríos para el texto
    // y un solo color de acento (lima) para lo que se puede accionar o lo que es importante.
    public static readonly Color Fondo = Hex(0x0A0D12);
    public static readonly Color Lateral = Hex(0x0D1117);
    public static readonly Color Panel = Hex(0x11161E);
    public static readonly Color PanelAlto = Hex(0x171D27);
    public static readonly Color Linea = Hex(0x1E2530);
    public static readonly Color LineaFuerte = Hex(0x2D3646);
    public static readonly Color Texto = Hex(0xE8ECF2);
    public static readonly Color TextoSec = Hex(0x929CAE);
    public static readonly Color TextoTer = Hex(0x5D6779);
    public static readonly Color Acento = Hex(0xC8F04A);
    public static readonly Color AcentoSuave = Hex(0xC8F04A, 0.14f);
    public static readonly Color SobreAcento = Hex(0x0B0F08);
    public static readonly Color Negativo = Hex(0xFF6B5E);

    // Tono discreto por categoría: solo se usa en marcas pequeñas, nunca en bloques grandes
    static readonly Dictionary<string, Color> categorias = new Dictionary<string, Color>
    {
        { "Clic", Hex(0x6FC3D9) },
        { "Precisión", Hex(0xE3C25B) },
        { "Seguimiento", Hex(0x82CC8D) },
        { "Reacción", Hex(0xB59CE0) },
        { "Supervivencia", Hex(0xE39C5E) },
        { "Movimiento", Hex(0xE07D7D) },
        { "Orientación", Hex(0x82A6E0) },
    };

    public static readonly string[] OrdenCategorias = { "Clic", "Precisión", "Seguimiento", "Reacción", "Supervivencia", "Movimiento", "Orientación" };

    public static Color ColorCategoria(string categoria) =>
        categorias.TryGetValue(categoria, out Color c) ? c : TextoSec;

    // Tipografías Barlow (licencia OFL), en Assets/Resources/Fuentes
    public static Font Regular, Media, Seminegrita, Condensada, CondensadaMedia;

    public static void Cargar()
    {
        if (Regular != null) return;
        Font respaldo = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Regular = Resources.Load<Font>("Fuentes/Barlow-Regular") ?? respaldo;
        Media = Resources.Load<Font>("Fuentes/Barlow-Medium") ?? Regular;
        Seminegrita = Resources.Load<Font>("Fuentes/Barlow-SemiBold") ?? Media;
        Condensada = Resources.Load<Font>("Fuentes/BarlowCondensed-SemiBold") ?? Seminegrita;
        CondensadaMedia = Resources.Load<Font>("Fuentes/BarlowCondensed-Medium") ?? Condensada;
    }

    public static Color Hex(int rgb, float alfa = 1f) =>
        new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alfa);

    public static Color ConAlfa(Color c, float alfa) => new Color(c.r, c.g, c.b, alfa);

    // ---------- Formatos ----------

    static CultureInfo cultura;
    static CultureInfo Cultura
    {
        get
        {
            if (cultura == null)
            {
                try { cultura = new CultureInfo("es-CL"); }
                catch (Exception) { cultura = CultureInfo.InvariantCulture; }
            }
            return cultura;
        }
    }

    static readonly string[] Meses = { "ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic" };
    static readonly string[] Dias = { "dom", "lun", "mar", "mié", "jue", "vie", "sáb" };

    public static string Num(int n) => n.ToString("N0", Cultura);
    public static string Num(float n, string formato) => n.ToString(formato, Cultura);
    public static string Pct(float fraccion) => (fraccion * 100f).ToString("0.0", Cultura) + " %";
    public static string Ms(float segundos) => segundos < 0f ? "–" : Mathf.RoundToInt(segundos * 1000f) + " ms";

    public static string Duracion(float segundos)
    {
        int s = Mathf.Max(0, Mathf.RoundToInt(segundos));
        if (s < 60) return s + " s";
        if (s < 3600) return (s / 60) + " min " + (s % 60).ToString("00") + " s";
        return (s / 3600) + " h " + (s % 3600 / 60).ToString("00") + " min";
    }

    public static string FechaCorta(DateTime f) => f.Day + " " + Meses[f.Month - 1];
    public static string FechaHora(DateTime f) => FechaCorta(f) + "  " + Hora(f);
    public static string Hora(DateTime f) => f.Hour.ToString("00") + ":" + f.Minute.ToString("00");

    // Etiqueta para el eje X de un gráfico de partidas.
    // Si todas las partidas son del mismo día, poner la fecha en cada punto no sirve
    // (dice "28 nov" en todos lados), así que en ese caso mostramos la hora.
    public static string EtiquetaPartida(DateTime f, DateTime primera, DateTime ultima)
    {
        return primera.Date == ultima.Date ? Hora(f) : FechaCorta(f);
    }
    public static string FechaLarga(DateTime f) => f.Day + " " + Meses[f.Month - 1] + " " + f.Year;
    public static string DiaSemana(DateTime f) => Dias[(int)f.DayOfWeek];

    // "hace 5 min", "hace 2 días"
    public static string Hace(DateTime f)
    {
        TimeSpan t = DateTime.Now - f;
        if (t.TotalMinutes < 1) return "recién";
        if (t.TotalHours < 1) return "hace " + (int)t.TotalMinutes + " min";
        if (t.TotalDays < 1) return "hace " + (int)t.TotalHours + " h";
        if (t.TotalDays < 2) return "ayer";
        if (t.TotalDays < 30) return "hace " + (int)t.TotalDays + " días";
        return FechaLarga(f);
    }

    // Diferencia con signo, por ejemplo "+320" o "−45"
    public static string ConSigno(int n) => (n > 0 ? "+" : n < 0 ? "−" : "±") + Num(Mathf.Abs(n));
}
