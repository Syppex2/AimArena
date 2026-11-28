using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ¿QUÉ ES ESTO?
// Toda la interfaz del juego (menús, botones, gráficos, HUD) se arma desde código en esta clase.
// No hay nada dibujado a mano en el editor de Unity: cada botón se crea con "new GameObject(...)".
//
// La clase es tan grande que está repartida en varios archivos (por eso dice "partial"):
//   Interfaz.cs          -> lo básico: capas, menú lateral, navegación y piezas reutilizables (botones, sliders...)
//   InterfazMenu.cs      -> pantallas Inicio y Entrenar (la biblioteca de ejercicios)
//   InterfazDatos.cs     -> pantallas Estadísticas, Historial, Récords y Perfil
//   InterfazAjustes.cs   -> pantalla Ajustes
//   InterfazPartida.cs   -> lo que se ve jugando: HUD, mira, pausa y resultados
//
// CÓMO SE UBICAN LAS COSAS EN PANTALLA
// Unity usa "RectTransform" para posicionar elementos de interfaz. Cada uno tiene "anclas" (anchors):
// puntos del padre a los que se pega. Si un panel se ancla a la izquierda y a la derecha, se estira solo
// cuando la pantalla es más ancha. Así la interfaz se adapta a cualquier resolución.
// Las funciones TL, FilaH, Llenar, etc. (al final) son atajos para no repetir esas 5 líneas cada vez.
public partial class Interfaz : MonoBehaviour
{
    public enum Seccion { Inicio, Entrenar, Estadisticas, Historial, Records, Perfil, Ajustes }

    Juego juego;
    RectTransform lienzo;

    // Las "capas" son grupos que se muestran u ocultan juntos
    GameObject capaMenu;       // Menú lateral + contenido de cada sección
    RectTransform contenido;   // Zona a la derecha del menú lateral, donde va cada sección

    readonly Dictionary<Seccion, RectTransform> secciones = new Dictionary<Seccion, RectTransform>();
    readonly Dictionary<Seccion, Action> refrescar = new Dictionary<Seccion, Action>();
    readonly Dictionary<Seccion, Elemento> botonesNav = new Dictionary<Seccion, Elemento>();
    Seccion seccionActual = Seccion.Inicio;

    GameObject navegacion, volverPartida;
    Text nombreLateral, detalleLateral, inicialLateral;
    bool ajustesDesdePausa;

    // Para las transiciones suaves: cada pantalla que aparece se va haciendo visible de a poco
    readonly Dictionary<CanvasGroup, float> apareciendo = new Dictionary<CanvasGroup, float>();

    // Juego pregunta esto para saber si Esc debe volver a la pausa
    public bool EnOpciones => ajustesDesdePausa && capaMenu != null && capaMenu.activeSelf;

    // =====================================================================
    // CONSTRUCCIÓN
    // =====================================================================

    public void Construir(Juego j)
    {
        juego = j;
        Estilo.Cargar();

        // El Canvas es la "hoja" donde se dibuja toda la interfaz.
        // CanvasScaler hace que la interfaz se diseñe para 1920x1080 y se agrande o achique según la pantalla.
        GameObject go = new GameObject("Interfaz", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler escalador = go.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        escalador.matchWidthOrHeight = 0.5f;   // Mitad por ancho y mitad por alto: se ve bien en 16:9, 16:10, 4:3 y ultrawide
        lienzo = (RectTransform)go.transform;

        // El EventSystem es el que detecta los clics del mouse sobre la interfaz
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        ConstruirHUD();
        ConstruirCapaMenu();
        ConstruirPausa();
        ConstruirResultados();
    }

    void ConstruirCapaMenu()
    {
        capaMenu = N("Menu", lienzo).gameObject;
        Estirar((RectTransform)capaMenu.transform);

        // Fondo casi opaco: deja adivinar la arena que gira detrás
        Image fondo = Img(capaMenu.transform, Estilo.ConAlfa(Estilo.Fondo, 0.94f), "Fondo");
        Estirar(fondo.rectTransform);

        ConstruirLateral();

        contenido = N("Contenido", capaMenu.transform);
        Llenar(contenido, 280f + 64f, 48f, 64f, 40f);

        CrearSeccion(Seccion.Inicio, ConstruirInicio);
        CrearSeccion(Seccion.Entrenar, ConstruirEntrenar);
        CrearSeccion(Seccion.Estadisticas, ConstruirEstadisticas);
        CrearSeccion(Seccion.Historial, ConstruirHistorial);
        CrearSeccion(Seccion.Records, ConstruirRecords);
        CrearSeccion(Seccion.Perfil, ConstruirPerfil);
        CrearSeccion(Seccion.Ajustes, ConstruirAjustes);
    }

    // Crea el contenedor vacío de una sección y llama a la función que la llena
    void CrearSeccion(Seccion s, Action<RectTransform> construir)
    {
        RectTransform rt = N(s.ToString(), contenido);
        Estirar(rt);
        rt.gameObject.AddComponent<CanvasGroup>();
        secciones[s] = rt;
        construir(rt);
        rt.gameObject.SetActive(false);
    }

    // ---------- Menú lateral ----------

    static readonly Seccion[] ordenNav = { Seccion.Inicio, Seccion.Entrenar, Seccion.Estadisticas, Seccion.Historial, Seccion.Records, Seccion.Perfil, Seccion.Ajustes };
    static readonly string[] nombresNav = { "Inicio", "Entrenar", "Estadísticas", "Historial", "Récords", "Perfil", "Ajustes" };
    static readonly Icono.Tipo[] iconosNav = { Icono.Tipo.Inicio, Icono.Tipo.Entrenar, Icono.Tipo.Estadisticas, Icono.Tipo.Historial, Icono.Tipo.Records, Icono.Tipo.Perfil, Icono.Tipo.Ajustes };

    void ConstruirLateral()
    {
        Image lateral = Img(capaMenu.transform, Estilo.Lateral, "Lateral");
        RectTransform rl = lateral.rectTransform;
        rl.anchorMin = new Vector2(0f, 0f);
        rl.anchorMax = new Vector2(0f, 1f);
        rl.pivot = new Vector2(0f, 0.5f);
        rl.sizeDelta = new Vector2(280f, 0f);
        rl.anchoredPosition = Vector2.zero;
        Image borde = Img(rl, Estilo.Linea, "Borde");
        borde.rectTransform.anchorMin = new Vector2(1f, 0f);
        borde.rectTransform.anchorMax = new Vector2(1f, 1f);
        borde.rectTransform.pivot = new Vector2(1f, 0.5f);
        borde.rectTransform.sizeDelta = new Vector2(1f, 0f);

        // Logo: una mira dibujada + el nombre del juego
        Icono logo = Ico(rl, Icono.Tipo.Mira, Estilo.Acento, 2.2f);
        TL(logo.rectTransform, 32f, 44f, 30f, 30f);
        Text nombre = T(rl, "AIM ARENA", Estilo.Condensada, 30, Estilo.Texto);
        TL(nombre.rectTransform, 74f, 40f, 190f, 38f);
        Text subtitulo = T(rl, "ENTRENADOR DE PUNTERÍA", Estilo.Media, 12, Estilo.TextoTer);
        TL(subtitulo.rectTransform, 75f, 74f, 190f, 18f);

        // Las opciones de navegación
        navegacion = N("Navegacion", rl).gameObject;
        Estirar((RectTransform)navegacion.transform);
        for (int i = 0; i < ordenNav.Length; i++)
        {
            Seccion s = ordenNav[i];
            Elemento e = ItemNav(navegacion.transform, nombresNav[i], iconosNav[i], 132f + i * 52f);
            e.sonido = false;   // IrA ya hace su propio sonido
            e.alClic = () => IrA(s);
            botonesNav[s] = e;
        }

        // Opción que solo aparece cuando entras a Ajustes desde la pausa
        volverPartida = N("VolverPartida", rl).gameObject;
        Estirar((RectTransform)volverPartida.transform);
        Elemento volver = ItemNav(volverPartida.transform, "Volver a la partida", Icono.Tipo.Volver, 132f);
        volver.alClic = MostrarPausa;
        volverPartida.SetActive(false);

        // Abajo: el jugador (lleva al perfil) y el botón Salir
        Elemento jugador = CrearElemento(navegacion.transform, "Jugador");
        jugador.fondoHover = Estilo.ConAlfa(Estilo.PanelAlto, 0.6f);
        RectTransform rj = (RectTransform)jugador.transform;
        rj.anchorMin = new Vector2(0f, 0f);
        rj.anchorMax = new Vector2(1f, 0f);
        rj.pivot = new Vector2(0.5f, 0f);
        rj.offsetMin = new Vector2(16f, 84f);
        rj.offsetMax = new Vector2(-16f, 148f);
        jugador.alClic = () => IrA(Seccion.Perfil);
        Disco avatar = N("Avatar", rj).gameObject.AddComponent<Disco>();
        avatar.color = Estilo.PanelAlto;
        avatar.raycastTarget = false;
        LeftMid(avatar.rectTransform, 12f, 40f, 40f);
        inicialLateral = T(avatar.rectTransform, "J", Estilo.Seminegrita, 18, Estilo.Acento, TextAnchor.MiddleCenter);
        nombreLateral = T(rj, "Jugador", Estilo.Media, 17, Estilo.Texto);
        Rango(nombreLateral.rectTransform, 0f, 1f, 12f, 22f, 64f, 8f);
        detalleLateral = T(rj, "", Estilo.Regular, 14, Estilo.TextoTer);
        Rango(detalleLateral.rectTransform, 0f, 1f, 34f, 20f, 64f, 8f);

        Elemento salir = ItemNav(rl, "Salir", Icono.Tipo.Salir, 0f);
        RectTransform rs = (RectTransform)salir.transform;
        rs.anchorMin = new Vector2(0f, 0f);
        rs.anchorMax = new Vector2(1f, 0f);
        rs.pivot = new Vector2(0.5f, 0f);
        rs.offsetMin = new Vector2(0f, 24f);
        rs.offsetMax = new Vector2(0f, 72f);
        salir.alClic = juego.Salir;
    }

    // Una opción del menú lateral: icono + texto + barrita a la izquierda cuando está seleccionada
    Elemento ItemNav(Transform padre, string texto, Icono.Tipo icono, float y)
    {
        Elemento e = CrearElemento(padre, texto);
        FilaH((RectTransform)e.transform, 0f, 0f, y, 48f);
        e.fondoNormal = Estilo.ConAlfa(Estilo.PanelAlto, 0f);
        e.fondoHover = Estilo.ConAlfa(Estilo.PanelAlto, 0.6f);
        e.fondoSeleccionado = Estilo.PanelAlto;
        e.fondoPresionado = Estilo.Panel;

        Image barra = Img(e.transform, Estilo.Acento, "Barra");
        barra.rectTransform.anchorMin = new Vector2(0f, 0f);
        barra.rectTransform.anchorMax = new Vector2(0f, 1f);
        barra.rectTransform.pivot = new Vector2(0f, 0.5f);
        barra.rectTransform.sizeDelta = new Vector2(3f, 0f);
        e.barra = barra;

        Icono ic = Ico(e.transform, icono, Estilo.TextoSec, 1.8f);
        LeftMid(ic.rectTransform, 32f, 20f, 20f);
        e.icono = ic;

        Text t = T(e.transform, texto, Estilo.Media, 19, Estilo.TextoSec);
        Rango(t.rectTransform, 0f, 1f, 0f, 48f, 68f, 12f);
        e.etiqueta = t;
        e.Aplicar(true);
        return e;
    }

    // =====================================================================
    // NAVEGACIÓN
    // =====================================================================

    public void IrA(Seccion s)
    {
        if (capaMenu.activeSelf && s != seccionActual) Sonidos.Navegar();
        seccionActual = s;
        foreach (var par in secciones) par.Value.gameObject.SetActive(par.Key == s);
        foreach (var par in botonesNav) par.Value.seleccionado = par.Key == s;
        if (refrescar.TryGetValue(s, out Action accion)) accion();
        Aparecer(secciones[s]);
        RefrescarLateral();
        EventSystem.current?.SetSelectedGameObject(null);
    }

    void RefrescarLateral()
    {
        string nombre = Historial.Nombre;
        nombreLateral.text = nombre;
        inicialLateral.text = nombre.Length > 0 ? nombre.Substring(0, 1).ToUpper() : "J";
        int n = Historial.Cantidad;
        detalleLateral.text = n == 1 ? "1 partida jugada" : n + " partidas jugadas";
    }

    // Muestra solo las capas que corresponden y oculta las demás
    void Capas(bool menu, bool hudVisible, bool pausaVisible, bool resultadosVisible)
    {
        capaMenu.SetActive(menu);
        hud.SetActive(hudVisible);
        pausa.SetActive(pausaVisible);
        resultados.SetActive(resultadosVisible);
    }

    // Lo llama Juego al volver al menú
    public void MostrarMenu() => MostrarMenu(Seccion.Inicio);

    public void MostrarMenu(Seccion s)
    {
        ajustesDesdePausa = false;
        navegacion.SetActive(true);
        volverPartida.SetActive(false);
        Capas(true, false, false, false);
        Musica.Menu();
        IrA(s);
    }

    void AbrirAjustesDesdePausa()
    {
        ajustesDesdePausa = true;
        navegacion.SetActive(false);
        volverPartida.SetActive(true);
        Capas(true, false, false, false);
        IrA(Seccion.Ajustes);
    }

    void IrABiblioteca()
    {
        juego.SalirAlMenu();
        MostrarMenu(Seccion.Entrenar);
    }

    // =====================================================================
    // CADA FRAME
    // =====================================================================

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        // Transiciones: cada pantalla nueva pasa de transparente a visible en 0,16 segundos
        if (apareciendo.Count > 0)
        {
            List<CanvasGroup> claves = new List<CanvasGroup>(apareciendo.Keys);
            foreach (CanvasGroup g in claves)
            {
                if (g == null) { apareciendo.Remove(g); continue; }
                float t = apareciendo[g] + dt;
                apareciendo[g] = t;
                float k = Mathf.Clamp01(t / 0.16f);
                g.alpha = 1f - (1f - k) * (1f - k);   // Empieza rápido y frena al final
                if (k >= 1f) apareciendo.Remove(g);
            }
        }

        if (capaMenu.activeSelf) ActualizarMenu();
        if (hud.activeSelf) ActualizarHUD(dt);
        if (resultados.activeSelf) ActualizarResultados(dt);
    }

    void ActualizarMenu()
    {
        if (seccionActual == Seccion.Ajustes) ActualizarAjustes();
        if (CapturandoTecla) return;

        if (juego.estado == Juego.Estado.Menu)
        {
            if (Entrada.Escape() && seccionActual != Seccion.Inicio) { Sonidos.Volver(); IrA(Seccion.Inicio); }
            if (Entrada.Confirmar() && seccionActual == Seccion.Entrenar) ComenzarSeleccionado();
        }
    }

    void Aparecer(Component c)
    {
        CanvasGroup g = c.GetComponent<CanvasGroup>();
        if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
        g.alpha = 0f;
        apareciendo[g] = 0f;
    }

    // =====================================================================
    // PIEZAS REUTILIZABLES
    // =====================================================================

    // Crea un objeto de interfaz vacío dentro de "padre".
    // Le ponemos CanvasRenderer desde el principio: es el componente que Unity necesita para dibujar
    // cualquier cosa de la interfaz. Así nuestros dibujos propios (iconos, gráficos) nunca lo echan de menos.
    static RectTransform N(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    // Un rectángulo de color
    static Image Img(Transform padre, Color color, string nombre = "Imagen")
    {
        Image img = N(nombre, padre).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Un texto que ocupa todo su padre (después se reubica con TL, FilaH, etc.)
    // "ajustar" = true hace que el texto largo baje a la siguiente línea en vez de salirse.
    static Text T(Transform padre, string texto, Font fuente, int tam, Color color, TextAnchor alineacion = TextAnchor.MiddleLeft, bool ajustar = false)
    {
        RectTransform rt = N("Texto", padre);
        Estirar(rt);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = fuente;
        t.text = texto;
        t.fontSize = tam;
        t.color = color;
        t.alignment = alineacion;
        t.lineSpacing = 1.1f;
        t.horizontalOverflow = ajustar ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Icono Ico(Transform padre, Icono.Tipo tipo, Color color, float trazo = 2f)
    {
        Icono ic = N("Icono", padre).gameObject.AddComponent<Icono>();
        ic.tipo = tipo;
        ic.color = color;
        ic.trazo = trazo;
        ic.raycastTarget = false;
        return ic;
    }

    // Línea divisoria de 1 píxel
    static Image Divisor(Transform padre, float y, float izquierda = 0f, float derecha = 0f)
    {
        Image d = Img(padre, Estilo.Linea, "Divisor");
        FilaH(d.rectTransform, izquierda, derecha, y, 1f);
        return d;
    }

    // Un Elemento "vacío" (fondo transparente que recibe clics). Los botones se arman encima.
    static Elemento CrearElemento(Transform padre, string nombre)
    {
        Image fondo = Img(padre, Color.clear, nombre);
        fondo.raycastTarget = true;
        Elemento e = fondo.gameObject.AddComponent<Elemento>();
        e.fondo = fondo;
        return e;
    }

    // Botón principal: fondo de color acento. Se usa para la acción más importante de cada pantalla.
    static Elemento BotonPrimario(Transform padre, string texto, Action accion, int tam = 19)
    {
        Elemento e = CrearElemento(padre, texto);
        e.fondoNormal = Estilo.Acento;
        e.fondoHover = Color.Lerp(Estilo.Acento, Color.white, 0.2f);
        e.fondoSeleccionado = Estilo.Acento;
        e.fondoPresionado = Color.Lerp(Estilo.Acento, Color.black, 0.15f);
        e.textoNormal = e.textoHover = e.textoSeleccionado = Estilo.SobreAcento;
        e.textoDeshabilitado = Estilo.ConAlfa(Estilo.SobreAcento, 0.5f);
        e.sonidoConfirmar = true;
        Text t = T(e.transform, texto.ToUpper(), Estilo.Seminegrita, tam, Estilo.SobreAcento, TextAnchor.MiddleCenter);
        e.etiqueta = t;
        e.alClic = accion;
        e.Aplicar(true);
        return e;
    }

    // Botón secundario: solo un contorno fino
    static Elemento BotonSecundario(Transform padre, string texto, Action accion, int tam = 17)
    {
        Elemento e = CrearElemento(padre, texto);
        e.fondoNormal = Estilo.ConAlfa(Estilo.PanelAlto, 0f);
        e.fondoHover = Estilo.PanelAlto;
        e.fondoSeleccionado = Estilo.PanelAlto;
        e.fondoPresionado = Estilo.Panel;
        e.textoNormal = Estilo.Texto;
        e.textoHover = Estilo.Texto;
        Marco m = N("Borde", e.transform).gameObject.AddComponent<Marco>();
        Estirar(m.rectTransform);
        m.raycastTarget = false;
        e.borde = m;
        Text t = T(e.transform, texto, Estilo.Media, tam, Estilo.Texto, TextAnchor.MiddleCenter);
        e.etiqueta = t;
        e.alClic = accion;
        e.Aplicar(true);
        return e;
    }

    // Botón de solo texto, para acciones menores ("Ver todo", "Borrar"...)
    static Elemento BotonTexto(Transform padre, string texto, Action accion, int tam = 16, TextAnchor alineacion = TextAnchor.MiddleLeft)
    {
        Elemento e = CrearElemento(padre, texto);
        e.fondoNormal = e.fondoHover = e.fondoSeleccionado = e.fondoPresionado = Color.clear;
        e.textoNormal = Estilo.TextoSec;
        e.textoHover = Estilo.Acento;
        Text t = T(e.transform, texto, Estilo.Media, tam, Estilo.TextoSec, alineacion);
        e.etiqueta = t;
        e.alClic = accion;
        e.Aplicar(true);
        return e;
    }

    // Encabezado de cada sección: título y una línea de explicación
    static Text Encabezado(Transform padre, string titulo, string subtitulo)
    {
        Text t = T(padre, titulo, Estilo.Seminegrita, 34, Estilo.Texto);
        FilaH(t.rectTransform, 0f, 0f, 0f, 42f);
        Text s = T(padre, subtitulo, Estilo.Regular, 17, Estilo.TextoSec);
        FilaH(s.rectTransform, 0f, 0f, 44f, 24f);
        return s;
    }

    // Etiqueta pequeña en mayúsculas para nombrar un bloque ("ACTIVIDAD", "PARTIDAS RECIENTES"...)
    static Text Rotulo(Transform padre, string texto) =>
        T(padre, texto.ToUpper(), Estilo.Seminegrita, 13, Estilo.TextoTer);

    // ---------- Selector de opciones (por ejemplo Fácil | Normal | Difícil) ----------

    public class Segmentado
    {
        public readonly List<Elemento> opciones = new List<Elemento>();
        public RectTransform raiz;

        public void Marcar(int indice)
        {
            for (int i = 0; i < opciones.Count; i++) opciones[i].seleccionado = i == indice;
        }

        public void Habilitar(bool si)
        {
            foreach (Elemento e in opciones) e.deshabilitado = !si;
        }
    }

    // estiloPestana = true: solo texto con una línea debajo (pestañas). false: cajitas pegadas con borde.
    static Segmentado CrearSegmentado(Transform padre, string[] textos, Action<int> alElegir, bool estiloPestana = false, int tam = 16)
    {
        Segmentado s = new Segmentado { raiz = N("Selector", padre) };
        if (!estiloPestana)
        {
            Marco borde = N("Borde", s.raiz).gameObject.AddComponent<Marco>();
            Estirar(borde.rectTransform);
            borde.color = Estilo.LineaFuerte;
            borde.raycastTarget = false;
        }
        for (int i = 0; i < textos.Length; i++)
        {
            int indice = i;   // Copia del número: si usáramos "i" directo, todos los botones verían el último valor
            Elemento e = CrearElemento(s.raiz, textos[i]);
            RectTransform rt = (RectTransform)e.transform;
            rt.anchorMin = new Vector2(i / (float)textos.Length, 0f);
            rt.anchorMax = new Vector2((i + 1) / (float)textos.Length, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            if (estiloPestana)
            {
                e.fondoNormal = e.fondoHover = e.fondoSeleccionado = e.fondoPresionado = Color.clear;
            }
            else
            {
                e.fondoNormal = Estilo.ConAlfa(Estilo.PanelAlto, 0f);
                e.fondoHover = Estilo.ConAlfa(Estilo.PanelAlto, 0.6f);
                e.fondoSeleccionado = Estilo.PanelAlto;
                if (i > 0)
                {
                    Image sep = Img(rt, Estilo.LineaFuerte, "Separador");
                    sep.rectTransform.anchorMin = new Vector2(0f, 0f);
                    sep.rectTransform.anchorMax = new Vector2(0f, 1f);
                    sep.rectTransform.sizeDelta = new Vector2(1f, 0f);
                }
            }
            Image barra = Img(rt, Estilo.Acento, "Barra");
            barra.rectTransform.anchorMin = new Vector2(0f, 0f);
            barra.rectTransform.anchorMax = new Vector2(1f, 0f);
            barra.rectTransform.pivot = new Vector2(0.5f, 0f);
            barra.rectTransform.sizeDelta = new Vector2(estiloPestana ? -16f : -2f, 2f);
            e.barra = barra;
            Text t = T(rt, textos[i], Estilo.Media, tam, Estilo.TextoSec, TextAnchor.MiddleCenter);
            e.etiqueta = t;
            e.alClic = () => { s.Marcar(indice); alElegir(indice); };
            e.Aplicar(true);
            s.opciones.Add(e);
        }
        return s;
    }

    // ---------- Interruptor (sí / no) ----------

    public class Interruptor
    {
        public Elemento elemento;
        public Image pista;
        public RectTransform perilla;

        public void Marcar(bool encendido)
        {
            pista.color = encendido ? Estilo.Acento : Estilo.LineaFuerte;
            perilla.anchoredPosition = new Vector2(encendido ? 13f : -13f, 0f);
        }
    }

    static Interruptor CrearInterruptor(Transform padre, Func<bool> leer, Action<bool> escribir)
    {
        Interruptor it = new Interruptor();
        Elemento e = CrearElemento(padre, "Interruptor");
        e.fondoNormal = e.fondoHover = e.fondoSeleccionado = e.fondoPresionado = Color.clear;
        it.elemento = e;
        it.pista = Img(e.transform, Estilo.LineaFuerte, "Pista");
        LeftMid(it.pista.rectTransform, 0f, 52f, 26f);
        Image perilla = Img(it.pista.transform, Estilo.Texto, "Perilla");
        perilla.rectTransform.anchorMin = perilla.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        perilla.rectTransform.sizeDelta = new Vector2(18f, 18f);
        it.perilla = perilla.rectTransform;
        e.alClic = () => { bool nuevo = !leer(); escribir(nuevo); it.Marcar(nuevo); };
        it.Marcar(leer());
        return it;
    }

    // ---------- Deslizador (slider) ----------

    static Slider CrearDeslizador(Transform padre, float min, float max)
    {
        RectTransform raiz = N("Deslizador", padre);
        Image pista = Img(raiz, Estilo.LineaFuerte, "Pista");
        pista.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        pista.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        pista.rectTransform.sizeDelta = new Vector2(0f, 4f);

        RectTransform zonaRelleno = N("ZonaRelleno", raiz);
        zonaRelleno.anchorMin = new Vector2(0f, 0.5f);
        zonaRelleno.anchorMax = new Vector2(1f, 0.5f);
        zonaRelleno.sizeDelta = new Vector2(0f, 4f);
        Image relleno = Img(zonaRelleno, Estilo.Acento, "Relleno");
        relleno.rectTransform.sizeDelta = Vector2.zero;

        RectTransform zonaManija = N("ZonaManija", raiz);
        Estirar(zonaManija);
        zonaManija.offsetMin = new Vector2(7f, 0f);
        zonaManija.offsetMax = new Vector2(-7f, 0f);
        Image manija = Img(zonaManija, Estilo.Texto, "Manija");
        manija.rectTransform.sizeDelta = new Vector2(14f, -12f);
        manija.raycastTarget = true;

        // Para que el clic funcione en todo el ancho, toda la zona recibe clics (con un color invisible)
        Image zonaClic = raiz.gameObject.AddComponent<Image>();
        zonaClic.color = Color.clear;

        Slider s = raiz.gameObject.AddComponent<Slider>();
        s.fillRect = relleno.rectTransform;
        s.handleRect = manija.rectTransform;
        s.targetGraphic = manija;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = min;
        s.maxValue = max;
        s.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock cb = s.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = Estilo.Acento;
        cb.pressedColor = Estilo.Acento;
        cb.selectedColor = Color.white;
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        s.colors = cb;
        return s;
    }

    // ---------- Lista con barra de desplazamiento ----------

    // Devuelve el "contenido" donde se agregan las filas; su altura total se fija con AlturaLista()
    static RectTransform CrearLista(Transform padre, out ScrollRect scroll, out RectTransform vista)
    {
        vista = N("Lista", padre);
        Image fondoClic = vista.gameObject.AddComponent<Image>();
        fondoClic.color = Color.clear;                 // Invisible, pero hace que la rueda del mouse funcione en toda la lista
        vista.gameObject.AddComponent<RectMask2D>();   // Recorta lo que se sale de la lista

        RectTransform contenidoLista = N("ContenidoLista", vista);
        contenidoLista.anchorMin = new Vector2(0f, 1f);
        contenidoLista.anchorMax = new Vector2(1f, 1f);
        contenidoLista.pivot = new Vector2(0.5f, 1f);
        contenidoLista.sizeDelta = new Vector2(-16f, 0f);
        contenidoLista.anchoredPosition = new Vector2(-8f, 0f);

        // Barra de desplazamiento fina a la derecha
        RectTransform barra = N("Barra", vista);
        barra.anchorMin = new Vector2(1f, 0f);
        barra.anchorMax = new Vector2(1f, 1f);
        barra.pivot = new Vector2(1f, 0.5f);
        barra.sizeDelta = new Vector2(4f, 0f);
        Image fondoBarra = barra.gameObject.AddComponent<Image>();
        fondoBarra.color = Estilo.Linea;
        RectTransform zona = N("Zona", barra);
        Estirar(zona);
        Image manija = Img(zona, Estilo.TextoTer, "Manija");
        manija.raycastTarget = true;
        manija.rectTransform.sizeDelta = Vector2.zero;
        Scrollbar sb = barra.gameObject.AddComponent<Scrollbar>();
        sb.handleRect = manija.rectTransform;
        sb.targetGraphic = manija;
        sb.direction = Scrollbar.Direction.BottomToTop;
        sb.navigation = new Navigation { mode = Navigation.Mode.None };

        scroll = vista.gameObject.AddComponent<ScrollRect>();
        scroll.content = contenidoLista;
        scroll.viewport = vista;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        scroll.verticalScrollbar = sb;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return contenidoLista;
    }

    static void AlturaLista(RectTransform contenidoLista, float alto)
    {
        contenidoLista.sizeDelta = new Vector2(contenidoLista.sizeDelta.x, alto);
        contenidoLista.anchoredPosition = new Vector2(contenidoLista.anchoredPosition.x, 0f);
    }

    // ---------- Atajos de posición ----------
    // (x, y) se miden desde la esquina superior izquierda del padre: x hacia la derecha, y hacia abajo.

    // Pegado arriba a la izquierda, con ancho y alto fijos
    static void TL(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    // Pegado arriba a la derecha
    static void TR(RectTransform rt, float derecha, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-derecha, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    // Pegado abajo a la izquierda
    static void BL(RectTransform rt, float x, float abajo, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(x, abajo);
        rt.sizeDelta = new Vector2(w, h);
    }

    // Pegado abajo a la derecha
    static void BR(RectTransform rt, float derecha, float abajo, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-derecha, abajo);
        rt.sizeDelta = new Vector2(w, h);
    }

    // Una franja horizontal que se estira de izquierda a derecha, a cierta altura desde arriba
    static void FilaH(RectTransform rt, float izquierda, float derecha, float y, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(izquierda, -y - h);
        rt.offsetMax = new Vector2(-derecha, -y);
    }

    // Una franja que ocupa solo una parte del ancho: desde x0 hasta x1 (fracciones: 0 = borde izquierdo, 1 = borde derecho)
    static void Rango(RectTransform rt, float x0, float x1, float y, float h, float margenIzq = 0f, float margenDer = 0f)
    {
        rt.anchorMin = new Vector2(x0, 1f);
        rt.anchorMax = new Vector2(x1, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(margenIzq, -y - h);
        rt.offsetMax = new Vector2(-margenDer, -y);
    }

    // Ocupa todo el padre dejando márgenes
    static void Llenar(RectTransform rt, float izquierda, float arriba, float derecha, float abajo)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(izquierda, abajo);
        rt.offsetMax = new Vector2(-derecha, -arriba);
    }

    // Una columna: de x0 a x1 (fracciones), dejando "arriba" y "abajo" píxeles libres
    static void Bloque(RectTransform rt, float x0, float x1, float arriba, float abajo, float margenIzq = 0f, float margenDer = 0f)
    {
        rt.anchorMin = new Vector2(x0, 0f);
        rt.anchorMax = new Vector2(x1, 1f);
        rt.offsetMin = new Vector2(margenIzq, abajo);
        rt.offsetMax = new Vector2(-margenDer, -arriba);
    }

    // Centrado verticalmente, a cierta distancia del borde izquierdo
    static void LeftMid(RectTransform rt, float x, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(w, h);
    }

    // Centrado verticalmente, a cierta distancia del borde derecho
    static void RightMid(RectTransform rt, float derecha, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-derecha, 0f);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void Centro(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Busca la información de un modo por su identificador ("gridshot" -> Gridshot)
    static InfoModo Info(string id)
    {
        foreach (InfoModo m in Juego.Modos) if (m.id == id) return m;
        return null;
    }

    static string NombreModo(string id)
    {
        InfoModo m = Info(id);
        return m != null ? m.nombre : id;
    }
}
