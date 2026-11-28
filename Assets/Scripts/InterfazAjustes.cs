using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

// Pantalla de Ajustes, dividida en pestañas: Sensibilidad, Mira, Controles, Audio y video, y Datos.
// Cada cambio se guarda al tiro en Configuracion (PlayerPrefs), así que no hay botón "Guardar".
public partial class Interfaz
{
    static readonly string[] pestanasAjustes = { "Sensibilidad", "Mira", "Controles", "Audio y video", "Datos" };
    readonly List<RectTransform> panelesAjustes = new List<RectTransform>();
    Segmentado ajustesPestanas;
    int pestanaAjustes;

    // Sensibilidad
    Slider sensSlider, fovSlider;
    InputField sensCampo, dpiCampo, convCampo;
    Text fovValor, convResultado, convPista;
    Segmentado dpiSelector, convJuego;
    int juegoConversion;
    readonly List<Text> equivalencias = new List<Text>();
    Interruptor retrocesoInt;
    static readonly int[] dpisComunes = { 400, 800, 1600, 3200 };

    // Mira
    readonly List<Elemento> estilosMira = new List<Elemento>();
    readonly List<Elemento> coloresMira = new List<Elemento>();
    readonly List<Mira> mirasVista = new List<Mira>();
    Slider tamanoSlider, grosorSlider, separacionSlider;
    Text tamanoValor, grosorValor, separacionValor;
    Interruptor puntoInt, contornoInt;

    // Controles
    readonly List<Text> textosTeclas = new List<Text>();
    int accionCapturando = -1;
    int frameFinCaptura = -10;
    Interruptor invertirInt;

    // Audio y video
    Slider volumenSlider, musicaSlider;
    Text volumenValor, musicaValor;
    Segmentado fpsSelector;
    Interruptor pantallaInt, mostrarFpsInt;

    // Datos
    Text borrarHistTexto, borrarRecTexto;
    bool confirmarHist, confirmarRec;

    bool refrescandoAjustes;   // Evita que mover un slider por código dispare su propio evento

    // Mientras se espera una tecla nueva, Esc solo cancela (no sale de la pantalla)
    public bool CapturandoTecla => accionCapturando >= 0 || Time.frameCount - frameFinCaptura <= 1;

    void ConstruirAjustes(RectTransform r)
    {
        Encabezado(r, "Ajustes", "Los cambios se guardan automáticamente.");
        ajustesPestanas = CrearSegmentado(r, pestanasAjustes, i => { pestanaAjustes = i; MostrarPestanaAjustes(); }, true, 17);
        TL(ajustesPestanas.raiz, 0f, 88f, 720f, 40f);
        Divisor(r, 128f);

        foreach (string nombre in pestanasAjustes)
        {
            RectTransform p = N(nombre, r);
            Llenar(p, 0f, 156f, 0f, 0f);
            panelesAjustes.Add(p);
        }
        ConstruirSensibilidad(panelesAjustes[0]);
        ConstruirMiraAjustes(panelesAjustes[1]);
        ConstruirControles(panelesAjustes[2]);
        ConstruirAudioVideo(panelesAjustes[3]);
        ConstruirDatos(panelesAjustes[4]);

        refrescar[Seccion.Ajustes] = () => { accionCapturando = -1; confirmarHist = confirmarRec = false; RefrescarAjustes(); MostrarPestanaAjustes(); };
    }

    void MostrarPestanaAjustes()
    {
        ajustesPestanas.Marcar(pestanaAjustes);
        for (int i = 0; i < panelesAjustes.Count; i++) panelesAjustes[i].gameObject.SetActive(i == pestanaAjustes);
        Aparecer(panelesAjustes[pestanaAjustes]);
    }

    // Una fila de ajuste: nombre (y una explicación chica) a la izquierda; devuelve la zona para el control
    static RectTransform FilaAjuste(RectTransform padre, float y, string nombre, string detalle, float alto = 64f)
    {
        Text n = T(padre, nombre, Estilo.Media, 18, Estilo.Texto);
        TL(n.rectTransform, 0f, y + (string.IsNullOrEmpty(detalle) ? 0f : -10f), 330f, alto);
        if (!string.IsNullOrEmpty(detalle))
        {
            Text d = T(padre, detalle, Estilo.Regular, 14, Estilo.TextoTer);
            TL(d.rectTransform, 0f, y + 38f, 330f, 20f);
        }
        RectTransform zona = N("Control", padre);
        zona.anchorMin = new Vector2(0f, 1f);
        zona.anchorMax = new Vector2(1f, 1f);
        zona.pivot = new Vector2(0f, 1f);
        zona.offsetMin = new Vector2(350f, -y - alto);
        zona.offsetMax = new Vector2(0f, -y);
        return zona;
    }

    // Lee un número escrito por el jugador; acepta coma o punto como decimal ("0,5" o "0.5")
    static bool LeerNumero(string texto, out float valor) =>
        float.TryParse((texto ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out valor);

    // =====================================================================
    // SENSIBILIDAD
    // =====================================================================

    void ConstruirSensibilidad(RectTransform p)
    {
        RectTransform izq = N("Izquierda", p);
        Bloque(izq, 0f, 0.6f, 0f, 0f, 0f, 32f);

        RectTransform z = FilaAjuste(izq, 0f, "Sensibilidad", "Giro de cámara: 0,1° × sensibilidad por count");
        sensSlider = CrearDeslizador(z, 0.05f, 4f);
        LeftMid((RectTransform)sensSlider.transform, 0f, 260f, 24f);
        sensSlider.onValueChanged.AddListener(v => { if (!refrescandoAjustes) { Configuracion.Sensibilidad = Mathf.Round(v * 1000f) / 1000f; RefrescarAjustes(); } });
        sensCampo = CrearCampoTexto(z, 20, 8);
        LeftMid((RectTransform)sensCampo.transform, 280f, 100f, 40f);
        sensCampo.onEndEdit.AddListener(t => { if (LeerNumero(t, out float v)) Configuracion.Sensibilidad = Mathf.Clamp(v, 0.01f, 10f); RefrescarAjustes(); });

        z = FilaAjuste(izq, 80f, "DPI de tu mouse", "Viene en la caja o en el programa del mouse");
        dpiSelector = CrearSegmentado(z, new[] { "400", "800", "1600", "3200" }, i => { Configuracion.Dpi = dpisComunes[i]; RefrescarAjustes(); });
        LeftMid(dpiSelector.raiz, 0f, 260f, 38f);
        dpiCampo = CrearCampoTexto(z, 20, 5);
        LeftMid((RectTransform)dpiCampo.transform, 280f, 100f, 40f);
        dpiCampo.onEndEdit.AddListener(t => { if (LeerNumero(t, out float v)) Configuracion.Dpi = Mathf.Clamp(Mathf.RoundToInt(v), 100, 32000); RefrescarAjustes(); });

        z = FilaAjuste(izq, 160f, "Campo de visión", "Ángulo vertical de la cámara");
        fovSlider = CrearDeslizador(z, 60f, 110f);
        LeftMid((RectTransform)fovSlider.transform, 0f, 260f, 24f);
        fovSlider.onValueChanged.AddListener(v => { if (!refrescandoAjustes) { Configuracion.CampoVision = Mathf.Round(v); RefrescarAjustes(); } });
        fovValor = T(z, "", Estilo.Media, 17, Estilo.Texto);
        LeftMid(fovValor.rectTransform, 288f, 220f, 40f);

        z = FilaAjuste(izq, 240f, "Retroceso visual", "Golpe de cámara al disparar (no mueve la mira)");
        retrocesoInt = CrearInterruptor(z, () => Configuracion.Retroceso, v => Configuracion.Retroceso = v);
        LeftMid((RectTransform)retrocesoInt.elemento.transform, 0f, 60f, 40f);

        // ---- Convertir desde otro juego ----
        Text rot = Rotulo(izq, "Convertir desde otro juego");
        FilaH(rot.rectTransform, 0f, 0f, 336f, 18f);
        string[] opciones = new string[Configuracion.JuegosConversion.Length + 1];
        for (int i = 0; i < Configuracion.JuegosConversion.Length; i++) opciones[i] = Configuracion.JuegosConversion[i];
        opciones[opciones.Length - 1] = "cm/360";
        convJuego = CrearSegmentado(izq, opciones, i => { juegoConversion = i; ActualizarConversion(); }, false, 15);
        FilaH(convJuego.raiz, 0f, 0f, 362f, 38f);

        convPista = T(izq, "", Estilo.Regular, 15, Estilo.TextoSec);
        FilaH(convPista.rectTransform, 0f, 0f, 418f, 22f);
        convCampo = CrearCampoTexto(izq, 22, 10);
        TL((RectTransform)convCampo.transform, 0f, 446f, 160f, 44f);
        convCampo.onValueChanged.AddListener(_ => ActualizarConversion());
        convResultado = T(izq, "", Estilo.Media, 17, Estilo.Texto);
        TL(convResultado.rectTransform, 180f, 446f, 340f, 44f);
        Elemento aplicar = BotonPrimario(izq, "Aplicar", AplicarConversion, 16);
        TL((RectTransform)aplicar.transform, 0f, 506f, 150f, 42f);
        Text nota = T(izq, "Usa el mismo DPI que en el otro juego para que el giro sea idéntico.", Estilo.Regular, 14, Estilo.TextoTer);
        TL(nota.rectTransform, 166f, 506f, 520f, 42f);

        // ---- Derecha: tu sensibilidad traducida a otros juegos ----
        RectTransform der = N("Derecha", p);
        Bloque(der, 0.6f, 1f, 0f, 0f, 32f, 0f);
        der.anchorMin = new Vector2(0.6f, 1f);
        der.offsetMin = new Vector2(32f, -500f);   // Alto fijo: lo justo para la tabla
        Image fondo = Img(der, Estilo.Panel, "Fondo");
        Estirar(fondo.rectTransform);
        fondo.rectTransform.offsetMin = new Vector2(0f, 0f);
        Text rotEq = Rotulo(der, "Tu sensibilidad en otros juegos");
        Rango(rotEq.rectTransform, 0f, 1f, 24f, 18f, 28f, 28f);
        string[] filas = new string[Configuracion.JuegosConversion.Length + 2];
        for (int i = 0; i < Configuracion.JuegosConversion.Length; i++) filas[i] = Configuracion.JuegosConversion[i];
        filas[filas.Length - 2] = "Centímetros por vuelta (360°)";
        filas[filas.Length - 1] = "Grados por count";
        for (int i = 0; i < filas.Length; i++)
        {
            float y = 56f + i * 46f;
            Text n = T(der, filas[i], Estilo.Regular, 16, Estilo.TextoSec);
            Rango(n.rectTransform, 0f, 1f, y, 46f, 28f, 28f);
            Text v = T(der, "", Estilo.Condensada, 22, Estilo.Texto, TextAnchor.MiddleRight);
            Rango(v.rectTransform, 0f, 1f, y, 46f, 28f, 28f);
            equivalencias.Add(v);
            if (i < filas.Length - 1)
            {
                Image d = Img(der, Estilo.Linea, "Divisor");
                Rango(d.rectTransform, 0f, 1f, y + 45f, 1f, 28f, 28f);
            }
        }
        Text aclaracion = T(der, "Cálculo aproximado con los grados por count conocidos de cada juego. En juegos con zoom o FOV distinto puede sentirse levemente diferente.", Estilo.Regular, 13, Estilo.TextoTer, TextAnchor.UpperLeft, true);
        Rango(aclaracion.rectTransform, 0f, 1f, 56f + filas.Length * 46f + 14f, 60f, 28f, 28f);
    }

    float ValorConvertido(out bool valido)
    {
        valido = LeerNumero(convCampo.text, out float v) && v > 0f;
        if (!valido) return 0f;
        return juegoConversion < Configuracion.JuegosConversion.Length
            ? Configuracion.SensDesdeJuego(juegoConversion, v)
            : Configuracion.SensDesdeCm(v, Configuracion.Dpi);
    }

    void ActualizarConversion()
    {
        bool esCm = juegoConversion >= Configuracion.JuegosConversion.Length;
        convPista.text = esCm
            ? "Escribe cuántos centímetros mueves el mouse para dar una vuelta completa (con tu DPI de " + Configuracion.Dpi + ")"
            : "Escribe tu sensibilidad en " + Configuracion.JuegosConversion[juegoConversion];
        float s = ValorConvertido(out bool valido);
        convResultado.text = valido ? "Equivale a " + Estilo.Num(s, "0.###") + " en AimArena" : "";
        convResultado.color = valido ? Estilo.Acento : Estilo.TextoTer;
    }

    void AplicarConversion()
    {
        float s = ValorConvertido(out bool valido);
        if (!valido) { Sonidos.Error(); return; }
        Configuracion.Sensibilidad = Mathf.Clamp(s, 0.01f, 10f);
        RefrescarAjustes();
    }

    // =====================================================================
    // MIRA
    // =====================================================================

    void ConstruirMiraAjustes(RectTransform p)
    {
        RectTransform izq = N("Izquierda", p);
        Bloque(izq, 0f, 0.6f, 0f, 0f, 0f, 32f);

        Text rot = Rotulo(izq, "Estilo");
        FilaH(rot.rectTransform, 0f, 0f, 0f, 18f);
        for (int i = 0; i < Configuracion.NombresEstiloMira.Length; i++)
        {
            int estilo = i;
            Elemento e = CrearElemento(izq, Configuracion.NombresEstiloMira[i]);
            TL((RectTransform)e.transform, i * 84f, 26f, 76f, 76f);
            e.fondoNormal = Estilo.Panel;
            e.fondoHover = Estilo.PanelAlto;
            e.fondoSeleccionado = Estilo.PanelAlto;
            Marco borde = N("Borde", e.transform).gameObject.AddComponent<Marco>();
            Estirar(borde.rectTransform);
            borde.raycastTarget = false;
            e.borde = borde;
            e.bordeNormal = Estilo.ConAlfa(Estilo.LineaFuerte, 0f);
            e.bordeHover = Estilo.LineaFuerte;
            Mira m = N("Mira", e.transform).gameObject.AddComponent<Mira>();
            Llenar(m.rectTransform, 0f, 0f, 0f, 18f);
            m.raycastTarget = false;
            m.estiloForzado = i;
            m.escalaExtra = 1.3f;
            mirasVista.Add(m);
            Text n = T(e.transform, Configuracion.NombresEstiloMira[i], Estilo.Regular, 12, Estilo.TextoSec, TextAnchor.LowerCenter);
            n.rectTransform.offsetMin = new Vector2(0f, 5f);
            e.etiqueta = n;
            e.alClic = () => { Configuracion.EstiloMira = estilo; RefrescarAjustes(); };
            estilosMira.Add(e);
        }

        RectTransform z = FilaAjuste(izq, 128f, "Tamaño", "");
        tamanoSlider = CrearDeslizador(z, 0.4f, 3f);
        LeftMid((RectTransform)tamanoSlider.transform, 0f, 260f, 24f);
        tamanoSlider.onValueChanged.AddListener(v => { if (!refrescandoAjustes) { Configuracion.TamanoMira = Mathf.Round(v * 10f) / 10f; RefrescarAjustes(); } });
        tamanoValor = T(z, "", Estilo.Media, 17, Estilo.Texto);
        LeftMid(tamanoValor.rectTransform, 288f, 100f, 40f);

        z = FilaAjuste(izq, 192f, "Grosor", "");
        grosorSlider = CrearDeslizador(z, 1f, 5f);
        LeftMid((RectTransform)grosorSlider.transform, 0f, 260f, 24f);
        grosorSlider.onValueChanged.AddListener(v => { if (!refrescandoAjustes) { Configuracion.GrosorMira = Mathf.Round(v * 2f) / 2f; RefrescarAjustes(); } });
        grosorValor = T(z, "", Estilo.Media, 17, Estilo.Texto);
        LeftMid(grosorValor.rectTransform, 288f, 100f, 40f);

        z = FilaAjuste(izq, 256f, "Separación del centro", "");
        separacionSlider = CrearDeslizador(z, 0f, 14f);
        LeftMid((RectTransform)separacionSlider.transform, 0f, 260f, 24f);
        separacionSlider.onValueChanged.AddListener(v => { if (!refrescandoAjustes) { Configuracion.SeparacionMira = Mathf.Round(v); RefrescarAjustes(); } });
        separacionValor = T(z, "", Estilo.Media, 17, Estilo.Texto);
        LeftMid(separacionValor.rectTransform, 288f, 100f, 40f);

        z = FilaAjuste(izq, 320f, "Punto central", "");
        puntoInt = CrearInterruptor(z, () => Configuracion.PuntoMira, v => { Configuracion.PuntoMira = v; RefrescarAjustes(); });
        LeftMid((RectTransform)puntoInt.elemento.transform, 0f, 60f, 40f);

        z = FilaAjuste(izq, 384f, "Contorno", "Borde oscuro para verla sobre fondos claros");
        contornoInt = CrearInterruptor(z, () => Configuracion.ContornoMira, v => { Configuracion.ContornoMira = v; RefrescarAjustes(); });
        LeftMid((RectTransform)contornoInt.elemento.transform, 0f, 60f, 40f);

        z = FilaAjuste(izq, 448f, "Color", "");
        for (int i = 0; i < Configuracion.ColoresMira.Length; i++)
        {
            int indice = i;
            Elemento e = CrearElemento(z, Configuracion.NombresColorMira[i]);
            LeftMid((RectTransform)e.transform, i * 44f, 36f, 36f);
            e.fondoNormal = e.fondoHover = e.fondoSeleccionado = e.fondoPresionado = Color.clear;
            Image muestra = Img(e.transform, Configuracion.ColoresMira[i], "Muestra");
            Llenar(muestra.rectTransform, 6f, 6f, 6f, 6f);
            Marco borde = N("Borde", e.transform).gameObject.AddComponent<Marco>();
            Estirar(borde.rectTransform);
            borde.grosor = 2f;
            borde.raycastTarget = false;
            e.borde = borde;
            e.bordeNormal = Estilo.ConAlfa(Estilo.Texto, 0f);
            e.bordeHover = Estilo.TextoTer;
            e.alClic = () => { Configuracion.ColorMira = indice; RefrescarAjustes(); };
            coloresMira.Add(e);
        }

        // ---- Derecha: vista previa grande sobre un fondo parecido a la arena ----
        RectTransform der = N("Vista", p);
        Bloque(der, 0.6f, 1f, 0f, 0f, 32f, 0f);
        der.anchorMin = new Vector2(0.6f, 1f);
        der.offsetMin = new Vector2(32f, -420f);
        Image fondo = Img(der, Estilo.Hex(0x272C35), "Fondo");
        Estirar(fondo.rectTransform);
        Miniatura grilla = N("Grilla", der).gameObject.AddComponent<Miniatura>();
        Estirar(grilla.rectTransform);
        grilla.modo = "";
        grilla.conFondo = true;
        grilla.colorFondo = new Color(1f, 1f, 1f, 0.07f);
        grilla.raycastTarget = false;
        Disco objetivo = N("Objetivo", der).gameObject.AddComponent<Disco>();
        Centro(objetivo.rectTransform, 46f, 30f, 40f, 40f);
        objetivo.color = CatalogoModos.Clic;
        objetivo.raycastTarget = false;
        Mira vista = N("Mira", der).gameObject.AddComponent<Mira>();
        Centro(vista.rectTransform, 0f, 0f, 200f, 200f);
        vista.escalaExtra = 2f;
        vista.raycastTarget = false;
        mirasVista.Add(vista);
        Text pie = T(der, "Vista previa al doble de tamaño", Estilo.Regular, 13, Estilo.TextoSec, TextAnchor.LowerLeft);
        Llenar(pie.rectTransform, 14f, 0f, 14f, 10f);
    }

    // =====================================================================
    // CONTROLES
    // =====================================================================

    void ConstruirControles(RectTransform p)
    {
        RectTransform col = N("Columna", p);
        Bloque(col, 0f, 0.6f, 0f, 0f);

        RectTransform z = FilaAjuste(col, 0f, "Invertir eje vertical", "Mover el mouse hacia arriba mira hacia abajo");
        invertirInt = CrearInterruptor(z, () => Configuracion.InvertirY, v => Configuracion.InvertirY = v);
        LeftMid((RectTransform)invertirInt.elemento.transform, 0f, 60f, 40f);

        Text rot = Rotulo(col, "Teclas · haz clic en una para cambiarla");
        FilaH(rot.rectTransform, 0f, 0f, 92f, 18f);
        for (int i = 0; i < Configuracion.NombresAccion.Length; i++)
        {
            int accion = i;
            float y = 120f + i * 52f;
            Text n = T(col, Configuracion.NombresAccion[i], Estilo.Regular, 17, Estilo.TextoSec);
            TL(n.rectTransform, 0f, y, 330f, 44f);
            Elemento b = BotonSecundario(col, "", () => { accionCapturando = accion; RefrescarAjustes(); }, 16);
            TL((RectTransform)b.transform, 350f, y + 2f, 300f, 40f);
            textosTeclas.Add((Text)b.etiqueta);
        }
        float yFijas = 120f + Configuracion.NombresAccion.Length * 52f + 10f;
        Text fijas = T(col, "Disparar: clic izquierdo   ·   Pausa: Esc   ·   Empezar ejercicio: Enter", Estilo.Regular, 15, Estilo.TextoTer);
        FilaH(fijas.rectTransform, 0f, 0f, yFijas, 22f);
        Elemento restablecer = BotonTexto(col, "Restablecer teclas", () => { Configuracion.RestablecerTeclas(); accionCapturando = -1; RefrescarAjustes(); }, 15);
        TL((RectTransform)restablecer.transform, 0f, yFijas + 34f, 200f, 30f);
    }

    // =====================================================================
    // AUDIO Y VIDEO
    // =====================================================================

    void ConstruirAudioVideo(RectTransform p)
    {
        RectTransform col = N("Columna", p);
        Bloque(col, 0f, 0.6f, 0f, 0f);

        RectTransform z = FilaAjuste(col, 0f, "Efectos de sonido", "Disparos, aciertos e interfaz");
        volumenSlider = CrearDeslizador(z, 0f, 1f);
        LeftMid((RectTransform)volumenSlider.transform, 0f, 260f, 24f);
        volumenSlider.onValueChanged.AddListener(v => { if (!refrescandoAjustes) { Configuracion.Volumen = v; RefrescarAjustes(); } });
        volumenValor = T(z, "", Estilo.Media, 17, Estilo.Texto);
        LeftMid(volumenValor.rectTransform, 288f, 100f, 40f);

        z = FilaAjuste(col, 80f, "Música", "\"80s Hidden Lab\" de Centurion_of_war (CC0)");
        musicaSlider = CrearDeslizador(z, 0f, 1f);
        LeftMid((RectTransform)musicaSlider.transform, 0f, 260f, 24f);
        musicaSlider.onValueChanged.AddListener(v => { if (!refrescandoAjustes) { Configuracion.VolumenMusica = v; RefrescarAjustes(); } });
        musicaValor = T(z, "", Estilo.Media, 17, Estilo.Texto);
        LeftMid(musicaValor.rectTransform, 288f, 100f, 40f);

        z = FilaAjuste(col, 160f, "Pantalla completa", "");
        pantallaInt = CrearInterruptor(z, () => Screen.fullScreen, v => Screen.fullScreen = v);
        LeftMid((RectTransform)pantallaInt.elemento.transform, 0f, 60f, 40f);

        z = FilaAjuste(col, 224f, "Límite de FPS", "Más FPS = el mouse responde más rápido");
        fpsSelector = CrearSegmentado(z, new[] { "60", "144", "240", "Sin límite" }, i => Configuracion.IndiceLimiteFps = i);
        LeftMid(fpsSelector.raiz, 0f, 360f, 38f);

        z = FilaAjuste(col, 304f, "Mostrar FPS", "Un contador pequeño abajo a la derecha");
        mostrarFpsInt = CrearInterruptor(z, () => Configuracion.MostrarFps, v => Configuracion.MostrarFps = v);
        LeftMid((RectTransform)mostrarFpsInt.elemento.transform, 0f, 60f, 40f);
    }

    // =====================================================================
    // DATOS
    // =====================================================================

    void ConstruirDatos(RectTransform p)
    {
        RectTransform col = N("Columna", p);
        Bloque(col, 0f, 0.7f, 0f, 0f);

        Text info = T(col, "Tu historial y tus récords se guardan solo en este computador.", Estilo.Regular, 17, Estilo.TextoSec);
        FilaH(info.rectTransform, 0f, 0f, 0f, 24f);
        Text ruta = T(col, "", Estilo.Regular, 14, Estilo.TextoTer);
        FilaH(ruta.rectTransform, 0f, 0f, 30f, 20f);
        ruta.text = "Carpeta: " + Application.persistentDataPath;

        RectTransform z = FilaAjuste(col, 84f, "Borrar historial", "Elimina todas las partidas guardadas (los gráficos quedan vacíos)");
        Elemento bh = BotonSecundario(z, "Borrar historial", null, 16);
        LeftMid((RectTransform)bh.transform, 0f, 340f, 40f);
        bh.textoHover = Estilo.Negativo;
        borrarHistTexto = (Text)bh.etiqueta;
        bh.alClic = () =>
        {
            if (!confirmarHist) { confirmarHist = true; borrarHistTexto.text = "¿Seguro? Clic otra vez"; return; }
            Historial.Borrar();
            confirmarHist = false;
            borrarHistTexto.text = "Historial borrado";
            RefrescarLateral();
        };

        z = FilaAjuste(col, 164f, "Borrar récords", "Pone en cero los mejores puntajes de todos los ejercicios");
        Elemento br = BotonSecundario(z, "Borrar récords", null, 16);
        LeftMid((RectTransform)br.transform, 0f, 340f, 40f);
        br.textoHover = Estilo.Negativo;
        borrarRecTexto = (Text)br.etiqueta;
        br.alClic = () =>
        {
            if (!confirmarRec) { confirmarRec = true; borrarRecTexto.text = "¿Seguro? Clic otra vez"; return; }
            Records.BorrarTodo(Juego.Modos);
            confirmarRec = false;
            borrarRecTexto.text = "Récords borrados";
        };
    }

    // =====================================================================
    // REFRESCAR Y CADA FRAME
    // =====================================================================

    // Pone en cada control el valor guardado actual
    void RefrescarAjustes()
    {
        refrescandoAjustes = true;

        float sens = Configuracion.Sensibilidad;
        sensSlider.value = sens;
        if (!sensCampo.isFocused) sensCampo.text = Estilo.Num(sens, "0.###");
        int dpi = Configuracion.Dpi;
        int iDpi = Array.IndexOf(dpisComunes, dpi);
        dpiSelector.Marcar(iDpi);
        if (!dpiCampo.isFocused) dpiCampo.text = dpi.ToString();
        fovSlider.value = Configuracion.CampoVision;
        float aspecto = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
        float horizontal = 2f * Mathf.Atan(Mathf.Tan(Configuracion.CampoVision * 0.5f * Mathf.Deg2Rad) * aspecto) * Mathf.Rad2Deg;
        fovValor.text = Mathf.RoundToInt(Configuracion.CampoVision) + "°  ·  " + Mathf.RoundToInt(horizontal) + "° horizontal";
        retrocesoInt.Marcar(Configuracion.Retroceso);
        convJuego.Marcar(juegoConversion);
        ActualizarConversion();
        for (int i = 0; i < Configuracion.JuegosConversion.Length; i++)
            equivalencias[i].text = Estilo.Num(Configuracion.EquivalenteEn(i), "0.###");
        equivalencias[Configuracion.JuegosConversion.Length].text = Estilo.Num(Configuracion.CmPor360, "0.0") + " cm";
        equivalencias[Configuracion.JuegosConversion.Length + 1].text = Estilo.Num(Configuracion.GradosPorCount, "0.0000") + "°";

        for (int i = 0; i < estilosMira.Count; i++) estilosMira[i].seleccionado = i == Configuracion.EstiloMira;
        for (int i = 0; i < coloresMira.Count; i++)
        {
            coloresMira[i].seleccionado = i == Configuracion.ColorMira;
            coloresMira[i].bordeNormal = i == Configuracion.ColorMira ? Estilo.Texto : Estilo.ConAlfa(Estilo.Texto, 0f);
        }
        tamanoSlider.value = Configuracion.TamanoMira;
        tamanoValor.text = Estilo.Num(Configuracion.TamanoMira, "0.0") + "×";
        grosorSlider.value = Configuracion.GrosorMira;
        grosorValor.text = Estilo.Num(Configuracion.GrosorMira, "0.#") + " px";
        separacionSlider.value = Configuracion.SeparacionMira;
        separacionValor.text = Mathf.RoundToInt(Configuracion.SeparacionMira) + " px";
        puntoInt.Marcar(Configuracion.PuntoMira);
        contornoInt.Marcar(Configuracion.ContornoMira);
        foreach (Mira m in mirasVista) m.Refrescar();
        AplicarMira();

        invertirInt.Marcar(Configuracion.InvertirY);
        for (int i = 0; i < textosTeclas.Count; i++)
        {
            bool esta = i == accionCapturando;
            textosTeclas[i].text = esta ? "Presiona una tecla…  (Esc cancela)" : Entrada.NombreTecla(Configuracion.Tecla((Configuracion.Accion)i));
            textosTeclas[i].color = esta ? Estilo.Acento : Estilo.Texto;
        }

        volumenSlider.value = Configuracion.Volumen;
        volumenValor.text = Mathf.RoundToInt(Configuracion.Volumen * 100f) + " %";
        musicaSlider.value = Configuracion.VolumenMusica;
        musicaValor.text = Mathf.RoundToInt(Configuracion.VolumenMusica * 100f) + " %";
        pantallaInt.Marcar(Screen.fullScreen);
        fpsSelector.Marcar(Configuracion.IndiceLimiteFps);
        mostrarFpsInt.Marcar(Configuracion.MostrarFps);

        if (!confirmarHist && borrarHistTexto.text.StartsWith("¿")) borrarHistTexto.text = "Borrar historial";
        if (!confirmarRec && borrarRecTexto.text.StartsWith("¿")) borrarRecTexto.text = "Borrar récords";

        refrescandoAjustes = false;
        Configuracion.Guardar();
    }

    // Se llama cada frame mientras Ajustes está abierto: espera la tecla nueva si se está cambiando una
    void ActualizarAjustes()
    {
        if (accionCapturando < 0) return;
        if (Entrada.Escape())
        {
            accionCapturando = -1;
            frameFinCaptura = Time.frameCount;
            RefrescarAjustes();
            return;
        }
        if (Entrada.TeclaApretada(out KeyCode tecla))
        {
            Configuracion.CambiarTecla((Configuracion.Accion)accionCapturando, tecla);
            accionCapturando = -1;
            frameFinCaptura = Time.frameCount;
            Sonidos.Confirmar();
            RefrescarAjustes();
        }
    }
}
