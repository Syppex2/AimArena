using System.Collections.Generic;
using UnityEngine;

// ¿QUÉ ES ESTO?
// Todos los efectos de sonido del juego. No usan archivos de audio: cada sonido se "fabrica"
// con matemáticas al abrir el juego (ver la función Tono). Un sonido es una onda que sube y baja
// muchas veces por segundo; mientras más rápido sube y baja, más agudo se escucha (eso es la frecuencia, en Hz).
//
// ¿CÓMO SE EVITA QUE SUENE REPETITIVO?
//   1) Cada acierto se toca con un tono un poquito distinto (al azar) y más agudo mientras más larga es tu racha.
//   2) Cada categoría de ejercicio tiene su propio sonido de acierto.
//   3) La interfaz tiene sus propios sonidos: pasar el mouse, navegar, confirmar y volver.
//
// Usamos varias "bocinas" (AudioSource) que se turnan: así dos sonidos seguidos pueden tener
// distinto tono sin pisarse entre ellos.
public static class Sonidos
{
    static readonly List<AudioSource> fuentes = new List<AudioSource>();
    static int siguiente;

    static AudioClip cabeza, fallo, cuenta, inicio, fin, error, clic, tick, record;
    static AudioClip hover, navegar, confirmar, volver, pausa;
    static readonly Dictionary<string, AudioClip> aciertoPorCategoria = new Dictionary<string, AudioClip>();
    static AudioClip aciertoGeneral;
    static string categoriaActual = "";
    static float ultimoHover;

    public static void Inicializar(GameObject dueno)
    {
        fuentes.Clear();
        siguiente = 0;
        for (int i = 0; i < 6; i++)
        {
            AudioSource f = dueno.AddComponent<AudioSource>();
            f.playOnAwake = false;
            f.spatialBlend = 0f;   // 0 = el sonido no depende de dónde esté la cámara
            fuentes.Add(f);
        }

        // Tono(nombre, frecuencia inicial, frecuencia final, duración en segundos, volumen, forma de la onda)
        aciertoGeneral = Tono("acierto", 950f, 1500f, 0.07f, 0.55f);
        aciertoPorCategoria["Clic"] = aciertoGeneral;
        aciertoPorCategoria["Precisión"] = Tono("acierto_precision", 1700f, 2500f, 0.05f, 0.5f);
        aciertoPorCategoria["Seguimiento"] = Tono("acierto_seguimiento", 1200f, 1600f, 0.06f, 0.45f, Forma.Triangular);
        aciertoPorCategoria["Reacción"] = Tono("acierto_reaccion", 700f, 1400f, 0.09f, 0.5f, Forma.Triangular);
        aciertoPorCategoria["Supervivencia"] = Tono("acierto_supervivencia", 820f, 1320f, 0.08f, 0.5f, Forma.ConArmonico);
        aciertoPorCategoria["Movimiento"] = Tono("acierto_movimiento", 420f, 220f, 0.09f, 0.65f, Forma.ConArmonico);
        aciertoPorCategoria["Orientación"] = Tono("acierto_orientacion", 1250f, 1850f, 0.08f, 0.5f, Forma.ConArmonico);

        cabeza = Tono("cabeza", 1500f, 2300f, 0.11f, 0.6f);
        fallo = Tono("fallo", 240f, 120f, 0.08f, 0.32f);
        cuenta = Tono("cuenta", 660f, 660f, 0.12f, 0.5f);
        inicio = Tono("inicio", 990f, 990f, 0.28f, 0.55f);
        fin = Tono("fin", 620f, 260f, 0.45f, 0.55f);
        error = Tono("error", 170f, 140f, 0.22f, 0.6f, Forma.Aspera);
        clic = Tono("clic", 1300f, 1100f, 0.03f, 0.28f);
        tick = Tono("tick", 1800f, 1800f, 0.02f, 0.18f);
        record = Tono("record", 880f, 1760f, 0.5f, 0.55f, Forma.ConArmonico);

        // Sonidos de la interfaz: suaves y cortos para no cansar
        hover = Tono("hover", 2600f, 2600f, 0.012f, 0.06f);
        navegar = Tono("navegar", 760f, 980f, 0.06f, 0.22f, Forma.Triangular);
        confirmar = Tono("confirmar", 640f, 1280f, 0.14f, 0.35f, Forma.ConArmonico);
        volver = Tono("volver", 900f, 600f, 0.07f, 0.22f, Forma.Triangular);
        pausa = Tono("pausa", 520f, 390f, 0.12f, 0.3f, Forma.Triangular);

        AudioListener.volume = Configuracion.Volumen;
    }

    // Formas de onda: cambian el "color" del sonido aunque la nota sea la misma
    enum Forma { Suave, Triangular, ConArmonico, Aspera }

    // Fabrica un sonido que va de una frecuencia a otra y se apaga de a poco.
    // Un AudioClip es una lista de números entre -1 y 1 (muestras); 44.100 muestras = 1 segundo de sonido.
    static AudioClip Tono(string nombre, float frecuenciaInicial, float frecuenciaFinal, float duracion, float volumen, Forma forma = Forma.Suave)
    {
        const int muestrasPorSegundo = 44100;
        int total = Mathf.Max(1, (int)(muestrasPorSegundo * duracion));
        float[] datos = new float[total];
        float fase = 0f;

        for (int i = 0; i < total; i++)
        {
            float t = i / (float)total;                                     // Va de 0 (inicio) a 1 (final)
            float frecuencia = Mathf.Lerp(frecuenciaInicial, frecuenciaFinal, t);
            fase += 2f * Mathf.PI * frecuencia / muestrasPorSegundo;

            float onda = Mathf.Sin(fase);
            switch (forma)
            {
                case Forma.Triangular: onda = Mathf.Asin(Mathf.Sin(fase)) * 0.63662f; break;   // Más suave y "redonda"
                case Forma.ConArmonico: onda = onda * 0.75f + Mathf.Sin(fase * 2f) * 0.25f; break; // Le suma la misma nota una octava arriba
                case Forma.Aspera: onda = Mathf.Sign(onda) * 0.6f + onda * 0.4f; break;          // Más "eléctrica"
            }

            float ataque = Mathf.Clamp01(i / (muestrasPorSegundo * 0.004f));  // Entra en 4 milisegundos (evita un "click")
            float caida = Mathf.Pow(1f - t, 2f);                              // Se apaga de a poco
            datos[i] = onda * volumen * ataque * caida;
        }

        AudioClip clip = AudioClip.Create(nombre, total, 1, muestrasPorSegundo, false);
        clip.SetData(datos, 0);
        return clip;
    }

    // Toca un sonido con cierto tono (1 = normal, 1.1 = un 10 % más agudo)
    static void Tocar(AudioClip clip, float tono = 1f, float volumen = 1f)
    {
        if (fuentes.Count == 0 || clip == null) return;
        AudioSource f = fuentes[siguiente];
        siguiente = (siguiente + 1) % fuentes.Count;
        f.pitch = tono;
        f.PlayOneShot(clip, volumen);
    }

    // Lo llama Juego al empezar una partida, para usar el sonido de esa categoría
    public static void UsarCategoria(string categoria) => categoriaActual = categoria ?? "";

    // Acierto: tono un poco al azar y más agudo con la racha (hasta un 12 % con racha de 20)
    public static void Acierto(bool esCabeza, int racha = 0)
    {
        float tono = 1f + Mathf.Min(racha, 20) * 0.006f + Random.Range(-0.035f, 0.035f);
        if (esCabeza) { Tocar(cabeza, tono); return; }
        AudioClip clip = aciertoPorCategoria.TryGetValue(categoriaActual, out AudioClip c) ? c : aciertoGeneral;
        Tocar(clip, tono);
    }

    public static void Fallo() => Tocar(fallo, Random.Range(0.92f, 1.08f));
    public static void Cuenta() => Tocar(cuenta);
    public static void Inicio() => Tocar(inicio);
    public static void Fin() => Tocar(fin);
    public static void Error() => Tocar(error, Random.Range(0.95f, 1.05f));
    public static void Clic() => Tocar(clic, Random.Range(0.97f, 1.03f));
    public static void Tick() => Tocar(tick, Random.Range(0.96f, 1.04f));
    public static void Record() => Tocar(record);
    public static void Navegar() => Tocar(navegar);
    public static void Confirmar() => Tocar(confirmar);
    public static void Volver() => Tocar(volver);
    public static void Pausa() => Tocar(pausa);

    // Al pasar el mouse por encima: muy suave y como máximo cada 40 milisegundos
    public static void Hover()
    {
        if (Time.unscaledTime - ultimoHover < 0.04f) return;
        ultimoHover = Time.unscaledTime;
        Tocar(hover, Random.Range(0.98f, 1.02f));
    }
}
