using System.Collections.Generic;
using UnityEngine;

// Controlador principal: crea el mundo, maneja los estados del juego
// (menú, cuenta regresiva, partida, pausa y resultados) y conecta todo lo demás.
public class Juego : MonoBehaviour
{
    public enum Estado { Menu, Cuenta, Jugando, Pausa, Resultados }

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

    // Si se aprieta Play en una escena vacía, el juego se crea igual
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CrearSiFalta()
    {
        if (FindFirstObjectByType<Juego>() == null) new GameObject("Juego").AddComponent<Juego>();
    }

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;

        if (materialBase == null) materialBase = new Material(Shader.Find("Standard"));

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 240;
        AudioListener.volume = Configuracion.Volumen;

        // Apaga cámaras que vengan en la escena: el jugador trae la suya
        foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);

        Sonidos.Inicializar(gameObject);
        arena = new Arena(materialBase);
        jugador = Jugador.Crear();
        jugador.gameObject.layer = 2; // Los disparos no chocan con el propio jugador
        efectos = new GameObject("Efectos").AddComponent<Efectos>();
        efectos.Inicializar(materialBase);
        interfaz = gameObject.AddComponent<Interfaz>();
        interfaz.Construir(this);

        IrAlMenu();
    }

    void Update()
    {
        float dt = Time.deltaTime;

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
                    if (segundo <= 5 && segundo > 0 && segundo != ultimoSegundo) Sonidos.Tick();
                    ultimoSegundo = segundo;
                }

                modo.Actualizar(dt);
                if (!modo.Mantener && Entrada.Disparo()) modo.Disparar();

                if (modo.terminado || (modo.PorTiempo && modo.tiempoRestante <= 0f)) Terminar();
                break;

            case Estado.Pausa:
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

    public void Reiniciar()
    {
        if (infoActual == null) return;
        Time.timeScale = 1f;
        LimpiarModo();

        modo = infoActual.crear();
        modo.info = infoActual;
        modo.dificultad = Configuracion.Dificultad;
        modo.tiempoRestante = Configuracion.Duracion;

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
    }

    void Comenzar()
    {
        estado = Estado.Jugando;
        jugador.puedeMoverse = modo.UsaMovimiento;
        Sonidos.Inicio();
        interfaz.MensajeCentro("¡YA!", 0.5f, modo.info.color, true);
        modo.Preparar();
    }

    void Terminar()
    {
        estado = Estado.Resultados;
        Resultado r = modo.ObtenerResultado();
        int anterior = Records.MejorPuntaje(infoActual.id, modo.dificultad);
        bool nuevo = Records.Registrar(infoActual.id, modo.dificultad, r.puntaje, r.precision);

        if (nuevo && r.puntaje > 0) Sonidos.Record();
        else Sonidos.Fin();

        string subtitulo = "Dificultad " + Configuracion.NombresDificultad[modo.dificultad] + "     " +
                           (modo.PorTiempo ? Mathf.RoundToInt(modo.tiempoJugado) + " segundos" : "Duró " + modo.tiempoJugado.ToString("0.0") + " s");
        LimpiarModo();
        jugador.controlActivo = false;
        jugador.puedeMoverse = false;
        BloquearCursor(false);
        interfaz.MostrarResultados(infoActual, r, subtitulo, anterior, nuevo && r.puntaje > 0);
    }

    public void Pausar()
    {
        if (estado != Estado.Jugando && estado != Estado.Cuenta) return;
        estadoAntesDePausa = estado;
        estado = Estado.Pausa;
        Time.timeScale = 0f;
        jugador.controlActivo = false;
        BloquearCursor(false);
        interfaz.MostrarPausa();
    }

    Estado estadoAntesDePausa;

    public void Reanudar()
    {
        if (estado != Estado.Pausa) return;
        estado = estadoAntesDePausa;
        Time.timeScale = 1f;
        jugador.controlActivo = true;
        BloquearCursor(true);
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

    static void BloquearCursor(bool bloquear)
    {
        Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !bloquear;
    }

    // Si el jugador cambia de ventana en medio de una partida, se pausa
    void OnApplicationFocus(bool enfocado)
    {
        if (!enfocado) Pausar();
    }

    void OnApplicationQuit() => Configuracion.Guardar();

    // ---------- Disparo ----------

    // Qué hay bajo la mira: el objetivo, si fue en la cabeza y el punto del impacto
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
