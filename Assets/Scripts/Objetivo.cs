using System.Collections.Generic;
using UnityEngine;

// Un objetivo al que se le puede disparar: una esfera o un muñeco.
// El modo de juego decide qué pasa al acertarle, cómo se mueve y cuándo desaparece.
public class Objetivo : MonoBehaviour
{
    public ModoBase modo;
    public bool vivo = true;

    public float vida = 1f;            // Puntos de vida (para los muñecos del duelo)
    public float tiempoVida = -1f;     // Segundos antes de desaparecer solo (-1 = no desaparece)
    public bool encoger;               // Se achica a medida que se le acaba el tiempo
    public bool animarEscala = true;   // Aparece con una pequeña animación de crecimiento
    public bool esCivil;               // En la galería de tiro: no hay que dispararle

    public float edad;                 // Segundos desde que apareció
    public Vector3 escalaBase = Vector3.one;
    public Vector3 posicionBase;
    public Vector3 velocidad;
    public float dato;                 // Valores libres que usa cada modo
    public float dato2;

    public Color colorBase;
    public float destello;             // Segundos que queda pintado de blanco al recibir un golpe
    public System.Action<Objetivo, float> movimiento;   // Cómo se mueve en cada frame

    readonly List<Material> materiales = new List<Material>();
    Color colorActual;
    const float DuracionAparicion = 0.08f;

    public void RegistrarMaterial(Material m, Color c)
    {
        materiales.Add(m);
        colorBase = c;
        colorActual = c;
    }

    // Fracción de tiempo que le queda (1 = recién aparecido, 0 = por desaparecer)
    public float FraccionRestante => tiempoVida > 0f ? Mathf.Clamp01(1f - edad / tiempoVida) : 1f;

    public void Pintar(Color c)
    {
        if (c == colorActual) return;
        colorActual = c;
        foreach (Material m in materiales) m.color = c;
    }

    public void Destellar()
    {
        destello = 0.08f;
        Pintar(Color.white);
    }

    void Update()
    {
        if (!vivo) return;

        float dt = Time.deltaTime;
        edad += dt;

        if (destello > 0f)
        {
            destello -= dt;
            if (destello <= 0f) Pintar(colorBase);
        }

        movimiento?.Invoke(this, dt);
        if (!vivo) return; // El movimiento pudo haberlo eliminado (por ejemplo, al tocar el suelo)

        if (animarEscala)
        {
            float factor = Mathf.Clamp01(edad / DuracionAparicion);
            if (encoger && tiempoVida > 0f) factor *= FraccionRestante;
            transform.localScale = escalaBase * Mathf.Max(factor, 0.001f);
        }

        if (tiempoVida > 0f && edad >= tiempoVida && modo != null)
            modo.AlExpirar(this);
    }

    void OnDestroy()
    {
        foreach (Material m in materiales)
            if (m != null) Destroy(m);
    }
}
