using System;
using System.Collections.Generic;
using UnityEngine;

// Datos de un modo para el menú: nombre, descripción, categoría y cómo crearlo.
public class InfoModo
{
    public string id;
    public string nombre;
    public string categoria;
    public string descripcion;
    public Color color;
    public Func<ModoBase> crear;

    public InfoModo(string id, string nombre, string categoria, Color color, string descripcion, Func<ModoBase> crear)
    {
        this.id = id;
        this.nombre = nombre;
        this.categoria = categoria;
        this.color = color;
        this.descripcion = descripcion;
        this.crear = crear;
    }
}

// Lo que se muestra en la pantalla de resultados: el puntaje, la precisión
// y una lista de filas (nombre del dato y su valor) que arma cada modo.
public class Resultado
{
    public int puntaje;
    public float precision;   // 0 a 1
    public readonly List<KeyValuePair<string, string>> filas = new List<KeyValuePair<string, string>>();

    public void Fila(string nombre, string valor) => filas.Add(new KeyValuePair<string, string>(nombre, valor));
}

// ¿QUÉ ES ESTO?
// La "plantilla" de todos los minijuegos. Aquí está todo lo que los 12 modos tienen en común:
// llevar el puntaje, contar disparos y aciertos, la racha, las vidas, y crear o destruir objetivos.
//
// ¿CÓMO SE USA? (HERENCIA)
// Cada modo es una clase que "hereda" de ModoBase, por ejemplo: class ModoGridshot : ModoBase.
// Heredar significa que el modo recibe gratis todo lo que está aquí, y solo escribe lo que cambia.
// Las funciones marcadas "virtual" son las que un modo puede reemplazar con "override".
// Por ejemplo, Gridshot reemplaza AlImpactar() para que al romper un objetivo aparezca otro.
//
// "abstract" significa que no se puede crear un ModoBase directamente: siempre se crea un modo concreto.
public abstract class ModoBase
{
    public InfoModo info;
    public int dificultad;

    public int puntaje, disparos, aciertos, racha, mejorRacha, cabezas;
    public int vidas = -1;                 // -1 = el modo no usa vidas
    public int vidasMaximas = 3;
    public float tiempoRestante, tiempoJugado;
    public bool terminado;
    public string estado = "";              // Línea extra en el HUD (ronda, bots eliminados, etc.)
    public readonly List<float> reacciones = new List<float>();
    public readonly List<Objetivo> objetivos = new List<Objetivo>();

    protected Juego juego => Juego.I;
    protected Arena arena => Juego.I.arena;
    protected float FactorTam => Configuracion.FactorTamano;
    protected float FactorVel => Configuracion.FactorVelocidad;

    public virtual bool UsaMovimiento => false;   // WASD y salto habilitados
    public virtual bool PorTiempo => true;        // Termina cuando se acaba el tiempo
    public virtual bool Mantener => false;        // Se dispara manteniendo el clic (tracking)
    public virtual bool MostrarRadar => false;
    public virtual Vector3 PosicionJugador => Arena.PosEstacion;
    public virtual float DireccionInicial => 0f;
    public virtual float Precision => disparos > 0 ? (float)aciertos / disparos : 0f;

    // Se llama cuando termina la cuenta regresiva
    public virtual void Preparar() { }

    // Se llama en cada frame mientras se juega
    public virtual void Actualizar(float dt) { }

    // Clic del jugador (en los modos que no son de mantener)
    public virtual void Disparar()
    {
        disparos++;
        if (juego.Apuntar(out Objetivo o, out bool cabeza, out Vector3 punto) && o.modo == this)
            AlImpactar(o, cabeza, punto);
        else
            AlFallar();
    }

    public virtual void AlImpactar(Objetivo o, bool cabeza, Vector3 punto)
    {
        SumarAcierto(o, 100, cabeza);
        Destruir(o, true);
    }

    public virtual void AlFallar()
    {
        racha = 0;
        Sonidos.Fallo();
    }

    // El objetivo se quedó sin tiempo
    public virtual void AlExpirar(Objetivo o) => Destruir(o, false);

    protected void SumarAcierto(Objetivo o, int puntos, bool cabeza)
    {
        aciertos++;
        racha++;
        if (racha > mejorRacha) mejorRacha = racha;
        if (cabeza) cabezas++;
        if (o != null) reacciones.Add(o.edad);
        puntaje += puntos;
        Sonidos.Acierto(cabeza, racha);
        juego.interfaz.Hitmarker(cabeza);
        juego.interfaz.Popup((puntos >= 0 ? "+" : "") + puntos, cabeza ? new Color(1f, 0.85f, 0.2f) : Color.white);
    }

    protected void PerderVida()
    {
        if (vidas < 0) return;
        vidas--;
        racha = 0;
        Sonidos.Error();
        juego.interfaz.Destello(new Color(1f, 0.1f, 0.1f, 0.25f));
        if (vidas <= 0) terminado = true;
    }

    protected Objetivo NuevaEsfera(Vector3 posicion, float radio, Color color)
    {
        Objetivo o = arena.CrearEsfera(posicion, radio, color);
        o.modo = this;
        objetivos.Add(o);
        return o;
    }

    protected Objetivo NuevoMuneco(Vector3 pies, Color color, bool conControlador)
    {
        Objetivo o = arena.CrearMuneco(pies, color, conControlador);
        o.modo = this;
        objetivos.Add(o);
        return o;
    }

    public void Destruir(Objetivo o, bool explotar)
    {
        if (o == null || !o.vivo) return;
        o.vivo = false;
        objetivos.Remove(o);
        if (explotar) juego.efectos.Explosion(o.transform.position + Vector3.up * (o.animarEscala ? 0f : 1f), o.colorBase);
        UnityEngine.Object.Destroy(o.gameObject);
    }

    public virtual void Limpiar()
    {
        for (int i = objetivos.Count - 1; i >= 0; i--)
            if (objetivos[i] != null) UnityEngine.Object.Destroy(objetivos[i].gameObject);
        objetivos.Clear();
    }

    // Punto frente al jugador: x a los lados, y respecto a la altura de los ojos, z de profundidad
    protected static Vector3 Frente(float x, float y, float z) => new Vector3(x, Arena.AlturaOjos + y, z);

    protected static Vector3 FrenteAleatorio(float ancho, float abajo, float arriba, float z) =>
        Frente(UnityEngine.Random.Range(-ancho, ancho), UnityEngine.Random.Range(abajo, arriba), z);

    public float ReaccionMedia()
    {
        if (reacciones.Count == 0) return -1f;
        float suma = 0f;
        foreach (float t in reacciones) suma += t;
        return suma / reacciones.Count;
    }

    protected static string Ms(float segundos) => segundos < 0f ? "-" : Mathf.RoundToInt(segundos * 1000f) + " ms";
    protected static string Porcentaje(float f) => (f * 100f).ToString("0.0") + " %";

    public virtual Resultado ObtenerResultado()
    {
        Resultado r = new Resultado { puntaje = puntaje, precision = Precision };
        r.Fila("Precisión", Porcentaje(Precision));
        r.Fila("Aciertos / disparos", aciertos + " / " + disparos);
        r.Fila("Mejor racha", mejorRacha.ToString());
        r.Fila("Tiempo de reacción medio", Ms(ReaccionMedia()));
        AgregarExtras(r);
        return r;
    }

    protected virtual void AgregarExtras(Resultado r) { }
}
