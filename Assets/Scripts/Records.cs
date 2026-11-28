using UnityEngine;

// ¿QUÉ ES ESTO?
// Guarda tus mejores marcas: el mejor puntaje, la mejor precisión y cuántas partidas jugaste,
// separadas por modo y por dificultad. Usa PlayerPrefs (la "libreta" de Unity, ver Configuracion.cs).
//
// Cada dato se guarda con un nombre armado así: "rec_puntaje_gridshot_1"
// (dato _ modo _ dificultad). Así no se mezclan los récords de distintos modos.
public static class Records
{
    static string Clave(string dato, string modo, int dificultad) => $"rec_{dato}_{modo}_{dificultad}";

    public static int MejorPuntaje(string modo, int dificultad) =>
        PlayerPrefs.GetInt(Clave("puntaje", modo, dificultad), 0);

    public static float MejorPrecision(string modo, int dificultad) =>
        PlayerPrefs.GetFloat(Clave("precision", modo, dificultad), 0f);

    public static int Partidas(string modo, int dificultad) =>
        PlayerPrefs.GetInt(Clave("partidas", modo, dificultad), 0);

    public static int PartidasTotales(string modo)
    {
        int total = 0;
        for (int d = 0; d < 3; d++) total += Partidas(modo, d);
        return total;
    }

    // Registra una partida terminada. Devuelve true si fue un nuevo récord de puntaje.
    public static bool Registrar(string modo, int dificultad, int puntaje, float precision)
    {
        PlayerPrefs.SetInt(Clave("partidas", modo, dificultad), Partidas(modo, dificultad) + 1);

        if (precision > MejorPrecision(modo, dificultad))
            PlayerPrefs.SetFloat(Clave("precision", modo, dificultad), precision);

        bool nuevo = puntaje > MejorPuntaje(modo, dificultad);
        if (nuevo) PlayerPrefs.SetInt(Clave("puntaje", modo, dificultad), puntaje);

        PlayerPrefs.Save();
        return nuevo;
    }

    // Si los récords están vacíos pero el historial tiene partidas, los rearma desde el historial.
    // ¿Cuándo pasa? Por ejemplo, al abrir el .exe por primera vez después de jugar en el editor de Unity:
    // el historial es un archivo compartido, pero PlayerPrefs del editor y del .exe son libretas distintas.
    // Se revisa una sola vez; después cada partida nueva se registra normal.
    public static void RellenarDesdeHistorial()
    {
        if (PlayerPrefs.GetInt("rec_revisado", 0) == 1) return;

        bool hayRecords = false;
        foreach (Sesion s in Historial.Todas)
            if (Partidas(s.modo, s.dificultad) > 0) { hayRecords = true; break; }

        if (!hayRecords)
            foreach (Sesion s in Historial.Todas)
            {
                PlayerPrefs.SetInt(Clave("partidas", s.modo, s.dificultad), Partidas(s.modo, s.dificultad) + 1);
                if (s.precision > MejorPrecision(s.modo, s.dificultad))
                    PlayerPrefs.SetFloat(Clave("precision", s.modo, s.dificultad), s.precision);
                if (s.puntaje > MejorPuntaje(s.modo, s.dificultad))
                    PlayerPrefs.SetInt(Clave("puntaje", s.modo, s.dificultad), s.puntaje);
            }

        PlayerPrefs.SetInt("rec_revisado", 1);
        PlayerPrefs.Save();
    }

    public static void BorrarTodo(System.Collections.Generic.IEnumerable<InfoModo> modos)
    {
        foreach (InfoModo m in modos)
            for (int d = 0; d < 3; d++)
            {
                PlayerPrefs.DeleteKey(Clave("puntaje", m.id, d));
                PlayerPrefs.DeleteKey(Clave("precision", m.id, d));
                PlayerPrefs.DeleteKey(Clave("partidas", m.id, d));
            }
        PlayerPrefs.Save();
    }
}
