using UnityEngine;

// Supervivencia: los objetivos se encogen hasta desaparecer y cada vez salen más rápido.
// Cada objetivo que se escapa quita una vida. Se juega hasta perder las tres.
public class ModoSupervivencia : ModoBase
{
    float temporizador;

    public override bool PorTiempo => false;
    int Nivel => 1 + (int)(tiempoJugado / 10f);

    public override void Preparar() => vidas = vidasMaximas;

    public override void Actualizar(float dt)
    {
        float intervalo = Mathf.Max(0.32f, 1.05f - tiempoJugado * 0.012f) / FactorVel;
        float duracion = Mathf.Max(1.0f, 2.6f - tiempoJugado * 0.025f) / FactorVel;

        temporizador -= dt;
        if (temporizador <= 0f && objetivos.Count < 7)
        {
            Aparecer(duracion);
            temporizador = intervalo;
        }
        estado = "Nivel " + Nivel;
    }

    void Aparecer(float duracion)
    {
        Vector3 pos = Vector3.zero;
        for (int intento = 0; intento < 20; intento++)
        {
            pos = FrenteAleatorio(6f, -1.2f, 3f, 12f);
            bool libre = true;
            foreach (Objetivo otro in objetivos)
                if (Vector3.Distance(otro.posicionBase, pos) < 1.3f) libre = false;
            if (libre) break;
        }
        Objetivo o = NuevaEsfera(pos, 0.42f * FactorTam, info.color);
        o.tiempoVida = duracion;
        o.encoger = true;
    }

    public override void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        SumarAcierto(o, 100 + 10 * (Nivel - 1), false);
        Destruir(o, true);
    }

    public override void AlExpirar(Objetivo o)
    {
        Destruir(o, false);
        PerderVida();
    }

    protected override void AgregarExtras(Resultado r)
    {
        r.Fila("Tiempo sobrevivido", tiempoJugado.ToString("0.0") + " s");
        r.Fila("Nivel alcanzado", Nivel.ToString());
    }
}

// Lluvia de objetivos: caen desde arriba cada vez más rápido. Si uno toca el suelo se pierde una vida.
// Acertarles cuando todavía están arriba da más puntos.
public class ModoLluvia : ModoBase
{
    const float AlturaInicio = 4.6f;   // Sobre la altura de los ojos
    const float Suelo = 0.45f;
    float temporizador;

    public override bool PorTiempo => false;

    public override void Preparar() => vidas = vidasMaximas;

    public override void Actualizar(float dt)
    {
        float intervalo = Mathf.Max(0.38f, 1.1f - tiempoJugado * 0.012f) / FactorVel;
        temporizador -= dt;
        if (temporizador <= 0f)
        {
            float caida = Mathf.Min(5f, 1.3f + tiempoJugado * 0.04f) * FactorVel;
            Objetivo o = NuevaEsfera(Frente(Random.Range(-6f, 6f), AlturaInicio, Random.Range(11f, 13f)), 0.4f * FactorTam, info.color);
            o.velocidad = Vector3.down * caida;
            o.movimiento = Caer;
            temporizador = intervalo;
        }
        estado = "Velocidad x" + (Mathf.Min(5f, 1.3f + tiempoJugado * 0.04f) / 1.3f).ToString("0.0");
    }

    void Caer(Objetivo o, float dt)
    {
        o.transform.position += o.velocidad * dt;
        if (o.transform.position.y < Suelo)
        {
            juego.efectos.Explosion(o.transform.position, new Color(0.5f, 0.5f, 0.55f), 8);
            Destruir(o, false);
            PerderVida();
        }
    }

    public override void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        float alto = Mathf.InverseLerp(Suelo, Arena.AlturaOjos + AlturaInicio, o.transform.position.y);
        SumarAcierto(o, 100 + Mathf.RoundToInt(100f * alto), false);
        Destruir(o, true);
    }

    protected override void AgregarExtras(Resultado r) =>
        r.Fila("Tiempo sobrevivido", tiempoJugado.ToString("0.0") + " s");
}
