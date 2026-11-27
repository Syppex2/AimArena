using UnityEngine;

// Efectos de sonido generados por código (ondas simples), así el proyecto no depende de archivos de audio.
public static class Sonidos
{
    static AudioSource fuente;
    static AudioClip acierto, cabeza, fallo, cuenta, inicio, fin, error, clic, tick, record;

    public static void Inicializar(GameObject dueno)
    {
        fuente = dueno.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;

        acierto = Tono("acierto", 950f, 1500f, 0.07f, 0.55f);
        cabeza = Tono("cabeza", 1500f, 2300f, 0.11f, 0.6f);
        fallo = Tono("fallo", 240f, 120f, 0.08f, 0.35f);
        cuenta = Tono("cuenta", 660f, 660f, 0.12f, 0.5f);
        inicio = Tono("inicio", 990f, 990f, 0.28f, 0.55f);
        fin = Tono("fin", 620f, 260f, 0.45f, 0.55f);
        error = Tono("error", 170f, 140f, 0.22f, 0.6f, true);
        clic = Tono("clic", 1300f, 1100f, 0.03f, 0.3f);
        tick = Tono("tick", 1800f, 1800f, 0.02f, 0.18f);
        record = Tono("record", 880f, 1760f, 0.5f, 0.55f);

        AudioListener.volume = Configuracion.Volumen;
    }

    // Crea un tono que va de frecuenciaInicial a frecuenciaFinal y se apaga de a poco.
    static AudioClip Tono(string nombre, float frecuenciaInicial, float frecuenciaFinal, float duracion,
                          float volumen, bool aspero = false)
    {
        const int muestrasPorSegundo = 44100;
        int total = Mathf.Max(1, (int)(muestrasPorSegundo * duracion));
        float[] datos = new float[total];
        float fase = 0f;

        for (int i = 0; i < total; i++)
        {
            float t = i / (float)total;
            float frecuencia = Mathf.Lerp(frecuenciaInicial, frecuenciaFinal, t);
            fase += 2f * Mathf.PI * frecuencia / muestrasPorSegundo;

            float onda = Mathf.Sin(fase);
            if (aspero) onda = Mathf.Sign(onda) * 0.6f + onda * 0.4f; // más "eléctrico"

            float ataque = Mathf.Clamp01(i / (muestrasPorSegundo * 0.004f));
            float caida = Mathf.Pow(1f - t, 2f);
            datos[i] = onda * volumen * ataque * caida;
        }

        AudioClip clip = AudioClip.Create(nombre, total, 1, muestrasPorSegundo, false);
        clip.SetData(datos, 0);
        return clip;
    }

    static void Tocar(AudioClip clip, float volumen = 1f)
    {
        if (fuente != null && clip != null) fuente.PlayOneShot(clip, volumen);
    }

    public static void Acierto(bool esCabeza) => Tocar(esCabeza ? cabeza : acierto);
    public static void Fallo() => Tocar(fallo);
    public static void Cuenta() => Tocar(cuenta);
    public static void Inicio() => Tocar(inicio);
    public static void Fin() => Tocar(fin);
    public static void Error() => Tocar(error);
    public static void Clic() => Tocar(clic);
    public static void Tick() => Tocar(tick);
    public static void Record() => Tocar(record);
}
