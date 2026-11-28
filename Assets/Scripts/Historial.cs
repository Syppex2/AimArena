using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// ¿QUÉ ES UNA SESIÓN?
// Es el resumen de UNA partida jugada: qué modo, en qué dificultad, cuántos puntos,
// qué precisión, cuándo se jugó, etc. Es como una fila en una planilla de Excel.
// [Serializable] significa "esto se puede guardar en un archivo".
[Serializable]
public class Sesion
{
    public string modo;          // Identificador del modo, por ejemplo "gridshot"
    public int dificultad;       // 0 = Fácil, 1 = Normal, 2 = Difícil
    public int puntaje;
    public float precision;      // De 0 a 1 (0,85 significa 85 %)
    public int aciertos;
    public int disparos;
    public float reaccion;       // Tiempo de reacción promedio en segundos (-1 si el modo no lo mide)
    public int mejorRacha;
    public float duracion;       // Cuántos segundos duró la partida
    public long fecha;           // Momento en que terminó, en segundos desde 1970 (así se guardan las fechas en informática)
    public bool record;          // ¿Fue un nuevo récord?

    // Convierte esos segundos a una fecha normal con la hora de tu computador
    public DateTime Fecha => DateTimeOffset.FromUnixTimeSeconds(fecha).LocalDateTime;
}

// ¿QUÉ ES EL HISTORIAL?
// Es la lista de TODAS las partidas que has jugado, guardada en un archivo de tu computador
// (historial.json). Gracias a esta lista podemos dibujar gráficos con tus datos reales:
// cómo ha subido tu puntaje, tu precisión, cuántas partidas jugaste por día, etc.
//
// El archivo es de tipo JSON, que es simplemente texto ordenado, por ejemplo:
//   {"modo":"gridshot","puntaje":12340,"precision":0.91, ...}
// Unity trae JsonUtility, que convierte nuestras clases a ese texto y de vuelta.
public static class Historial
{
    // Todo lo que va dentro del archivo
    [Serializable]
    class Archivo
    {
        public int version = 1;
        public string nombre = "";
        public List<Sesion> sesiones = new List<Sesion>();
    }

    const int MaximoSesiones = 5000;   // Para que el archivo no crezca para siempre
    static Archivo datos;

    // Application.persistentDataPath es una carpeta que Unity reserva para guardar datos del juego
    static string Ruta => Path.Combine(Application.persistentDataPath, "historial.json");

    // La primera vez que alguien pide los datos, se leen del archivo. Las siguientes veces ya están en memoria.
    static Archivo D
    {
        get
        {
            if (datos == null) Cargar();
            return datos;
        }
    }

    static void Cargar()
    {
        try
        {
            if (File.Exists(Ruta)) datos = JsonUtility.FromJson<Archivo>(File.ReadAllText(Ruta));
        }
        catch (Exception e)
        {
            // Si el archivo está dañado no queremos que el juego se caiga: avisamos y partimos de cero
            Debug.LogWarning("AimArena: no se pudo leer el historial (" + e.Message + ")");
        }
        if (datos == null) datos = new Archivo();
        if (datos.sesiones == null) datos.sesiones = new List<Sesion>();
    }

    static void Guardar()
    {
        try { File.WriteAllText(Ruta, JsonUtility.ToJson(datos)); }
        catch (Exception e) { Debug.LogWarning("AimArena: no se pudo guardar el historial (" + e.Message + ")"); }
    }

    // Todas las partidas, de la más antigua a la más nueva
    public static List<Sesion> Todas => D.sesiones;

    public static int Cantidad => D.sesiones.Count;

    public static void Agregar(Sesion s)
    {
        D.sesiones.Add(s);
        if (D.sesiones.Count > MaximoSesiones) D.sesiones.RemoveRange(0, D.sesiones.Count - MaximoSesiones);
        Guardar();
    }

    // Filtra la lista: solo un modo (o todos si es null), una dificultad (o todas si es -1)
    // y solo las partidas jugadas después de cierta fecha.
    public static List<Sesion> Filtrar(string modo, int dificultad = -1, DateTime? desde = null)
    {
        List<Sesion> lista = new List<Sesion>();
        foreach (Sesion s in D.sesiones)
        {
            if (modo != null && s.modo != modo) continue;
            if (dificultad >= 0 && s.dificultad != dificultad) continue;
            if (desde.HasValue && s.Fecha < desde.Value) continue;
            lista.Add(s);
        }
        return lista;
    }

    public static Sesion Ultima => D.sesiones.Count > 0 ? D.sesiones[D.sesiones.Count - 1] : null;

    // El nombre que el jugador eligió en su perfil
    public static string Nombre
    {
        get => string.IsNullOrEmpty(D.nombre) ? "Jugador" : D.nombre;
        set
        {
            D.nombre = value == null ? "" : value.Trim();
            Guardar();
        }
    }

    public static void Borrar()
    {
        D.sesiones.Clear();
        Guardar();
    }
}
