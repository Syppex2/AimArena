using UnityEngine;

// Reflejos: 10 rondas. Hay que esperar a que aparezca el objetivo y dispararle de inmediato.
// Disparar antes de tiempo resta puntos.
public class ModoReflejos : ModoBase
{
    enum Fase { Esperando, Visible, Pausa }

    const int Rondas = 10;
    Fase fase;
    int ronda, anticipados, lentos;
    float temporizador;
    Objetivo objetivo;

    public override bool PorTiempo => false;

    public override void Preparar() => SiguienteRonda();

    void SiguienteRonda()
    {
        ronda++;
        if (ronda > Rondas)
        {
            terminado = true;
            return;
        }
        fase = Fase.Esperando;
        temporizador = Random.Range(1.2f, 3.2f);
        estado = "Ronda " + ronda + " / " + Rondas;
        juego.interfaz.MensajeCentro("Espera...", -1f, new Color(1f, 1f, 1f, 0.7f));
    }

    public override void Actualizar(float dt)
    {
        switch (fase)
        {
            case Fase.Esperando:
                temporizador -= dt;
                if (temporizador <= 0f)
                {
                    objetivo = NuevaEsfera(FrenteAleatorio(2.5f, -0.6f, 1.4f, 10f), 0.55f * FactorTam, info.color);
                    objetivo.animarEscala = false;
                    objetivo.transform.localScale = objetivo.escalaBase;
                    fase = Fase.Visible;
                    juego.interfaz.OcultarMensaje();
                }
                break;

            case Fase.Visible:
                if (objetivo != null && objetivo.edad > 1.5f)
                {
                    lentos++;
                    racha = 0;
                    Destruir(objetivo, false);
                    juego.interfaz.MensajeCentro("Muy lento", 0.8f, new Color(1f, 0.5f, 0.3f));
                    Sonidos.Error();
                    fase = Fase.Pausa;
                    temporizador = 0.9f;
                }
                break;

            case Fase.Pausa:
                temporizador -= dt;
                if (temporizador <= 0f) SiguienteRonda();
                break;
        }
    }

    public override void Disparar()
    {
        if (fase == Fase.Pausa) return;

        if (fase == Fase.Esperando)
        {
            disparos++;
            anticipados++;
            racha = 0;
            puntaje = Mathf.Max(0, puntaje - 200);
            temporizador = Random.Range(1.2f, 3.2f);
            Sonidos.Error();
            juego.interfaz.MensajeCentro("¡Muy pronto!  -200", 0.9f, new Color(1f, 0.35f, 0.35f));
            return;
        }

        base.Disparar();
    }

    public override void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        float ms = o.edad * 1000f;
        int puntos = Mathf.Max(50, Mathf.RoundToInt(1000f - (ms - 150f) * 2.5f));
        SumarAcierto(o, puntos, false);
        Destruir(o, true);
        juego.interfaz.MensajeCentro(Mathf.RoundToInt(ms) + " ms", 0.9f, info.color);
        fase = Fase.Pausa;
        temporizador = 0.9f;
    }

    protected override void AgregarExtras(Resultado r)
    {
        float mejor = -1f;
        foreach (float t in reacciones) if (mejor < 0f || t < mejor) mejor = t;
        r.Fila("Mejor reacción", Ms(mejor));
        r.Fila("Disparos anticipados", anticipados.ToString());
        r.Fila("Objetivos dejados pasar", lentos.ToString());
    }
}

// Galería de tiro: aparecen muñecos rojos (enemigos) y azules (civiles).
// Al enemigo se le dispara (la cabeza vale el doble); al civil no.
public class ModoGaleria : ModoBase
{
    static readonly Color Enemigo = new Color(0.95f, 0.28f, 0.25f);
    static readonly Color Civil = new Color(0.30f, 0.55f, 1f);
    const float Escondido = -1.95f;

    float temporizador;
    int civilesHeridos, escapados;

    public override void Actualizar(float dt)
    {
        temporizador -= dt;
        if (temporizador <= 0f && objetivos.Count < 3)
        {
            Aparecer();
            temporizador = Random.Range(0.5f, 0.9f) / FactorVel;
        }
    }

    void Aparecer()
    {
        Vector3 pies = Vector3.zero;
        for (int intento = 0; intento < 20; intento++)
        {
            pies = new Vector3(Random.Range(-9f, 9f), 0f, Random.Range(9f, 20f));
            bool libre = true;
            foreach (Objetivo otro in objetivos)
                if (Vector3.Distance(otro.posicionBase, pies) < 2f) libre = false;
            if (libre) break;
        }

        bool civil = Random.value < 0.28f;
        Objetivo o = NuevoMuneco(pies + Vector3.up * Escondido, civil ? Civil : Enemigo, false);
        o.esCivil = civil;
        o.posicionBase = pies;
        o.tiempoVida = Random.Range(1.8f, 2.6f) / FactorVel;
        o.dato = Random.value < 0.5f ? Random.Range(-1.6f, 1.6f) * FactorVel : 0f; // Algunos caminan de lado
        o.movimiento = Mover;
    }

    // Sube desde el suelo, camina un poco y vuelve a bajar antes de desaparecer
    static void Mover(Objetivo o, float dt)
    {
        float subir = Mathf.Clamp01(o.edad / 0.15f);
        float bajar = Mathf.Clamp01((o.tiempoVida - o.edad) / 0.15f);
        float h = Mathf.Min(subir, bajar);

        Vector3 pos = o.posicionBase + Vector3.right * (o.dato * o.edad);
        pos.x = Mathf.Clamp(pos.x, -11f, 11f);
        pos.y = Mathf.Lerp(Escondido, 0f, h);
        o.transform.position = pos;
    }

    public override void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        if (o.esCivil)
        {
            civilesHeridos++;
            racha = 0;
            puntaje -= 250;
            Sonidos.Error();
            juego.interfaz.Popup("-250", Civil);
            juego.interfaz.MensajeCentro("¡Era un civil!", 0.7f, Civil);
            Destruir(o, true);
            return;
        }

        SumarAcierto(o, cabeza ? 200 : 100, cabeza);
        Destruir(o, true);
    }

    public override void AlExpirar(Objetivo o)
    {
        if (!o.esCivil)
        {
            escapados++;
            racha = 0;
        }
        Destruir(o, false);
    }

    protected override void AgregarExtras(Resultado r)
    {
        r.Fila("Disparos a la cabeza", cabezas.ToString());
        r.Fila("Civiles heridos", civilesHeridos.ToString());
        r.Fila("Enemigos que escaparon", escapados.ToString());
    }
}
