using UnityEngine;

// Modos de seguimiento (tracking): se mantiene apretado el clic y hay que tener la mira
// encima del objetivo el mayor tiempo posible. Cada segundo encima vale 100 puntos.
//
// Cómo se mide: en cada frame se lanza el rayo de la mira. Si toca al objetivo mientras el clic
// está apretado, se suma el tiempo de ese frame (dt) al "tiempo sobre el objetivo".
// La precisión es: tiempo sobre el objetivo / tiempo con el clic apretado.
public abstract class ModoTracking : ModoBase
{
    protected Objetivo objetivo;
    float tiempoEnObjetivo, tiempoMantenido, puntosExactos, acumuladorTick;
    float seguidoActual, mejorSeguido;

    public override bool Mantener => true;
    public override float Precision => tiempoMantenido > 0f ? tiempoEnObjetivo / tiempoMantenido : 0f;

    protected abstract Vector3 PosicionInicial { get; }
    protected abstract void Mover(Objetivo o, float dt);

    public override void Preparar()
    {
        objetivo = NuevaEsfera(PosicionInicial, 0.45f * FactorTam, info.color);
        objetivo.movimiento = Mover;
    }

    public override void Actualizar(float dt)
    {
        bool encima = juego.Apuntar(out Objetivo o, out _, out _) && o == objetivo;
        bool disparando = Entrada.DisparoMantenido();

        if (disparando)
        {
            tiempoMantenido += dt;
            if (encima)
            {
                tiempoEnObjetivo += dt;
                puntosExactos += 100f * dt;
                puntaje = Mathf.RoundToInt(puntosExactos);
                seguidoActual += dt;
                if (seguidoActual > mejorSeguido) mejorSeguido = seguidoActual;

                acumuladorTick += dt;
                if (acumuladorTick >= 0.12f)
                {
                    acumuladorTick = 0f;
                    Sonidos.Tick();
                }
            }
            else seguidoActual = 0f;
        }
        else seguidoActual = 0f;

        // Se ilumina con el color del modo cuando la mira está encima
        objetivo.Pintar(encima ? info.color : new Color(0.85f, 0.88f, 0.95f));
        estado = "En el objetivo: " + Mathf.RoundToInt(Precision * 100f) + " %";
    }

    public override Resultado ObtenerResultado()
    {
        Resultado r = new Resultado { puntaje = puntaje, precision = Precision };
        r.Fila("Precisión de seguimiento", Porcentaje(Precision));
        r.Fila("Tiempo sobre el objetivo", tiempoEnObjetivo.ToString("0.0") + " s");
        r.Fila("Tiempo disparando", tiempoMantenido.ToString("0.0") + " s");
        r.Fila("Seguimiento continuo más largo", mejorSeguido.ToString("0.0") + " s");
        return r;
    }
}

// Seguimiento suave: el objetivo viaja entre puntos al azar con movimientos fluidos.
public class ModoTrackingSuave : ModoTracking
{
    Vector3 destino, velocidad;
    float cambio;

    protected override Vector3 PosicionInicial => Frente(0f, 0.6f, 12f);

    protected override void Mover(Objetivo o, float dt)
    {
        cambio -= dt;
        if (cambio <= 0f)
        {
            destino = FrenteAleatorio(6f, -0.8f, 2.8f, 12f);
            cambio = Random.Range(0.7f, 1.5f) / FactorVel;
        }
        o.transform.position = Vector3.SmoothDamp(o.transform.position, destino, ref velocidad, 0.55f / FactorVel);
    }
}

// Strafe: el objetivo se mueve de lado a lado cambiando de dirección de golpe,
// como un jugador que hace "ADAD", y a veces salta.
public class ModoTrackingStrafe : ModoTracking
{
    float x, velX, direccion = 1f, cambio, altura, velY;

    protected override Vector3 PosicionInicial => Frente(0f, 0f, 11f);

    protected override void Mover(Objetivo o, float dt)
    {
        float velocidadMax = 4.5f * FactorVel;

        cambio -= dt;
        if (cambio <= 0f)
        {
            if (Random.value < 0.75f) direccion = -direccion;
            cambio = Random.Range(0.25f, 1.0f) / FactorVel;
            if (altura <= 0f && Random.value < 0.18f) velY = 5f;
        }

        velX = Mathf.MoveTowards(velX, direccion * velocidadMax, 45f * dt);
        x += velX * dt;
        if (Mathf.Abs(x) > 6f)
        {
            x = Mathf.Clamp(x, -6f, 6f);
            direccion = -Mathf.Sign(x);
        }

        velY -= 16f * dt;
        altura += velY * dt;
        if (altura < 0f) { altura = 0f; velY = 0f; }

        o.transform.position = Frente(x, altura, 11f);
    }
}
