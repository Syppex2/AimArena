using UnityEngine;

// ¿QUÉ ES ESTO?
// La música de fondo. Las pistas NO las hicimos nosotros: son "80s Hidden Lab" de Centurion_of_war,
// publicadas en OpenGameArt con licencia CC0 (dominio público). Están en Assets/Resources/Musica
// junto a un archivo CREDITOS.txt.
//
// Hay dos pistas: una tranquila para los menús y otra más intensa para las partidas.
// Al cambiar de una a otra no se corta de golpe: una baja de volumen mientras la otra sube
// (eso se llama "crossfade" o fundido cruzado). En la pausa la música baja un poco.
public class Musica : MonoBehaviour
{
    static Musica instancia;

    AudioSource a, b;          // Dos reproductores para poder hacer el fundido cruzado
    AudioSource activo;
    AudioClip menu, partida;
    bool enPausa;

    public static void Crear(GameObject dueno)
    {
        instancia = dueno.AddComponent<Musica>();
        instancia.menu = Resources.Load<AudioClip>("Musica/menu");
        instancia.partida = Resources.Load<AudioClip>("Musica/partida");
        instancia.a = instancia.NuevoReproductor();
        instancia.b = instancia.NuevoReproductor();
    }

    AudioSource NuevoReproductor()
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.loop = true;            // Cuando termina, vuelve a empezar
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = 0f;
        s.ignoreListenerPause = true;
        return s;
    }

    public static void Menu() { if (instancia != null) instancia.Cambiar(instancia.menu); }
    public static void Partida() { if (instancia != null) instancia.Cambiar(instancia.partida); }
    public static void Pausar(bool pausado) { if (instancia != null) instancia.enPausa = pausado; }

    void Cambiar(AudioClip clip)
    {
        enPausa = false;
        if (clip == null || (activo != null && activo.clip == clip)) return;
        AudioSource nuevo = activo == a ? b : a;
        nuevo.clip = clip;
        nuevo.volume = 0f;
        nuevo.Play();
        activo = nuevo;
    }

    void Update()
    {
        // Volumen objetivo: el de Ajustes, y la mitad si el juego está en pausa
        float objetivo = Configuracion.VolumenMusica * (enPausa ? 0.45f : 1f);
        float paso = Time.unscaledDeltaTime / 1.2f;   // El fundido dura más o menos 1,2 segundos
        foreach (AudioSource s in new[] { a, b })
        {
            float destino = s == activo ? objetivo : 0f;
            s.volume = Mathf.MoveTowards(s.volume, destino, paso);
            if (s != activo && s.volume <= 0f && s.isPlaying) s.Stop();
        }
    }
}
