using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Toda la interfaz se arma por código con uGUI: menú, selección de modo, opciones,
// estadísticas, HUD de la partida, pausa y resultados.
public class Interfaz : MonoBehaviour
{
    // ---------- Colores ----------
    static readonly Color ColorFondo = new Color(0.035f, 0.045f, 0.065f, 0.90f);
    static readonly Color ColorPanel = new Color(0.09f, 0.11f, 0.15f, 0.97f);
    static readonly Color ColorTarjeta = new Color(0.13f, 0.16f, 0.21f, 1f);
    static readonly Color ColorBoton = new Color(0.17f, 0.21f, 0.27f, 1f);
    static readonly Color ColorTextoSuave = new Color(0.64f, 0.69f, 0.77f);
    static readonly Color ColorAcento = new Color(0.20f, 0.85f, 0.95f);
    static readonly Color ColorDorado = new Color(1f, 0.82f, 0.25f);

    Juego juego;
    Font fuente;
    Sprite spriteRedondeado, spriteCirculo;
    RectTransform lienzo;

    GameObject menu, modos, opciones, estadisticas, hud, pausa, resultados;
    bool opcionesDesdePausa;

    public bool EnOpciones => opciones != null && opciones.activeSelf;

    // ---------- Construcción ----------

    public void Construir(Juego j)
    {
        juego = j;
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        spriteRedondeado = CrearSpriteRedondeado(64, 16);
        spriteCirculo = CrearSpriteRedondeado(64, 32);

        GameObject go = new GameObject("Interfaz", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler escalador = go.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        escalador.matchWidthOrHeight = 0.5f;
        lienzo = (RectTransform)go.transform;

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        ConstruirHUD();
        ConstruirMenu();
        ConstruirModos();
        ConstruirOpciones();
        ConstruirEstadisticas();
        ConstruirPausa();
        ConstruirResultados();
    }

    // ---------- Pantallas ----------

    void Mostrar(GameObject pantalla)
    {
        foreach (GameObject p in new[] { menu, modos, opciones, estadisticas, pausa, resultados })
            p.SetActive(p == pantalla);
        bool enPartida = juego.estado == Juego.Estado.Cuenta || juego.estado == Juego.Estado.Jugando || juego.estado == Juego.Estado.Pausa;
        hud.SetActive(enPartida);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    public void MostrarMenu() => Mostrar(menu);
    public void MostrarHUD() { Mostrar(null); AplicarMira(); }
    public void MostrarPausa() => Mostrar(pausa);

    public void MostrarModos()
    {
        RefrescarTarjetas();
        Mostrar(modos);
    }

    void MostrarOpciones(bool desdePausa)
    {
        opcionesDesdePausa = desdePausa;
        RefrescarOpciones();
        Mostrar(opciones);
    }

    void VolverDeOpciones()
    {
        Configuracion.Guardar();
        if (opcionesDesdePausa) MostrarPausa();
        else MostrarMenu();
    }

    void MostrarEstadisticas()
    {
        confirmarBorrado = false;
        RefrescarEstadisticas();
        Mostrar(estadisticas);
    }

    void ElegirOtroModo()
    {
        juego.SalirAlMenu();
        MostrarModos();
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // Escape en los menús vuelve atrás
        if (juego.estado == Juego.Estado.Menu && Entrada.Escape())
        {
            if (opciones.activeSelf) VolverDeOpciones();
            else if (!menu.activeSelf) MostrarMenu();
        }
        else if (juego.estado == Juego.Estado.Resultados && Entrada.Escape()) ElegirOtroModo();

        if (hud.activeSelf) ActualizarHUD(dt);
    }

    // =====================================================================
    // HUD
    // =====================================================================

    RectTransform mira;
    readonly List<Image> partesMira = new List<Image>();
    Text textoTiempo, textoPuntaje, textoPrecision, textoRacha, textoModo, textoEstado, textoVidas;
    Text textoMensaje, textoPopup;
    Image destello;
    RectTransform hitmarker;
    readonly List<Image> partesHitmarker = new List<Image>();
    GameObject radar;
    readonly List<RectTransform> puntosRadar = new List<RectTransform>();

    float tiempoMensaje, duracionMensaje, tiempoPopup, tiempoHitmarker, tiempoDestello;
    bool pulsoMensaje;
    Color colorMensaje, colorPopup, colorDestello;

    void ConstruirHUD()
    {
        hud = Crear("HUD", lienzo).gameObject;
        Estirar((RectTransform)hud.transform);

        destello = Imagen(hud.transform, "Destello", Color.clear, false);
        Estirar(destello.rectTransform);

        mira = CrearMira(hud.transform, partesMira);

        // Hitmarker: cuatro rayitas diagonales que aparecen al acertar
        hitmarker = Crear("Hitmarker", hud.transform);
        Colocar(hitmarker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        for (int i = 0; i < 4; i++)
        {
            Image barra = Imagen(hitmarker, "Linea", new Color(1f, 1f, 1f, 0f), false);
            float ang = 45f + 90f * i;
            Vector2 dir = Quaternion.Euler(0f, 0f, ang) * Vector2.right;
            Colocar(barra.rectTransform, new Vector2(0.5f, 0.5f), dir * 17f, new Vector2(12f, 3f));
            barra.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang);
            partesHitmarker.Add(barra);
        }

        // Arriba al centro: tiempo
        Image fondoTiempo = Imagen(hud.transform, "FondoTiempo", new Color(0f, 0f, 0f, 0.45f), true);
        Colocar(fondoTiempo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(190f, 70f));
        textoTiempo = Texto(fondoTiempo.transform, "1:00", 44, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

        // Arriba a la izquierda: modo, estado y vidas
        textoModo = TextoEn(hud.transform, "Modo", 30, Color.white, TextAnchor.UpperLeft, FontStyle.Bold, new Vector2(0f, 1f), new Vector2(250f, -50f), new Vector2(440f, 40f));
        textoEstado = TextoEn(hud.transform, "", 22, ColorTextoSuave, TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0f, 1f), new Vector2(250f, -88f), new Vector2(440f, 30f));
        textoVidas = TextoEn(hud.transform, "", 24, new Color(1f, 0.4f, 0.4f), TextAnchor.UpperLeft, FontStyle.Bold, new Vector2(0f, 1f), new Vector2(250f, -120f), new Vector2(440f, 32f));

        // Arriba a la derecha: puntaje, precisión y racha
        textoPuntaje = TextoEn(hud.transform, "0", 48, Color.white, TextAnchor.UpperRight, FontStyle.Bold, new Vector2(1f, 1f), new Vector2(-250f, -45f), new Vector2(440f, 56f));
        textoPrecision = TextoEn(hud.transform, "", 22, ColorTextoSuave, TextAnchor.UpperRight, FontStyle.Normal, new Vector2(1f, 1f), new Vector2(-250f, -100f), new Vector2(440f, 30f));
        textoRacha = TextoEn(hud.transform, "", 22, ColorTextoSuave, TextAnchor.UpperRight, FontStyle.Normal, new Vector2(1f, 1f), new Vector2(-250f, -130f), new Vector2(440f, 30f));

        textoMensaje = TextoEn(hud.transform, "", 92, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1400f, 130f));
        Sombra(textoMensaje);
        textoPopup = TextoEn(hud.transform, "", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0f, -45f), new Vector2(300f, 40f));
        Sombra(textoPopup);

        TextoEn(hud.transform, "Esc: pausa     R: reiniciar", 20, new Color(1f, 1f, 1f, 0.35f), TextAnchor.LowerLeft, FontStyle.Normal, new Vector2(0f, 0f), new Vector2(250f, 30f), new Vector2(440f, 30f));

        // Radar para el modo 360°
        Image fondoRadar = Imagen(hud.transform, "Radar", new Color(0f, 0f, 0f, 0.45f), false);
        fondoRadar.sprite = spriteCirculo;
        Colocar(fondoRadar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(180f, 180f));
        radar = fondoRadar.gameObject;
        Image centro = Imagen(radar.transform, "Centro", Color.white, false);
        centro.sprite = spriteCirculo;
        Colocar(centro.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
        Image frente = Imagen(radar.transform, "Frente", new Color(1f, 1f, 1f, 0.5f), false);
        Colocar(frente.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 45f), new Vector2(2f, 80f));
        for (int i = 0; i < 6; i++)
        {
            Image p = Imagen(radar.transform, "Punto", CatalogoModos.Orientacion, false);
            p.sprite = spriteCirculo;
            Colocar(p.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
            puntosRadar.Add(p.rectTransform);
        }
    }

    void ActualizarHUD(float dt)
    {
        ModoBase m = juego.modo;
        if (m != null)
        {
            float t = m.PorTiempo ? Mathf.Max(0f, m.tiempoRestante) : m.tiempoJugado;
            int seg = m.PorTiempo ? Mathf.CeilToInt(t) : Mathf.FloorToInt(t);
            textoTiempo.text = (seg / 60) + ":" + (seg % 60).ToString("00");
            textoTiempo.color = m.PorTiempo && seg <= 5 && juego.estado == Juego.Estado.Jugando ? new Color(1f, 0.4f, 0.35f) : Color.white;

            textoModo.text = m.info.nombre;
            textoModo.color = m.info.color;
            textoEstado.text = Configuracion.NombresDificultad[m.dificultad] + (m.estado != "" ? "     " + m.estado : "");
            textoVidas.text = m.vidas >= 0 ? "Vidas: " + Mathf.Max(0, m.vidas) + " / " + m.vidasMaximas : "";

            textoPuntaje.text = m.puntaje.ToString("N0");
            textoPrecision.text = "Precisión " + Mathf.RoundToInt(m.Precision * 100f) + " %";
            textoRacha.text = m.Mantener ? "" : "Racha " + m.racha;

            radar.SetActive(m.MostrarRadar);
            if (m.MostrarRadar) ActualizarRadar(m);
        }

        // Mensaje central (cuenta regresiva, avisos)
        if (duracionMensaje > 0f)
        {
            tiempoMensaje += dt;
            float resto = duracionMensaje - tiempoMensaje;
            Color c = colorMensaje;
            c.a *= Mathf.Clamp01(resto / 0.2f);
            textoMensaje.color = c;
            float escala = pulsoMensaje ? Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(tiempoMensaje / 0.15f)) : 1f;
            textoMensaje.rectTransform.localScale = Vector3.one * escala;
            if (resto <= 0f) textoMensaje.text = "";
        }

        if (tiempoPopup > 0f)
        {
            tiempoPopup -= dt;
            Color c = colorPopup;
            c.a = Mathf.Clamp01(tiempoPopup / 0.3f);
            textoPopup.color = c;
            textoPopup.rectTransform.anchoredPosition = new Vector2(0f, -45f - (0.5f - tiempoPopup) * 30f);
        }

        if (tiempoHitmarker > 0f)
        {
            tiempoHitmarker -= dt;
            float a = Mathf.Clamp01(tiempoHitmarker / 0.15f);
            foreach (Image i in partesHitmarker) { Color c = i.color; c.a = a; i.color = c; }
        }

        if (tiempoDestello > 0f)
        {
            tiempoDestello -= dt;
            Color c = colorDestello;
            c.a *= Mathf.Clamp01(tiempoDestello / 0.35f);
            destello.color = c;
        }
    }

    void ActualizarRadar(ModoBase m)
    {
        Transform jugador = juego.jugador.transform;
        for (int i = 0; i < puntosRadar.Count; i++)
        {
            bool visible = i < m.objetivos.Count && m.objetivos[i] != null;
            puntosRadar[i].gameObject.SetActive(visible);
            if (!visible) continue;
            Vector3 local = jugador.InverseTransformPoint(m.objetivos[i].transform.position);
            Vector2 plano = new Vector2(local.x, local.z).normalized * 70f;
            puntosRadar[i].anchoredPosition = plano;
        }
    }

    public void MensajeCentro(string texto, float duracion, Color color, bool pulso = false)
    {
        textoMensaje.text = texto;
        colorMensaje = color;
        textoMensaje.color = color;
        tiempoMensaje = 0f;
        duracionMensaje = duracion < 0f ? float.MaxValue : duracion;
        pulsoMensaje = pulso;
        textoMensaje.rectTransform.localScale = Vector3.one;
    }

    public void OcultarMensaje()
    {
        if (textoMensaje == null) return;
        textoMensaje.text = "";
        duracionMensaje = 0f;
    }

    public void Popup(string texto, Color color)
    {
        textoPopup.text = texto;
        colorPopup = color;
        tiempoPopup = 0.5f;
    }

    public void Hitmarker(bool cabeza)
    {
        tiempoHitmarker = 0.18f;
        Color c = cabeza ? ColorDorado : Color.white;
        foreach (Image i in partesHitmarker) i.color = c;
        hitmarker.localScale = Vector3.one * (cabeza ? 1.3f : 1f);
    }

    public void Destello(Color color)
    {
        colorDestello = color;
        tiempoDestello = 0.35f;
    }

    // Mira: cuatro líneas y un punto central
    RectTransform CrearMira(Transform padre, List<Image> partes)
    {
        RectTransform raiz = Crear("Mira", padre);
        Colocar(raiz, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        foreach (Vector2 d in dirs)
        {
            Image contorno = Imagen(raiz, "Contorno", new Color(0f, 0f, 0f, 0.6f), false);
            Colocar(contorno.rectTransform, new Vector2(0.5f, 0.5f), d * 9f, d.x != 0f ? new Vector2(10f, 4f) : new Vector2(4f, 10f));
            Image linea = Imagen(raiz, "Linea", Color.white, false);
            Colocar(linea.rectTransform, new Vector2(0.5f, 0.5f), d * 9f, d.x != 0f ? new Vector2(8f, 2f) : new Vector2(2f, 8f));
            partes.Add(linea);
        }
        Image punto = Imagen(raiz, "Punto", Color.white, false);
        Colocar(punto.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2f, 2f));
        partes.Add(punto);
        return raiz;
    }

    void AplicarMira()
    {
        foreach (Image i in partesMira) i.color = Configuracion.Color;
        mira.localScale = Vector3.one * Configuracion.TamanoMira;
        foreach (Image i in partesVistaMira) i.color = Configuracion.Color;
        if (vistaMira != null) vistaMira.localScale = Vector3.one * Configuracion.TamanoMira * 2f;
    }

    // =====================================================================
    // Menú principal
    // =====================================================================

    static readonly string[] Consejos =
    {
        "Consejo: baja la sensibilidad si te pasas de largo en los flicks.",
        "Consejo: en Seguimiento mueve el brazo, no solo la muñeca.",
        "Consejo: la precisión primero, la velocidad llega sola.",
        "Consejo: en Galería de tiro apunta a la altura de la cabeza.",
        "Consejo: juega el mismo modo varias veces para ver tu progreso.",
        "Consejo: en el Duelo, muévete y dispara solo cuando te detienes."
    };

    void ConstruirMenu()
    {
        menu = Crear("Menu", lienzo).gameObject;
        Estirar((RectTransform)menu.transform);

        Image velo = Imagen(menu.transform, "Velo", new Color(0.02f, 0.03f, 0.05f, 0.35f), false);
        Estirar(velo.rectTransform);

        Image lateral = Imagen(menu.transform, "Lateral", ColorFondo, false);
        lateral.rectTransform.anchorMin = new Vector2(0f, 0f);
        lateral.rectTransform.anchorMax = new Vector2(0f, 1f);
        lateral.rectTransform.pivot = new Vector2(0f, 0.5f);
        lateral.rectTransform.sizeDelta = new Vector2(640f, 0f);
        lateral.rectTransform.anchoredPosition = Vector2.zero;

        Image linea = Imagen(lateral.transform, "Linea", ColorAcento, false);
        linea.rectTransform.anchorMin = new Vector2(1f, 0f);
        linea.rectTransform.anchorMax = new Vector2(1f, 1f);
        linea.rectTransform.sizeDelta = new Vector2(4f, 0f);
        linea.rectTransform.anchoredPosition = Vector2.zero;

        TextoEn(lateral.transform, "AIM ARENA", 92, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0f, 0.5f), new Vector2(330f, 300f), new Vector2(520f, 110f));
        TextoEn(lateral.transform, "Entrenador de puntería con " + Juego.Modos.Count + " minijuegos", 24, ColorAcento, TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(0f, 0.5f), new Vector2(330f, 230f), new Vector2(520f, 40f));

        Boton(lateral.transform, "Jugar", new Vector2(0f, 0.5f), new Vector2(330f, 100f), new Vector2(520f, 76f), MostrarModos, ColorAcento, Color.black, 32);
        Boton(lateral.transform, "Estadísticas", new Vector2(0f, 0.5f), new Vector2(330f, 4f), new Vector2(520f, 76f), MostrarEstadisticas);
        Boton(lateral.transform, "Opciones", new Vector2(0f, 0.5f), new Vector2(330f, -92f), new Vector2(520f, 76f), () => MostrarOpciones(false));
        Boton(lateral.transform, "Salir", new Vector2(0f, 0.5f), new Vector2(330f, -188f), new Vector2(520f, 76f), juego.Salir);

        TextoEn(lateral.transform, Consejos[UnityEngine.Random.Range(0, Consejos.Length)], 20, ColorTextoSuave, TextAnchor.MiddleLeft, FontStyle.Italic, new Vector2(0f, 0f), new Vector2(330f, 110f), new Vector2(520f, 60f));
        TextoEn(lateral.transform, "Hecho en Unity por Syppex2", 18, new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(0f, 0f), new Vector2(330f, 50f), new Vector2(520f, 30f));
    }

    // =====================================================================
    // Selección de modo
    // =====================================================================

    readonly List<KeyValuePair<InfoModo, Text>> textosRecord = new List<KeyValuePair<InfoModo, Text>>();
    Selector selectorDificultadModos, selectorDuracion;

    void ConstruirModos()
    {
        modos = Crear("Modos", lienzo).gameObject;
        Estirar((RectTransform)modos.transform);
        Image fondo = Imagen(modos.transform, "Fondo", ColorFondo, false);
        Estirar(fondo.rectTransform);

        TextoEn(modos.transform, "ELIGE UN MODO", 54, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -75f), new Vector2(900f, 70f));
        TextoEn(modos.transform, "Haz clic en un modo para empezar. La dificultad cambia el tamaño y la velocidad de los objetivos.", 22, ColorTextoSuave, TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 1f), new Vector2(0f, -125f), new Vector2(1400f, 34f));

        const float ancho = 400f, alto = 210f, espacioX = 24f, espacioY = 22f;
        for (int i = 0; i < Juego.Modos.Count; i++)
        {
            InfoModo info = Juego.Modos[i];
            int col = i % 4, fila = i / 4;
            Vector2 pos = new Vector2((col - 1.5f) * (ancho + espacioX), (1 - fila) * (alto + espacioY) + 25f);
            CrearTarjeta(info, pos, new Vector2(ancho, alto));
        }

        selectorDificultadModos = CrearSelector(modos.transform, "Dificultad", new Vector2(0.5f, 0f), new Vector2(-560f, 80f),
            () => Configuracion.NombresDificultad[Configuracion.Dificultad],
            paso => { Configuracion.Dificultad = (Configuracion.Dificultad + paso + 3) % 3; RefrescarTarjetas(); });
        selectorDuracion = CrearSelector(modos.transform, "Duración", new Vector2(0.5f, 0f), new Vector2(-60f, 80f),
            () => Configuracion.Duracion + " s",
            paso => { int n = Configuracion.Duraciones.Length; Configuracion.IndiceDuracion = (Configuracion.IndiceDuracion + paso + n) % n; });
        Boton(modos.transform, "Volver", new Vector2(0.5f, 0f), new Vector2(620f, 80f), new Vector2(260f, 64f), MostrarMenu);
    }

    void CrearTarjeta(InfoModo info, Vector2 pos, Vector2 tam)
    {
        Button b = Boton(modos.transform, "", new Vector2(0.5f, 0.5f), pos, tam, () => juego.ElegirModo(info), ColorTarjeta);
        Transform t = b.transform;

        Image banda = Imagen(t, "Banda", info.color, false);
        banda.rectTransform.anchorMin = new Vector2(0f, 1f);
        banda.rectTransform.anchorMax = new Vector2(1f, 1f);
        banda.rectTransform.pivot = new Vector2(0.5f, 1f);
        banda.rectTransform.sizeDelta = new Vector2(-24f, 5f);
        banda.rectTransform.anchoredPosition = new Vector2(0f, -10f);

        TextoEn(t, info.nombre, 30, Color.white, TextAnchor.UpperLeft, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(tam.x - 40f, 40f));
        TextoEn(t, info.categoria.ToUpper(), 17, info.color, TextAnchor.UpperLeft, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(tam.x - 40f, 24f));
        TextoEn(t, info.descripcion, 19, ColorTextoSuave, TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0.5f, 1f), new Vector2(0f, -122f), new Vector2(tam.x - 40f, 56f));
        Text record = TextoEn(t, "", 18, Color.white, TextAnchor.LowerLeft, FontStyle.Normal, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(tam.x - 40f, 26f));
        textosRecord.Add(new KeyValuePair<InfoModo, Text>(info, record));
    }

    void RefrescarTarjetas()
    {
        int d = Configuracion.Dificultad;
        foreach (var par in textosRecord)
        {
            int mejor = Records.MejorPuntaje(par.Key.id, d);
            par.Value.text = mejor > 0 ? "Récord: " + mejor.ToString("N0") + "     Partidas: " + Records.Partidas(par.Key.id, d) : "Sin récord todavía";
            par.Value.color = mejor > 0 ? Color.white : new Color(1f, 1f, 1f, 0.4f);
        }
        selectorDificultadModos?.Refrescar();
        selectorDuracion?.Refrescar();
    }

    // =====================================================================
    // Opciones
    // =====================================================================

    Slider sliderSens, sliderFov, sliderVolumen, sliderMira;
    Text valorSens, valorFov, valorVolumen, valorMira, textoEquivalencia;
    Selector selectorColor;
    RectTransform vistaMira;
    readonly List<Image> partesVistaMira = new List<Image>();
    bool refrescandoOpciones;

    void ConstruirOpciones()
    {
        opciones = Crear("Opciones", lienzo).gameObject;
        Estirar((RectTransform)opciones.transform);
        Image fondo = Imagen(opciones.transform, "Fondo", ColorFondo, false);
        Estirar(fondo.rectTransform);

        Image panel = Imagen(opciones.transform, "Panel", ColorPanel, true);
        Colocar(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 800f));
        Transform p = panel.transform;

        TextoEn(p, "OPCIONES", 50, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(800f, 64f));

        float y = 250f;
        sliderSens = FilaSlider(p, "Sensibilidad", y, 0.05f, 4f, v => { Configuracion.Sensibilidad = Mathf.Round(v * 100f) / 100f; RefrescarValores(); }, out valorSens);
        textoEquivalencia = TextoEn(p, "", 19, ColorTextoSuave, TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(0.5f, 0.5f), new Vector2(-160f, y - 40f), new Vector2(700f, 28f));
        y -= 110f;
        sliderFov = FilaSlider(p, "Campo de visión", y, 60f, 110f, v => { Configuracion.CampoVision = Mathf.Round(v); RefrescarValores(); }, out valorFov);
        y -= 90f;
        sliderVolumen = FilaSlider(p, "Volumen", y, 0f, 1f, v => { Configuracion.Volumen = v; RefrescarValores(); }, out valorVolumen);
        y -= 90f;
        sliderMira = FilaSlider(p, "Tamaño de la mira", y, 0.5f, 2.5f, v => { Configuracion.TamanoMira = Mathf.Round(v * 10f) / 10f; RefrescarValores(); }, out valorMira);
        y -= 90f;
        selectorColor = CrearSelector(p, "Color de la mira", new Vector2(0.5f, 0.5f), new Vector2(-280f, y),
            () => Configuracion.NombresColorMira[Configuracion.ColorMira],
            paso => { int n = Configuracion.ColoresMira.Length; Configuracion.ColorMira = (Configuracion.ColorMira + paso + n) % n; AplicarMira(); });

        // Vista previa de la mira
        Image cuadro = Imagen(p, "VistaPrevia", new Color(0.2f, 0.23f, 0.29f), true);
        Colocar(cuadro.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(430f, y - 50f), new Vector2(150f, 150f));
        vistaMira = CrearMira(cuadro.transform, partesVistaMira);

        Boton(p, "Restablecer", new Vector2(0.5f, 0f), new Vector2(-170f, 70f), new Vector2(300f, 64f), Restablecer);
        Boton(p, "Volver", new Vector2(0.5f, 0f), new Vector2(170f, 70f), new Vector2(300f, 64f), VolverDeOpciones, ColorAcento, Color.black);
    }

    Slider FilaSlider(Transform padre, string nombre, float y, float min, float max, Action<float> alCambiar, out Text valor)
    {
        TextoEn(padre, nombre, 26, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(0.5f, 0.5f), new Vector2(-330f, y), new Vector2(360f, 40f));
        Slider s = CrearSlider(padre, new Vector2(80f, y), new Vector2(420f, 30f), min, max);
        valor = TextoEn(padre, "", 24, ColorAcento, TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(430f, y), new Vector2(240f, 40f));
        s.onValueChanged.AddListener(v => { if (!refrescandoOpciones) alCambiar(v); });
        return s;
    }

    void RefrescarOpciones()
    {
        refrescandoOpciones = true;
        sliderSens.value = Configuracion.Sensibilidad;
        sliderFov.value = Configuracion.CampoVision;
        sliderVolumen.value = Configuracion.Volumen;
        sliderMira.value = Configuracion.TamanoMira;
        refrescandoOpciones = false;
        RefrescarValores();
    }

    void RefrescarValores()
    {
        valorSens.text = Configuracion.Sensibilidad.ToString("0.00");
        textoEquivalencia.text = "Equivale más o menos a " + Configuracion.EquivalenteCS.ToString("0.00") + " en CS2 y " +
                                 Configuracion.EquivalenteValorant.ToString("0.000") + " en Valorant";
        float fov = Configuracion.CampoVision;
        float aspecto = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
        float horizontal = 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * aspecto) * Mathf.Rad2Deg;
        valorFov.text = Mathf.RoundToInt(fov) + "°  (" + Mathf.RoundToInt(horizontal) + "° horiz.)";
        valorVolumen.text = Mathf.RoundToInt(Configuracion.Volumen * 100f) + " %";
        valorMira.text = Configuracion.TamanoMira.ToString("0.0") + "x";
        selectorColor.Refrescar();
        AplicarMira();
    }

    void Restablecer()
    {
        Configuracion.Sensibilidad = 0.5f;
        Configuracion.CampoVision = 70f;
        Configuracion.Volumen = 0.7f;
        Configuracion.TamanoMira = 1f;
        Configuracion.ColorMira = 0;
        RefrescarOpciones();
    }

    // =====================================================================
    // Estadísticas
    // =====================================================================

    readonly List<Text[]> filasEstadisticas = new List<Text[]>();
    Selector selectorDificultadStats;
    Text textoTotales, textoBorrar;
    bool confirmarBorrado;
    int dificultadStats = 1;

    void ConstruirEstadisticas()
    {
        estadisticas = Crear("Estadisticas", lienzo).gameObject;
        Estirar((RectTransform)estadisticas.transform);
        Image fondo = Imagen(estadisticas.transform, "Fondo", ColorFondo, false);
        Estirar(fondo.rectTransform);

        Image panel = Imagen(estadisticas.transform, "Panel", ColorPanel, true);
        Colocar(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 940f));
        Transform p = panel.transform;

        TextoEn(p, "ESTADÍSTICAS", 50, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(800f, 64f));
        dificultadStats = Configuracion.Dificultad;
        selectorDificultadStats = CrearSelector(p, "Dificultad", new Vector2(0.5f, 1f), new Vector2(0f, -125f),
            () => Configuracion.NombresDificultad[dificultadStats],
            paso => { dificultadStats = (dificultadStats + paso + 3) % 3; RefrescarEstadisticas(); });

        float[] columnas = { -400f, -110f, 90f, 290f, 490f };
        string[] titulos = { "Modo", "Categoría", "Partidas", "Mejor puntaje", "Mejor precisión" };
        float y = 280f;
        for (int c = 0; c < columnas.Length; c++)
            TextoEn(p, titulos[c], 21, ColorTextoSuave, c == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(columnas[c], y), new Vector2(c == 0 ? 380f : 200f, 34f));

        for (int i = 0; i < Juego.Modos.Count; i++)
        {
            y -= 47f;
            if (i % 2 == 0)
            {
                Image franja = Imagen(p, "Franja", new Color(1f, 1f, 1f, 0.035f), true);
                Colocar(franja.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1220f, 44f));
            }
            Text[] fila = new Text[columnas.Length];
            for (int c = 0; c < columnas.Length; c++)
                fila[c] = TextoEn(p, "", 23, Color.white, c == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, c == 0 ? FontStyle.Bold : FontStyle.Normal,
                    new Vector2(0.5f, 0.5f), new Vector2(columnas[c], y), new Vector2(c == 0 ? 380f : 200f, 40f));
            filasEstadisticas.Add(fila);
        }

        textoTotales = TextoEn(p, "", 22, ColorTextoSuave, TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(0.5f, 0f), new Vector2(-400f, 70f), new Vector2(420f, 40f));
        Button borrar = Boton(p, "Borrar récords", new Vector2(0.5f, 0f), new Vector2(120f, 70f), new Vector2(340f, 64f), BorrarRecords, new Color(0.45f, 0.16f, 0.18f));
        textoBorrar = borrar.GetComponentInChildren<Text>();
        Boton(p, "Volver", new Vector2(0.5f, 0f), new Vector2(460f, 70f), new Vector2(260f, 64f), MostrarMenu, ColorAcento, Color.black);
    }

    void RefrescarEstadisticas()
    {
        int total = 0;
        for (int i = 0; i < Juego.Modos.Count; i++)
        {
            InfoModo m = Juego.Modos[i];
            Text[] fila = filasEstadisticas[i];
            int partidas = Records.Partidas(m.id, dificultadStats);
            int mejor = Records.MejorPuntaje(m.id, dificultadStats);
            float precision = Records.MejorPrecision(m.id, dificultadStats);
            total += Records.PartidasTotales(m.id);

            fila[0].text = m.nombre;
            fila[0].color = m.color;
            fila[1].text = m.categoria;
            fila[1].color = ColorTextoSuave;
            fila[2].text = partidas.ToString();
            fila[3].text = mejor > 0 ? mejor.ToString("N0") : "-";
            fila[4].text = partidas > 0 ? (precision * 100f).ToString("0.0") + " %" : "-";
        }
        textoTotales.text = "Partidas jugadas en total: " + total;
        textoBorrar.text = confirmarBorrado ? "¿Seguro? Clic otra vez" : "Borrar récords";
        selectorDificultadStats.Refrescar();
    }

    void BorrarRecords()
    {
        if (!confirmarBorrado)
        {
            confirmarBorrado = true;
        }
        else
        {
            Records.BorrarTodo(Juego.Modos);
            confirmarBorrado = false;
        }
        RefrescarEstadisticas();
    }

    // =====================================================================
    // Pausa
    // =====================================================================

    void ConstruirPausa()
    {
        pausa = Crear("Pausa", lienzo).gameObject;
        Estirar((RectTransform)pausa.transform);
        Image fondo = Imagen(pausa.transform, "Fondo", new Color(0.02f, 0.03f, 0.05f, 0.75f), false);
        Estirar(fondo.rectTransform);

        TextoEn(pausa.transform, "PAUSA", 80, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(0f, 290f), new Vector2(800f, 100f));
        Vector2 tam = new Vector2(460f, 70f);
        Boton(pausa.transform, "Reanudar", new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), tam, juego.Reanudar, ColorAcento, Color.black);
        Boton(pausa.transform, "Reiniciar", new Vector2(0.5f, 0.5f), new Vector2(0f, 72f), tam, juego.Reiniciar);
        Boton(pausa.transform, "Opciones", new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), tam, () => MostrarOpciones(true));
        Boton(pausa.transform, "Elegir otro modo", new Vector2(0.5f, 0.5f), new Vector2(0f, -104f), tam, ElegirOtroModo);
        Boton(pausa.transform, "Menú principal", new Vector2(0.5f, 0.5f), new Vector2(0f, -192f), tam, juego.SalirAlMenu);
    }

    // =====================================================================
    // Resultados
    // =====================================================================

    Text resModo, resSubtitulo, resPuntaje, resRecord;
    readonly List<Text[]> resFilas = new List<Text[]>();

    void ConstruirResultados()
    {
        resultados = Crear("Resultados", lienzo).gameObject;
        Estirar((RectTransform)resultados.transform);
        Image fondo = Imagen(resultados.transform, "Fondo", ColorFondo, false);
        Estirar(fondo.rectTransform);

        Image panel = Imagen(resultados.transform, "Panel", ColorPanel, true);
        Colocar(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 900f));
        Transform p = panel.transform;

        resModo = TextoEn(p, "", 48, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 60f));
        resSubtitulo = TextoEn(p, "", 22, ColorTextoSuave, TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 1f), new Vector2(0f, -105f), new Vector2(900f, 30f));
        TextoEn(p, "PUNTAJE", 22, ColorTextoSuave, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(400f, 30f));
        resPuntaje = TextoEn(p, "", 110, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(900f, 130f));
        resRecord = TextoEn(p, "", 26, ColorDorado, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(0f, -320f), new Vector2(900f, 36f));

        float y = -380f;
        for (int i = 0; i < 7; i++)
        {
            Text nombre = TextoEn(p, "", 25, ColorTextoSuave, TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(0.5f, 1f), new Vector2(-150f, y), new Vector2(500f, 40f));
            Text valor = TextoEn(p, "", 25, Color.white, TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(0.5f, 1f), new Vector2(220f, y), new Vector2(360f, 40f));
            resFilas.Add(new[] { nombre, valor });
            y -= 46f;
        }

        Boton(p, "Reintentar (R)", new Vector2(0.5f, 0f), new Vector2(-300f, 70f), new Vector2(270f, 66f), juego.Reiniciar, ColorAcento, Color.black);
        Boton(p, "Elegir modo", new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(270f, 66f), ElegirOtroModo);
        Boton(p, "Menú principal", new Vector2(0.5f, 0f), new Vector2(300f, 70f), new Vector2(270f, 66f), juego.SalirAlMenu);
    }

    public void MostrarResultados(InfoModo info, Resultado r, string subtitulo, int recordAnterior, bool nuevoRecord)
    {
        resModo.text = info.nombre;
        resModo.color = info.color;
        resSubtitulo.text = subtitulo;
        resPuntaje.text = r.puntaje.ToString("N0");
        resPuntaje.color = nuevoRecord ? ColorDorado : Color.white;
        resRecord.text = nuevoRecord ? "¡NUEVO RÉCORD!" : recordAnterior > 0 ? "Récord: " + recordAnterior.ToString("N0") : "";
        resRecord.color = nuevoRecord ? ColorDorado : ColorTextoSuave;

        for (int i = 0; i < resFilas.Count; i++)
        {
            bool hay = i < r.filas.Count;
            resFilas[i][0].text = hay ? r.filas[i].Key : "";
            resFilas[i][1].text = hay ? r.filas[i].Value : "";
        }
        Mostrar(resultados);
    }

    // =====================================================================
    // Piezas reutilizables
    // =====================================================================

    class Selector
    {
        public Text valor;
        public Func<string> texto;
        public void Refrescar() => valor.text = texto();
    }

    Selector CrearSelector(Transform padre, string titulo, Vector2 ancla, Vector2 pos, Func<string> texto, Action<int> cambiar)
    {
        RectTransform raiz = Crear("Selector " + titulo, padre);
        Colocar(raiz, ancla, pos, new Vector2(460f, 60f));
        TextoEn(raiz, titulo, 24, ColorTextoSuave, TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(0f, 0.5f), new Vector2(90f, 0f), new Vector2(180f, 40f));
        Selector s = new Selector { texto = texto };
        Boton(raiz, "<", new Vector2(0f, 0.5f), new Vector2(215f, 0f), new Vector2(50f, 50f), () => { cambiar(-1); s.Refrescar(); });
        s.valor = TextoEn(raiz, texto(), 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0f, 0.5f), new Vector2(325f, 0f), new Vector2(160f, 40f));
        Boton(raiz, ">", new Vector2(0f, 0.5f), new Vector2(435f, 0f), new Vector2(50f, 50f), () => { cambiar(1); s.Refrescar(); });
        return s;
    }

    Slider CrearSlider(Transform padre, Vector2 pos, Vector2 tam, float min, float max)
    {
        RectTransform raiz = Crear("Slider", padre);
        Colocar(raiz, new Vector2(0.5f, 0.5f), pos, tam);

        Image fondo = Imagen(raiz, "Fondo", new Color(0.22f, 0.26f, 0.33f), true);
        fondo.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        fondo.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        fondo.rectTransform.sizeDelta = new Vector2(0f, 10f);
        fondo.rectTransform.anchoredPosition = Vector2.zero;

        RectTransform areaRelleno = Crear("Area relleno", raiz);
        areaRelleno.anchorMin = new Vector2(0f, 0.5f);
        areaRelleno.anchorMax = new Vector2(1f, 0.5f);
        areaRelleno.sizeDelta = new Vector2(0f, 10f);
        areaRelleno.anchoredPosition = Vector2.zero;
        Image relleno = Imagen(areaRelleno, "Relleno", ColorAcento, true);
        relleno.rectTransform.sizeDelta = Vector2.zero;

        RectTransform areaManija = Crear("Area manija", raiz);
        Estirar(areaManija);
        areaManija.offsetMin = new Vector2(12f, 0f);
        areaManija.offsetMax = new Vector2(-12f, 0f);
        Image manija = Imagen(areaManija, "Manija", Color.white, false);
        manija.sprite = spriteCirculo;
        manija.rectTransform.sizeDelta = new Vector2(28f, 0f);

        Slider s = raiz.gameObject.AddComponent<Slider>();
        s.fillRect = relleno.rectTransform;
        s.handleRect = manija.rectTransform;
        s.targetGraphic = manija;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = min;
        s.maxValue = max;
        s.navigation = new Navigation { mode = Navigation.Mode.None };
        return s;
    }

    Button Boton(Transform padre, string etiqueta, Vector2 ancla, Vector2 pos, Vector2 tam, Action accion,
                 Color? color = null, Color? colorTexto = null, int tamTexto = 26)
    {
        Color baseColor = color ?? ColorBoton;
        Image img = Imagen(padre, "Boton " + etiqueta, Color.white, true);
        img.raycastTarget = true;
        Colocar(img.rectTransform, ancla, pos, tam);

        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.normalColor = baseColor;
        cb.highlightedColor = Color.Lerp(baseColor, Color.white, 0.18f);
        cb.pressedColor = Color.Lerp(baseColor, Color.black, 0.2f);
        cb.selectedColor = baseColor;
        cb.disabledColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.4f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.onClick.AddListener(() => { Sonidos.Clic(); accion(); });

        if (etiqueta != "")
            Texto(img.transform, etiqueta, tamTexto, colorTexto ?? Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        return b;
    }

    RectTransform Crear(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    Image Imagen(Transform padre, string nombre, Color color, bool redondeada)
    {
        RectTransform rt = Crear(nombre, padre);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        if (redondeada)
        {
            img.sprite = spriteRedondeado;
            img.type = Image.Type.Sliced;
        }
        return img;
    }

    Text Texto(Transform padre, string contenido, int tam, Color color, TextAnchor alineacion, FontStyle estilo = FontStyle.Normal)
    {
        RectTransform rt = Crear("Texto", padre);
        Estirar(rt);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = fuente;
        t.text = contenido;
        t.fontSize = tam;
        t.color = color;
        t.alignment = alineacion;
        t.fontStyle = estilo;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    Text TextoEn(Transform padre, string contenido, int tam, Color color, TextAnchor alineacion, FontStyle estilo, Vector2 ancla, Vector2 pos, Vector2 caja)
    {
        Text t = Texto(padre, contenido, tam, color, alineacion, estilo);
        Colocar(t.rectTransform, ancla, pos, caja);
        return t;
    }

    static void Sombra(Text t)
    {
        Shadow s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.6f);
        s.effectDistance = new Vector2(2f, -2f);
    }

    static void Colocar(RectTransform rt, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
    }

    static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Sprite blanco con esquinas redondeadas (9-slice) generado por código.
    // Con radio igual a la mitad del tamaño queda un círculo.
    static Sprite CrearSpriteRedondeado(int tam, int radio)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[tam * tam];
        float mitad = tam / 2f;
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - mitad) - (mitad - radio), 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - mitad) - (mitad - radio), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radio;
                byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                px[y * tam + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        float borde = Mathf.Min(radio, tam / 2f - 1f);
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(borde, borde, borde, borde));
    }
}
