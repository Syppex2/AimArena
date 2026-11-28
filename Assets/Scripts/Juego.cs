using System;
using System.Collections.Generic;
using UnityEngine;

// ¿QUÉ ES ESTO?
// El "director" del juego. Crea todo al empezar (arena, jugador, interfaz, sonidos, música)
// y decide en qué momento estamos. El juego siempre está en uno de estos 5 estados:
//
//   Menu        -> estás en los menús
//   Cuenta      -> la cuenta regresiva 3, 2, 1 antes de jugar
//   Jugando     -> la partida está corriendo
//   Pausa       -> apretaste Esc en medio de la partida
//   Resultados  -> la partida terminó y ves tu puntaje
//
// Cada frame (unas 240 veces por segundo), Update() mira el estado actual y hace lo que corresponde.
// A esto se le llama "máquina de estados" y es una forma muy común de organizar un juego.
public class Juego : MonoBehaviour
{
    public enum Estado { Menu, Cuenta, Jugando, Pausa, Resultados }

    // "I" es una forma corta de llegar al Juego desde cualquier otro script: Juego.I.jugador, etc.
    public static Juego I { get; private set; }
    public static readonly List<InfoModo> Modos = CatalogoModos.Crear();

    [Tooltip("Material Standard que usan todos los objetos. Lo asigna el menú AimArena > Configurar escena.")]
    public Material materialBase;

    public Arena arena;
    public Jugador jugador;
    public Efectos efectos;
    public Interfaz interfaz;

    public Estado estado { get; private set; }
    public ModoBase modo { get; private set; }
    public InfoModo infoActual { get; private set; }

    float cuenta;
    int ultimoNumero;
    int ultimoSegundo;
    float tiempoMenu;
    Estado estadoAntesDePausa;

    // Si alguien aprieta Play en una escena vacía, igual se crea el juego
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CrearSiFalta()
    {
        if (FindFirstObjectByType<Juego>() == null) new GameObject("Juego").AddComponent<Juego>();
    }

    // Awake se ejecuta una sola vez, al principio
    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;

        if (materialBase == null) materialBase = new Material(Shader.Find("Standard"));

        QualitySettings.vSyncCount = 0;   // Sin sincronización vertical, para que el mouse responda más rápido
        Configuracion.AplicarFps();
        AudioListener.volume = Configuracion.Volumen;

        // Apaga cámaras que vengan en la escena: el jugador trae la suya
        foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);

        Records.RellenarDesdeHistorial();   // Por si hay partidas guardadas pero los récords están vacíos
        Sonidos.Inicializar(gameObject);
        Musica.Crear(gameObject);
        arena = new Arena(materialBase);
        jugador = Jugador.Crear();
        jugador.gameObject.layer = 2;   // Capa "Ignore Raycast": los disparos no chocan con el propio jugador
        efectos = new GameObject("Efectos").AddComponent<Efectos>();
        efectos.Inicializar(materialBase);
        interfaz = gameObject.AddComponent<Interfaz>();
        interfaz.Construir(this);

        IrAlMenu();
    }

    void Update()
    {
        float dt = Time.deltaTime;   // Segundos que pasaron desde el frame anterior

        switch (estado)
        {
            case Estado.Menu:
                // La cámara recorre la arena despacio detrás del menú
                tiempoMenu += Time.unscaledDeltaTime;
                jugador.Mirar(Mathf.Sin(tiempoMenu * 0.12f) * 40f, 4f + Mathf.Sin(tiempoMenu * 0.21f) * 4f);
                break;

            case Estado.Cuenta:
                if (Entrada.Escape()) { Pausar(); break; }
                cuenta -= dt;
                int numero = Mathf.CeilToInt(cuenta);
                if (numero != ultimoNumero && numero > 0)
                {
                    ultimoNumero = numero;
                    Sonidos.Cuenta();
                    interfaz.MensajeCentro(numero.ToString(), 0.9f, Color.white, true);
                }
                if (cuenta <= 0f) Comenzar();
                break;

            case Estado.Jugando:
                if (Entrada.Escape()) { Pausar(); break; }
                if (Entrada.Reiniciar()) { Reiniciar(); break; }

                modo.tiempoJugado += dt;
                if (modo.PorTiempo)
                {
                    modo.tiempoRestante -= dt;
                    int segundo = Mathf.CeilToInt(modo.tiempoRestante);
                    if (segundo <= 5 && segundo > 0 && segundo != ultimoSegundo) Sonidos.Tick();   // Aviso en los últimos 5 segundos
                    ultimoSegundo = segundo;
                }

                modo.Actualizar(dt);
                if (!modo.Mantener && Entrada.Disparo())
                {
                    modo.Disparar();          // Primero se dispara (el rayo sale derecho)...
                    jugador.Retroceso();      // ...y después el golpe visual, que no cambia hacia dónde apuntas
                }

                if (modo.terminado || (modo.PorTiempo && modo.tiempoRestante <= 0f)) Terminar();
                break;

            case Estado.Pausa:
                // Si estás cambiando una tecla en Ajustes, Esc solo cancela eso
                if (interfaz.CapturandoTecla) break;
                if (Entrada.Escape())
                {
                    if (interfaz.EnOpciones) interfaz.MostrarPausa();
                    else Reanudar();
                }
                break;

            case Estado.Resultados:
                if (Entrada.Reiniciar()) Reiniciar();
                break;
        }
    }

    // ---------- Flujo de una partida ----------

    public void ElegirModo(InfoModo info)
    {
        infoActual = info;
        Reiniciar();
    }

    // Prepara una partida nueva del modo elegido y arranca la cuenta regresiva
    public void Reiniciar()
    {
        if (infoActual == null) return;
        Time.timeScale = 1f;
        LimpiarModo();

        modo = infoActual.crear();
        modo.info = infoActual;
        modo.dificultad = Configuracion.Dificultad;
        modo.tiempoRestante = Configuracion.Duracion;
        Sonidos.UsarCategoria(infoActual.categoria);

        arena.ActivarObstaculos(modo.UsaMovimiento);
        jugador.Colocar(modo.PosicionJugador, modo.DireccionInicial);
        jugador.controlActivo = true;
        jugador.puedeMoverse = false;

        estado = Estado.Cuenta;
        cuenta = 3f;
        ultimoNumero = 0;
        ultimoSegundo = 0;
        BloquearCursor(true);
        interfaz.MostrarHUD();
        Musica.Partida();
    }

    // Termina la cuenta regresiva: ahora sí se juega
    void Comenzar()
    {
        estado = Estado.Jugando;
        jugador.puedeMoverse = modo.UsaMovimiento;
        Sonidos.Inicio();
        interfaz.MensajeCentro("¡YA!", 0.5f, Estilo.Acento, true);
        modo.Preparar();
    }

    // La partida terminó: se guardan récord e historial y se muestran los resultados
    void Terminar()
    {
        estado = Estado.Resultados;
        Resultado r = modo.ObtenerResultado();
        int anterior = Records.MejorPuntaje(infoActual.id, modo.dificultad);
        bool nuevo = Records.Registrar(infoActual.id, modo.dificultad, r.puntaje, r.precision);
        bool esRecord = nuevo && r.puntaje > 0;

        if (esRecord) Sonidos.Record();
        else Sonidos.Fin();

        // Se guarda la partida en el historial (de aquí salen todos los gráficos)
        Sesion sesion = new Sesion
        {
            modo = infoActual.id,
            dificultad = modo.dificultad,
            puntaje = r.puntaje,
            precision = r.precision,
            aciertos = modo.aciertos,
            disparos = modo.disparos,
            reaccion = modo.ReaccionMedia(),
            mejorRacha = modo.mejorRacha,
            duracion = modo.tiempoJugado,
            fecha = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            record = esRecord
        };
        Historial.Agregar(sesion);

        string subtitulo = Configuracion.NombresDificultad[modo.dificultad] + "   ·   " +
                           (modo.PorTiempo ? Mathf.RoundToInt(modo.tiempoJugado) + " segundos" : "duró " + Estilo.Duracion(modo.tiempoJugado));
        LimpiarModo();
        jugador.controlActivo = false;
        jugador.puedeMoverse = false;
        BloquearCursor(false);
        interfaz.MostrarResultados(infoActual, r, sesion, subtitulo, anterior, esRecord);
    }

    public void Pausar()
    {
        if (estado != Estado.Jugando && estado != Estado.Cuenta) return;
        estadoAntesDePausa = estado;
        estado = Estado.Pausa;
        Time.timeScale = 0f;   // Detiene el tiempo del juego: los objetivos se congelan
        jugador.controlActivo = false;
        BloquearCursor(false);
        Sonidos.Pausa();
        Musica.Pausar(true);
        interfaz.MostrarPausa();
    }

    public void Reanudar()
    {
        if (estado != Estado.Pausa) return;
        estado = estadoAntesDePausa;
        Time.timeScale = 1f;
        jugador.controlActivo = true;
        BloquearCursor(true);
        Musica.Pausar(false);
        interfaz.MostrarHUD();
    }

    public void SalirAlMenu()
    {
        Time.timeScale = 1f;
        LimpiarModo();
        IrAlMenu();
    }

    void IrAlMenu()
    {
        estado = Estado.Menu;
        arena.ActivarObstaculos(true);
        jugador.Colocar(new Vector3(0f, 0.1f, -11f), 0f);
        jugador.controlActivo = false;
        jugador.puedeMoverse = false;
        BloquearCursor(false);
        interfaz.MostrarMenu();
    }

    void LimpiarModo()
    {
        if (modo != null) modo.Limpiar();
        modo = null;
        efectos.LimpiarTodo();
        interfaz.OcultarMensaje();
    }

    public void Salir()
    {
        Configuracion.Guardar();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Durante la partida el cursor se esconde y queda fijo al centro; en los menús se ve normal
    static void BloquearCursor(bool bloquear)
    {
        Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !bloquear;
    }

    // Si el jugador cambia de ventana en medio de una partida, se pausa solo
    void OnApplicationFocus(bool enfocado)
    {
        if (!enfocado) Pausar();
    }

    void OnApplicationQuit() => Configuracion.Guardar();

    // ---------- Disparo ----------

    // ¿Qué hay justo en el centro de la pantalla (donde está la mira)?
    // Devuelve el objetivo, si fue en la cabeza y el punto exacto del impacto.
    public bool Apuntar(out Objetivo objetivo, out bool cabeza, out Vector3 punto)
    {
        objetivo = null;
        cabeza = false;
        punto = Vector3.zero;
        if (!jugador.Apuntar(out RaycastHit golpe)) return false;

        punto = golpe.point;
        objetivo = golpe.collider.GetComponentInParent<Objetivo>();
        if (objetivo == null || !objetivo.vivo) { objetivo = null; return false; }
        cabeza = golpe.collider.name == "Cabeza";
        return true;
    }
}
