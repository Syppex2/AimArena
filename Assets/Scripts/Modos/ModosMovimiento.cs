using System.Collections.Generic;
using UnityEngine;

// Duelo en movimiento: el jugador se mueve con WASD y salta por la arena mientras
// tres bots se mueven de lado a lado. Tienen 100 de vida: el cuerpo quita 34 y la cabeza 100.
public class ModoDuelo : ModoBase
{
    static readonly Color ColorBot = new Color(0.95f, 0.30f, 0.28f);
    const int CantidadBots = 3;
    int eliminados;
    readonly List<float> reapariciones = new List<float>();

    public override bool UsaMovimiento => true;
    public override Vector3 PosicionJugador => new Vector3(0f, 0.1f, -9f);

    public override void Preparar()
    {
        for (int i = 0; i < CantidadBots; i++) AparecerBot();
    }

    public override void Actualizar(float dt)
    {
        for (int i = reapariciones.Count - 1; i >= 0; i--)
        {
            reapariciones[i] -= dt;
            if (reapariciones[i] <= 0f)
            {
                reapariciones.RemoveAt(i);
                AparecerBot();
            }
        }
        estado = "Eliminados: " + eliminados;
    }

    void AparecerBot()
    {
        Vector3 jugador = juego.jugador.transform.position;
        Vector3 pies = new Vector3(0f, 0.05f, 20f);
        for (int intento = 0; intento < 30; intento++)
        {
            Vector3 p = new Vector3(Random.Range(-20f, 20f), 0.05f, Random.Range(4f, 31f));
            if (Vector3.Distance(p, jugador) < 9f) continue;
            // Que no aparezca dentro de un obstáculo
            if (Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.3f, 0.45f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
            pies = p;
            break;
        }

        Objetivo o = NuevoMuneco(pies, ColorBot, true);
        o.vida = 100f;
        o.velocidad = Vector3.right;
        o.movimiento = MoverBot;
    }

    // Los bots se mueven en forma lateral respecto al jugador, cambian de dirección seguido y a veces saltan
    void MoverBot(Objetivo o, float dt)
    {
        CharacterController cc = o.GetComponent<CharacterController>();
        Vector3 haciaJugador = juego.jugador.transform.position - o.transform.position;
        haciaJugador.y = 0f;
        if (haciaJugador.sqrMagnitude < 0.01f) haciaJugador = Vector3.forward;
        haciaJugador.Normalize();

        o.dato -= dt;   // Tiempo hasta el próximo cambio de dirección
        if (o.dato <= 0f)
        {
            Vector3 lateral = Vector3.Cross(Vector3.up, haciaJugador) * (Random.value < 0.5f ? -1f : 1f);
            float avance = Random.Range(-0.5f, 0.35f);   // A veces se acerca o se aleja un poco
            o.velocidad = (lateral + haciaJugador * avance).normalized;
            o.dato = Random.Range(0.3f, 1.2f) / FactorVel;
            if (cc.isGrounded && Random.value < 0.2f) o.dato2 = 5.5f;
        }

        // Si se acerca demasiado a los muros, da la vuelta
        Vector3 pos = o.transform.position;
        if ((pos.x < Arena.MinX + 2f && o.velocidad.x < 0f) || (pos.x > Arena.MaxX - 2f && o.velocidad.x > 0f)) o.velocidad.x = -o.velocidad.x;
        if ((pos.z < 2f && o.velocidad.z < 0f) || (pos.z > Arena.MaxZ - 2f && o.velocidad.z > 0f)) o.velocidad.z = -o.velocidad.z;

        if (cc.isGrounded && o.dato2 < 0f) o.dato2 = -2f;   // Velocidad vertical
        o.dato2 -= 20f * dt;

        Vector3 movimiento = o.velocidad * (3.8f * FactorVel) + Vector3.up * o.dato2;
        cc.Move(movimiento * dt);
        o.transform.rotation = Quaternion.LookRotation(haciaJugador);
    }

    public override void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        o.vida -= cabeza ? 100f : 34f;
        if (o.vida <= 0f)
        {
            eliminados++;
            SumarAcierto(o, cabeza ? 150 : 100, cabeza);
            Destruir(o, true);
            reapariciones.Add(0.8f);
        }
        else
        {
            SumarAcierto(null, 25, cabeza);
            o.Destellar();
        }
    }

    public override Resultado ObtenerResultado()
    {
        Resultado r = new Resultado { puntaje = puntaje, precision = Precision };
        r.Fila("Precisión", Porcentaje(Precision));
        r.Fila("Bots eliminados", eliminados.ToString());
        r.Fila("Aciertos / disparos", aciertos + " / " + disparos);
        r.Fila("Disparos a la cabeza", cabezas.ToString());
        r.Fila("Tiempo medio por eliminación", ReaccionMedia() < 0f ? "-" : ReaccionMedia().ToString("0.00") + " s");
        r.Fila("Mejor racha", mejorRacha.ToString());
        return r;
    }
}

// Radar 360°: los objetivos aparecen en cualquier dirección, también detrás.
// Un radar en la pantalla indica dónde están.
public class ModoRadar : ModoBase
{
    public override bool MostrarRadar => true;

    public override void Preparar()
    {
        Aparecer();
        Aparecer();
    }

    void Aparecer()
    {
        float angulo = 0f;
        for (int intento = 0; intento < 20; intento++)
        {
            angulo = Random.Range(0f, 360f);
            bool separado = true;
            foreach (Objetivo otro in objetivos)
                if (Mathf.Abs(Mathf.DeltaAngle(angulo, otro.dato)) < 60f) separado = false;
            if (separado) break;
        }
        float elevacion = Random.Range(-4f, 30f);
        float distancia = Random.Range(8f, 11f);
        Vector3 direccion = Quaternion.Euler(-elevacion, angulo, 0f) * Vector3.forward;

        Objetivo o = NuevaEsfera(Frente(0f, 0f, 0f) + direccion * distancia, 0.5f * FactorTam, info.color);
        o.dato = angulo;
    }

    public override void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        int puntos = 100 + Mathf.RoundToInt(150f * Mathf.Clamp01(1f - o.edad / 2.5f));
        SumarAcierto(o, puntos, false);
        Destruir(o, true);
        Aparecer();
    }
}
