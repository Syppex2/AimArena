using System.Collections.Generic;
using UnityEngine;

// Modos de clic: hay que llevar la mira al objetivo y disparar lo más rápido posible.

// Gridshot: una cuadrícula de 5x4 con tres objetivos encendidos a la vez.
public class ModoGridshot : ModoBase
{
    const int Columnas = 5, Filas = 4;
    const float Separacion = 1.1f;
    readonly Objetivo[] celdas = new Objetivo[Columnas * Filas];

    public override void Preparar()
    {
        for (int i = 0; i < 3; i++) Aparecer(-1);
    }

    void Aparecer(int evitar)
    {
        List<int> libres = new List<int>();
        for (int i = 0; i < celdas.Length; i++)
            if (celdas[i] == null && i != evitar) libres.Add(i);

        int celda = libres[Random.Range(0, libres.Count)];
        int c = celda % Columnas, f = celda / Columnas;
        // La cuadrícula se centra un poco sobre los ojos para que la fila de abajo no quede enterrada en el suelo
        Vector3 pos = Frente((c - (Columnas - 1) / 2f) * Separacion, (f - (Filas - 1) / 2f) * Separacion + 0.8f, 10f);

        Objetivo o = NuevaEsfera(pos, 0.36f * FactorTam, info.color);
        o.dato = celda;
        celdas[celda] = o;
    }

    public override void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        int celda = (int)o.dato;
        celdas[celda] = null;
        SumarAcierto(o, 100, false);
        Destruir(o, true);
        Aparecer(celda);
    }
}

// Flick: un objetivo a la vez en cualquier parte. Mientras más rápido, más puntos.
public class ModoFlick : ModoBase
{
    Vector3 anterior = Frente(0f, 0.5f, 13f);

    public override void Preparar() => Aparecer();

    void Aparecer()
    {
        Vector3 pos;
        int intentos = 0;
        do pos = FrenteAleatorio(7f, -1.2f, 3.2f, 13f);
        while (Vector3.Distance(pos, anterior) < 3.5f && ++intentos < 20);
        anterior = pos;
        NuevaEsfera(pos, 0.34f * FactorTam, info.color);
    }

    public override void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        int puntos = 100 + Mathf.RoundToInt(150f * Mathf.Clamp01(1f - o.edad / 1.5f));
        SumarAcierto(o, puntos, false);
        Destruir(o, true);
        Aparecer();
    }

    protected override void AgregarExtras(Resultado r)
    {
        float mejor = -1f;
        foreach (float t in reacciones) if (mejor < 0f || t < mejor) mejor = t;
        r.Fila("Flick más rápido", Ms(mejor));
    }
}

// Spidershot: se alterna un objetivo al centro y otro en una posición al azar.
public class ModoSpidershot : ModoBase
{
    bool alCentro = true;

    public override void Preparar() => Aparecer();

    void Aparecer()
    {
        Vector3 centro = Frente(0f, 0.4f, 12f);
        Vector3 pos = centro;
        if (!alCentro)
        {
            do pos = FrenteAleatorio(6.5f, -1.3f, 3.2f, 12f);
            while (Vector3.Distance(pos, centro) < 2.5f);
        }
        alCentro = !alCentro;
        NuevaEsfera(pos, 0.4f * FactorTam, info.color);
    }

    public override void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        SumarAcierto(o, 100, false);
        Destruir(o, true);
        Aparecer();
    }
}

// Microshot: objetivos diminutos que se encogen y desaparecen. Premia la precisión.
public class ModoMicroshot : ModoBase
{
    int perdidos;

    public override void Preparar()
    {
        Aparecer();
        Aparecer();
    }

    void Aparecer()
    {
        Objetivo o = NuevaEsfera(FrenteAleatorio(3.2f, -0.9f, 1.9f, 9f), 0.14f * FactorTam, info.color);
        o.tiempoVida = 1.8f / FactorVel;
        o.encoger = true;
    }

    public override void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        // Más puntos si se le acierta cuando todavía es grande
        int puntos = 100 + Mathf.RoundToInt(100f * o.FraccionRestante);
        SumarAcierto(o, puntos, false);
        Destruir(o, true);
        Aparecer();
    }

    public override void AlExpirar(Objetivo o)
    {
        Destruir(o, false);
        perdidos++;
        racha = 0;
        Aparecer();
    }

    protected override void AgregarExtras(Resultado r) => r.Fila("Objetivos perdidos", perdidos.ToString());
}
