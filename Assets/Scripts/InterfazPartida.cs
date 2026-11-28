using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Lo que se ve durante una partida (HUD y mira), el menú de pausa y la pantalla de resultados.
// El HUD es chico y está pegado a los bordes, para no tapar la zona donde aparecen los objetivos.
public partial class Interfaz
{
    // =====================================================================
    // HUD
    // =====================================================================

    GameObject hud;
    Mira mira;
    Text hudTiempo, hudModo, hudEstado, hudPuntaje, hudDetalle, hudAyuda, hudFps, hudMensaje, hudPopup;
    Image hudBarra, hudBarraFondo, destello;
    RectTransform hitmarker;
    readonly List<Image> partesHitmarker = new List<Image>();
    readonly List<Image> pipsVidas = new List<Image>();
    GameObject radar;
    readonly List<RectTransform> puntosRadar = new List<RectTransform>();

    float tiempoMensaje, duracionMensaje, tiempoPopup, tiempoHitmarker, tiempoDestello, tiempoJugando, fpsSuavizado = 60f;
    bool pulsoMensaje;
    Color colorMensaje, colorPopup, colorDestello;

    void ConstruirHUD()
    {
        hud = N("HUD", lienzo).gameObject;
        Estirar((RectTransform)hud.transform);
        Transform h = hud.transform;

        destello = Img(h, Color.clear, "Destello");
        Estirar(destello.rectTransform);

        mira = N("Mira", h).gameObject.AddComponent<Mira>();
        Centro(mira.rectTransform, 0f, 0f, 200f, 200f);
        mira.raycastTarget = false;

        // Hitmarker: cuatro rayitas en diagonal que aparecen un instante al acertar
        hitmarker = N("Hitmarker", h);
        Centro(hitmarker, 0f, 0f, 60f, 60f);
        for (int i = 0; i < 4; i++)
        {
            Image raya = Img(hitmarker, new Color(1f, 1f, 1f, 0f), "Raya");
            float angulo = 45f + 90f * i;
            Vector2 dir = Quaternion.Euler(0f, 0f, angulo) * Vector2.right;
            Centro(raya.rectTransform, dir.x * 16f, dir.y * 16f, 10f, 2f);
            raya.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angulo);
            partesHitmarker.Add(raya);
        }

        // Arriba al centro: tiempo y una barra fina que se va vaciando
        hudTiempo = T(h, "0:00", Estilo.Condensada, 38, Estilo.Texto, TextAnchor.MiddleCenter);
        Sombra(hudTiempo);
        hudTiempo.rectTransform.anchorMin = hudTiempo.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        hudTiempo.rectTransform.pivot = new Vector2(0.5f, 1f);
        hudTiempo.rectTransform.sizeDelta = new Vector2(200f, 44f);
        hudTiempo.rectTransform.anchoredPosition = new Vector2(0f, -22f);
        hudBarraFondo = Img(h, Estilo.ConAlfa(Color.white, 0.18f), "BarraFondo");
        hudBarraFondo.rectTransform.anchorMin = hudBarraFondo.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        hudBarraFondo.rectTransform.pivot = new Vector2(0.5f, 1f);
        hudBarraFondo.rectTransform.sizeDelta = new Vector2(160f, 2f);
        hudBarraFondo.rectTransform.anchoredPosition = new Vector2(0f, -70f);
        hudBarra = Img(hudBarraFondo.transform, Estilo.Acento, "Barra");
        hudBarra.rectTransform.anchorMin = Vector2.zero;
        hudBarra.rectTransform.anchorMax = Vector2.one;
        hudBarra.rectTransform.offsetMin = Vector2.zero;
        hudBarra.rectTransform.offsetMax = Vector2.zero;

        // Arriba a la izquierda: modo, dificultad y vidas
        hudModo = T(h, "", Estilo.Seminegrita, 18, Estilo.Texto);
        Sombra(hudModo);
        TL(hudModo.rectTransform, 36f, 26f, 500f, 24f);
        hudEstado = T(h, "", Estilo.Regular, 15, Estilo.TextoSec);
        Sombra(hudEstado);
        TL(hudEstado.rectTransform, 36f, 50f, 500f, 20f);
        for (int i = 0; i < 3; i++)
        {
            Image pip = Img(h, Estilo.Acento, "Vida");
            TL(pip.rectTransform, 36f + i * 16f, 78f, 10f, 10f);
            pipsVidas.Add(pip);
        }

        // Arriba a la derecha: puntaje, precisión y racha
        hudPuntaje = T(h, "0", Estilo.Condensada, 38, Estilo.Texto, TextAnchor.MiddleRight);
        Sombra(hudPuntaje);
        TR(hudPuntaje.rectTransform, 36f, 20f, 400f, 44f);
        hudDetalle = T(h, "", Estilo.Regular, 15, Estilo.TextoSec, TextAnchor.MiddleRight);
        Sombra(hudDetalle);
        TR(hudDetalle.rectTransform, 36f, 64f, 400f, 20f);

        hudAyuda = T(h, "Esc  pausa      R  reiniciar", Estilo.Regular, 14, Estilo.ConAlfa(Estilo.Texto, 0.4f));
        BL(hudAyuda.rectTransform, 36f, 26f, 400f, 20f);
        hudFps = T(h, "", Estilo.Regular, 14, Estilo.ConAlfa(Estilo.Texto, 0.5f), TextAnchor.MiddleRight);
        BR(hudFps.rectTransform, 36f, 26f, 200f, 20f);

        hudMensaje = T(h, "", Estilo.Condensada, 110, Estilo.Texto, TextAnchor.MiddleCenter);
        Sombra(hudMensaje);
        Centro(hudMensaje.rectTransform, 0f, 150f, 1400f, 130f);
        hudPopup = T(h, "", Estilo.Media, 20, Estilo.Texto, TextAnchor.MiddleCenter);
        Sombra(hudPopup);
        Centro(hudPopup.rectTransform, 0f, -44f, 300f, 30f);

        // Radar para el modo 360°: un anillo con tu dirección hacia arriba
        RectTransform rr = N("Radar", h);
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0f);
        rr.pivot = new Vector2(0.5f, 0f);
        rr.sizeDelta = new Vector2(150f, 150f);
        rr.anchoredPosition = new Vector2(0f, 40f);
        radar = rr.gameObject;
        Disco fondoRadar = N("Fondo", rr).gameObject.AddComponent<Disco>();
        Estirar(fondoRadar.rectTransform);
        fondoRadar.color = new Color(0f, 0f, 0f, 0.35f);
        fondoRadar.raycastTarget = false;
        Icono anillo = Ico(rr, Icono.Tipo.Anillo, Estilo.ConAlfa(Estilo.Texto, 0.35f), 1.5f);
        Estirar(anillo.rectTransform);
        Image frente = Img(rr, Estilo.ConAlfa(Estilo.Texto, 0.5f), "Frente");
        Centro(frente.rectTransform, 0f, 40f, 1.5f, 50f);
        Image centro = Img(rr, Estilo.Texto, "Centro");
        Centro(centro.rectTransform, 0f, 0f, 6f, 6f);
        for (int i = 0; i < 6; i++)
        {
            Disco p = N("Punto", rr).gameObject.AddComponent<Disco>();
            p.color = Estilo.Acento;
            p.raycastTarget = false;
            Centro(p.rectTransform, 0f, 0f, 12f, 12f);
            puntosRadar.Add(p.rectTransform);
        }
    }

    // Sombra suave detrás del texto, para leerlo sobre el piso claro de la arena
    static void Sombra(Text t)
    {
        Shadow s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.55f);
        s.effectDistance = new Vector2(1.5f, -1.5f);
    }

    public void MostrarHUD()
    {
        Capas(false, true, false, false);
        tiempoJugando = 0f;
        AplicarMira();
    }

    void AplicarMira()
    {
        if (mira != null) mira.Refrescar();
    }

    void ActualizarHUD(float dt)
    {
        ModoBase m = juego.modo;
        if (m != null)
        {
            float t = m.PorTiempo ? Mathf.Max(0f, m.tiempoRestante) : m.tiempoJugado;
            int seg = m.PorTiempo ? Mathf.CeilToInt(t) : Mathf.FloorToInt(t);
            hudTiempo.text = (seg / 60) + ":" + (seg % 60).ToString("00");
            bool urgente = m.PorTiempo && seg <= 5 && juego.estado == Juego.Estado.Jugando;
            hudTiempo.color = urgente ? Estilo.Negativo : Estilo.Texto;
            hudBarraFondo.gameObject.SetActive(m.PorTiempo);
            float total = Mathf.Max(1f, m.tiempoRestante + m.tiempoJugado);
            hudBarra.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(m.tiempoRestante / total), 1f);
            hudBarra.color = urgente ? Estilo.Negativo : Estilo.Acento;

            hudModo.text = m.info.nombre;
            hudEstado.text = Configuracion.NombresDificultad[m.dificultad] + (m.estado != "" ? "   ·   " + m.estado : "");
            for (int i = 0; i < pipsVidas.Count; i++)
            {
                pipsVidas[i].gameObject.SetActive(m.vidas >= 0 && i < m.vidasMaximas);
                pipsVidas[i].color = i < m.vidas ? Estilo.Acento : Estilo.ConAlfa(Estilo.Texto, 0.2f);
            }

            hudPuntaje.text = Estilo.Num(m.puntaje);
            hudDetalle.text = "Precisión " + Mathf.RoundToInt(m.Precision * 100f) + " %" + (m.Mantener ? "" : "      Racha " + m.racha);

            radar.SetActive(m.MostrarRadar);
            if (m.MostrarRadar) ActualizarRadar(m);
        }

        // La ayuda de teclas se desvanece después de unos segundos jugando
        if (juego.estado == Juego.Estado.Jugando) tiempoJugando += dt;
        hudAyuda.color = Estilo.ConAlfa(Estilo.Texto, 0.4f * Mathf.Clamp01(1f - (tiempoJugando - 5f) / 1.5f));

        // FPS suavizados para que el número no salte tanto
        hudFps.gameObject.SetActive(Configuracion.MostrarFps);
        if (Configuracion.MostrarFps && dt > 0f)
        {
            fpsSuavizado = Mathf.Lerp(fpsSuavizado, 1f / dt, 0.05f);
            hudFps.text = Mathf.RoundToInt(fpsSuavizado) + " FPS";
        }

        // Mensaje central (cuenta regresiva y avisos)
        if (duracionMensaje > 0f)
        {
            tiempoMensaje += dt;
            float resto = duracionMensaje - tiempoMensaje;
            Color c = colorMensaje;
            c.a *= Mathf.Clamp01(resto / 0.2f);
            hudMensaje.color = c;
            float escala = pulsoMensaje ? Mathf.Lerp(1.35f, 1f, Mathf.Clamp01(tiempoMensaje / 0.15f)) : 1f;
            hudMensaje.rectTransform.localScale = Vector3.one * escala;
            if (resto <= 0f) hudMensaje.text = "";
        }

        if (tiempoPopup > 0f)
        {
            tiempoPopup -= dt;
            Color c = colorPopup;
            c.a = Mathf.Clamp01(tiempoPopup / 0.3f);
            hudPopup.color = c;
            hudPopup.rectTransform.anchoredPosition = new Vector2(0f, -44f - (0.5f - tiempoPopup) * 24f);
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

    // Ubica los puntos del radar según hacia dónde está cada objetivo respecto a donde miras
    void ActualizarRadar(ModoBase m)
    {
        Transform jugador = juego.jugador.transform;
        for (int i = 0; i < puntosRadar.Count; i++)
        {
            bool visible = i < m.objetivos.Count && m.objetivos[i] != null;
            puntosRadar[i].gameObject.SetActive(visible);
            if (!visible) continue;
            Vector3 local = jugador.InverseTransformPoint(m.objetivos[i].transform.position);
            puntosRadar[i].anchoredPosition = new Vector2(local.x, local.z).normalized * 58f;
        }
    }

    // ---------- Avisos que usan los modos ----------

    public void MensajeCentro(string texto, float duracion, Color color, bool pulso = false)
    {
        hudMensaje.text = texto;
        hudMensaje.fontSize = pulso ? 110 : 46;
        colorMensaje = color;
        hudMensaje.color = color;
        tiempoMensaje = 0f;
        duracionMensaje = duracion < 0f ? float.MaxValue : duracion;
        pulsoMensaje = pulso;
        hudMensaje.rectTransform.localScale = Vector3.one;
    }

    public void OcultarMensaje()
    {
        if (hudMensaje == null) return;
        hudMensaje.text = "";
        duracionMensaje = 0f;
    }

    public void Popup(string texto, Color color)
    {
        hudPopup.text = texto;
        colorPopup = color;
        tiempoPopup = 0.5f;
    }

    public void Hitmarker(bool cabeza)
    {
        tiempoHitmarker = 0.18f;
        Color c = cabeza ? Estilo.Acento : Color.white;
        foreach (Image i in partesHitmarker) i.color = c;
        hitmarker.localScale = Vector3.one * (cabeza ? 1.3f : 1f);
    }

    public void Destello(Color color)
    {
        colorDestello = color;
        tiempoDestello = 0.35f;
    }

    // =====================================================================
    // PAUSA
    // =====================================================================

    GameObject pausa;
    Text pausaModo, pausaInfo;

    void ConstruirPausa()
    {
        pausa = N("Pausa", lienzo).gameObject;
        Estirar((RectTransform)pausa.transform);
        pausa.AddComponent<CanvasGroup>();
        Image velo = Img(pausa.transform, Estilo.ConAlfa(Estilo.Fondo, 0.72f), "Velo");
        Estirar(velo.rectTransform);

        // Panel a la izquierda, con el mismo estilo que el menú lateral
        Image panel = Img(pausa.transform, Estilo.ConAlfa(Estilo.Lateral, 0.98f), "Panel");
        RectTransform rp = panel.rectTransform;
        rp.anchorMin = new Vector2(0f, 0f);
        rp.anchorMax = new Vector2(0f, 1f);
        rp.pivot = new Vector2(0f, 0.5f);
        rp.sizeDelta = new Vector2(420f, 0f);
        Image borde = Img(rp, Estilo.Linea, "Borde");
        borde.rectTransform.anchorMin = new Vector2(1f, 0f);
        borde.rectTransform.anchorMax = new Vector2(1f, 1f);
        borde.rectTransform.pivot = new Vector2(1f, 0.5f);
        borde.rectTransform.sizeDelta = new Vector2(1f, 0f);

        Text rot = Rotulo(rp, "Pausa");
        TL(rot.rectTransform, 48f, 72f, 320f, 18f);
        pausaModo = T(rp, "", Estilo.Seminegrita, 32, Estilo.Texto);
        TL(pausaModo.rectTransform, 46f, 96f, 340f, 40f);
        pausaInfo = T(rp, "", Estilo.Regular, 16, Estilo.TextoSec);
        TL(pausaInfo.rectTransform, 48f, 140f, 340f, 22f);
        Image div = Img(rp, Estilo.Linea, "Divisor");
        Rango(div.rectTransform, 0f, 1f, 186f, 1f, 48f, 48f);

        string[] textos = { "Reanudar", "Reiniciar", "Ajustes", "Elegir otro ejercicio", "Ir al inicio" };
        Icono.Tipo[] iconos = { Icono.Tipo.Jugar, Icono.Tipo.Historial, Icono.Tipo.Ajustes, Icono.Tipo.Entrenar, Icono.Tipo.Inicio };
        Action[] acciones = { juego.Reanudar, juego.Reiniciar, AbrirAjustesDesdePausa, IrABiblioteca, () => { juego.SalirAlMenu(); } };
        for (int i = 0; i < textos.Length; i++)
        {
            Elemento e = ItemNav(rp, textos[i], iconos[i], 206f + i * 54f);
            ((RectTransform)e.transform).offsetMin = new Vector2(16f, ((RectTransform)e.transform).offsetMin.y);
            ((RectTransform)e.transform).offsetMax = new Vector2(-16f, ((RectTransform)e.transform).offsetMax.y);
            e.alClic = acciones[i];
        }
        Text ayuda = T(rp, "Esc para continuar", Estilo.Regular, 14, Estilo.TextoTer);
        BL(ayuda.rectTransform, 48f, 40f, 300f, 20f);
    }

    public void MostrarPausa()
    {
        ajustesDesdePausa = false;
        Capas(false, true, true, false);
        Aparecer(pausa.transform);
        ModoBase m = juego.modo;
        if (m != null)
        {
            pausaModo.text = m.info.nombre;
            string tiempo = m.PorTiempo ? "quedan " + Mathf.CeilToInt(Mathf.Max(0f, m.tiempoRestante)) + " s" : Mathf.FloorToInt(m.tiempoJugado) + " s jugados";
            pausaInfo.text = Configuracion.NombresDificultad[m.dificultad] + "  ·  " + tiempo + "  ·  " + Estilo.Num(m.puntaje) + " puntos";
        }
    }

    // =====================================================================
    // RESULTADOS
    // =====================================================================

    GameObject resultados;
    Text resRotulo, resNombre, resSub, resPuntaje, resComparacion, resPromedio;
    Image resMarca, resEtiqueta;
    RectTransform resFilas, resMejores;
    PanelGrafico resGrafico;
    int resObjetivo;
    float resTiempo;

    void ConstruirResultados()
    {
        resultados = N("Resultados", lienzo).gameObject;
        Estirar((RectTransform)resultados.transform);
        resultados.AddComponent<CanvasGroup>();
        Image fondo = Img(resultados.transform, Estilo.ConAlfa(Estilo.Fondo, 0.96f), "Fondo");
        Estirar(fondo.rectTransform);

        RectTransform c = N("Contenido", resultados.transform);
        Llenar(c, 120f, 80f, 120f, 64f);

        // ---- Izquierda: el resultado ----
        RectTransform izq = N("Izquierda", c);
        Bloque(izq, 0f, 0.45f, 0f, 90f, 0f, 24f);
        resMarca = Img(izq, Estilo.TextoSec, "Marca");
        TL(resMarca.rectTransform, 0f, 8f, 10f, 2f);
        resRotulo = Rotulo(izq, "Resultado");
        TL(resRotulo.rectTransform, 18f, 0f, 400f, 18f);
        resNombre = T(izq, "", Estilo.Seminegrita, 42, Estilo.Texto);
        FilaH(resNombre.rectTransform, 0f, 0f, 24f, 52f);
        resSub = T(izq, "", Estilo.Regular, 17, Estilo.TextoSec);
        FilaH(resSub.rectTransform, 0f, 0f, 78f, 24f);

        Text rotPuntaje = Rotulo(izq, "Puntaje");
        FilaH(rotPuntaje.rectTransform, 0f, 0f, 128f, 18f);
        resPuntaje = T(izq, "0", Estilo.Condensada, 112, Estilo.Texto);
        FilaH(resPuntaje.rectTransform, -4f, 0f, 146f, 116f);

        resEtiqueta = Img(izq, Estilo.Acento, "Etiqueta");
        TL(resEtiqueta.rectTransform, 0f, 270f, 150f, 26f);
        T(resEtiqueta.transform, "NUEVO RÉCORD", Estilo.Seminegrita, 13, Estilo.SobreAcento, TextAnchor.MiddleCenter);
        resComparacion = T(izq, "", Estilo.Media, 17, Estilo.Texto);
        FilaH(resComparacion.rectTransform, 0f, 0f, 270f, 26f);
        resPromedio = T(izq, "", Estilo.Regular, 16, Estilo.TextoSec);
        FilaH(resPromedio.rectTransform, 0f, 0f, 302f, 24f);

        resFilas = N("Datos", izq);
        Llenar(resFilas, 0f, 350f, 0f, 0f);

        // ---- Derecha: comparación con partidas anteriores ----
        RectTransform der = N("Derecha", c);
        Bloque(der, 0.45f, 1f, 0f, 90f, 40f, 0f);
        Text rotComp = Rotulo(der, "Comparación con tus partidas anteriores");
        FilaH(rotComp.rectTransform, 0f, 0f, 0f, 18f);
        resGrafico = PanelGrafico.Crear(der, false);
        Llenar((RectTransform)resGrafico.transform, 0f, 26f, 0f, 190f);
        Text rotMejores = Rotulo(der, "Tus mejores partidas en este modo y dificultad");
        rotMejores.rectTransform.anchorMin = new Vector2(0f, 0f);
        rotMejores.rectTransform.anchorMax = new Vector2(1f, 0f);
        rotMejores.rectTransform.pivot = new Vector2(0.5f, 0f);
        rotMejores.rectTransform.offsetMin = new Vector2(0f, 150f);
        rotMejores.rectTransform.offsetMax = new Vector2(0f, 168f);
        resMejores = N("Mejores", der);
        resMejores.anchorMin = new Vector2(0f, 0f);
        resMejores.anchorMax = new Vector2(1f, 0f);
        resMejores.pivot = new Vector2(0.5f, 0f);
        resMejores.offsetMin = new Vector2(0f, 0f);
        resMejores.offsetMax = new Vector2(0f, 140f);

        // ---- Abajo: acciones ----
        Image linea = Img(c, Estilo.Linea, "Linea");
        linea.rectTransform.anchorMin = new Vector2(0f, 0f);
        linea.rectTransform.anchorMax = new Vector2(1f, 0f);
        linea.rectTransform.pivot = new Vector2(0.5f, 0f);
        linea.rectTransform.sizeDelta = new Vector2(0f, 1f);
        linea.rectTransform.anchoredPosition = new Vector2(0f, 72f);
        Elemento reintentar = BotonPrimario(c, "Reintentar  (R)", juego.Reiniciar);
        BL((RectTransform)reintentar.transform, 0f, 0f, 230f, 50f);
        Elemento otro = BotonSecundario(c, "Elegir otro ejercicio", IrABiblioteca);
        BL((RectTransform)otro.transform, 246f, 0f, 230f, 50f);
        Elemento inicio = BotonTexto(c, "Ir al inicio", () => juego.SalirAlMenu(), 16);
        BL((RectTransform)inicio.transform, 500f, 0f, 160f, 50f);
        Text esc = T(c, "Esc  vuelve a la biblioteca", Estilo.Regular, 14, Estilo.TextoTer, TextAnchor.MiddleRight);
        BR(esc.rectTransform, 0f, 0f, 300f, 50f);
    }

    public void MostrarResultados(InfoModo info, Resultado r, Sesion sesion, string subtitulo, int recordAnterior, bool nuevoRecord)
    {
        Capas(false, false, false, true);
        Aparecer(resultados.transform);
        Musica.Menu();

        Color colorCat = Estilo.ColorCategoria(info.categoria);
        resMarca.color = colorCat;
        resRotulo.text = ("Resultado  ·  " + info.categoria).ToUpper();
        resNombre.text = info.nombre;
        resSub.text = subtitulo;

        // El puntaje sube desde 0 en un instante (ver ActualizarResultados)
        resObjetivo = r.puntaje;
        resTiempo = 0f;
        resPuntaje.text = "0";
        resPuntaje.color = nuevoRecord ? Estilo.Acento : Estilo.Texto;

        // Comparación con el récord anterior
        resEtiqueta.gameObject.SetActive(nuevoRecord);
        if (nuevoRecord)
        {
            resComparacion.rectTransform.offsetMin = new Vector2(166f, resComparacion.rectTransform.offsetMin.y);
            resComparacion.text = recordAnterior > 0 ? Estilo.ConSigno(r.puntaje - recordAnterior) + " sobre tu récord anterior (" + Estilo.Num(recordAnterior) + ")" : "Primer récord en este modo";
            resComparacion.color = Estilo.Acento;
        }
        else
        {
            resComparacion.rectTransform.offsetMin = new Vector2(0f, resComparacion.rectTransform.offsetMin.y);
            resComparacion.text = recordAnterior > 0 ? "Récord personal " + Estilo.Num(recordAnterior) + "   (" + Estilo.ConSigno(r.puntaje - recordAnterior) + ")" : "";
            resComparacion.color = Estilo.TextoSec;
        }

        // Comparación con el promedio de las partidas anteriores (sin contar esta)
        List<Sesion> lista = Historial.Filtrar(info.id, sesion.dificultad);
        int anteriores = Mathf.Max(0, lista.Count - 1);
        int desde = Mathf.Max(0, anteriores - 10);
        if (anteriores > 0)
        {
            float suma = 0f;
            for (int i = desde; i < anteriores; i++) suma += lista[i].puntaje;
            float promedio = suma / (anteriores - desde);
            float cambio = promedio > 0f ? (r.puntaje - promedio) / promedio : 0f;
            resPromedio.text = (cambio >= 0f ? "+" : "−") + Estilo.Num(Mathf.Abs(cambio) * 100f, "0.0") + (anteriores - desde == 1 ? " % respecto a tu partida anterior (" : " % respecto a tu promedio de las últimas " + (anteriores - desde) + " (") + Estilo.Num(Mathf.RoundToInt(promedio)) + ")";
            resPromedio.color = cambio >= 0f ? Estilo.TextoSec : Estilo.Negativo;
        }
        else resPromedio.text = "Primera partida en este modo y dificultad.";

        // Datos de la partida: los que arma cada modo, más los fallos si hubo disparos
        foreach (Transform hijo in resFilas) Destroy(hijo.gameObject);
        List<KeyValuePair<string, string>> filas = new List<KeyValuePair<string, string>>(r.filas);
        if (sesion.disparos > 0) filas.Insert(Mathf.Min(2, filas.Count), new KeyValuePair<string, string>("Fallos", (sesion.disparos - sesion.aciertos).ToString()));
        int porColumna = Mathf.CeilToInt(Mathf.Min(filas.Count, 8) / 2f);
        for (int i = 0; i < filas.Count && i < 8; i++)
        {
            int col = i / Mathf.Max(1, porColumna), fila = i % Mathf.Max(1, porColumna);
            RectTransform celda = N("Dato", resFilas);
            Rango(celda, col * 0.5f, col * 0.5f + 0.5f, fila * 48f, 48f, col == 0 ? 0f : 16f, col == 0 ? 16f : 0f);
            T(celda, filas[i].Key, Estilo.Regular, 15, Estilo.TextoSec);
            T(celda, filas[i].Value, Estilo.Media, 18, Estilo.Texto, TextAnchor.MiddleRight);
            Image d = Img(celda, Estilo.Linea, "Divisor");
            d.rectTransform.anchorMin = new Vector2(0f, 0f);
            d.rectTransform.anchorMax = new Vector2(1f, 0f);
            d.rectTransform.pivot = new Vector2(0.5f, 0f);
            d.rectTransform.sizeDelta = new Vector2(0f, 1f);
        }

        // Gráfico: últimas 15 partidas (la actual es el último punto, destacado)
        DatosGrafico g = new DatosGrafico { minimo = 2, pasoMinimo = 1f };  // el puntaje es entero: sin marcas como "2,5"
        int inicio = Mathf.Max(0, lista.Count - 15);
        List<Sesion> tramo = lista.GetRange(inicio, lista.Count - inicio);
        float mejorHasta = float.MinValue, sumaG = 0f;
        g.serie2 = new List<float>();
        // El récord se cuenta desde el principio del historial, no solo desde el tramo visible
        for (int i = 0; i < inicio; i++) mejorHasta = Mathf.Max(mejorHasta, lista[i].puntaje);
        foreach (Sesion s in tramo)
        {
            g.valores.Add(s.puntaje);
            mejorHasta = Mathf.Max(mejorHasta, s.puntaje);
            g.serie2.Add(mejorHasta);
            g.etiquetasX.Add(Estilo.EtiquetaPartida(s.Fecha, tramo[0].Fecha, tramo[tramo.Count - 1].Fecha));
            sumaG += s.puntaje;
        }
        if (tramo.Count > 0) g.referencia = sumaG / tramo.Count;
        g.destacado = tramo.Count - 1;
        g.leyenda.Add(new KeyValuePair<string, Color>("Partida", Estilo.Texto));
        g.leyenda.Add(new KeyValuePair<string, Color>("Récord", Estilo.Acento));
        g.leyenda.Add(new KeyValuePair<string, Color>("Promedio", Estilo.TextoTer));
        g.tituloTooltip = i => (i == tramo.Count - 1 ? "Esta partida" : Estilo.FechaHora(tramo[i].Fecha)) + (tramo[i].record ? "  ·  récord" : "");
        g.valorTooltip = i => Estilo.Num(tramo[i].puntaje) + " puntos" + (tramo[i].disparos > 0 ? "   " + Estilo.Pct(tramo[i].precision) : "");
        g.textoVacio = "Esta es tu primera partida aquí";
        g.detalleVacio = "Juega de nuevo para comparar tus intentos en este gráfico.";
        resGrafico.Mostrar(g);

        // Las 3 mejores partidas de este modo y dificultad
        foreach (Transform hijo in resMejores) Destroy(hijo.gameObject);
        List<Sesion> ordenadas = new List<Sesion>(lista);
        ordenadas.Sort((a, b) => b.puntaje.CompareTo(a.puntaje));
        for (int k = 0; k < 3 && k < ordenadas.Count; k++)
        {
            Sesion s = ordenadas[k];
            bool esta = s == sesion;
            RectTransform fila = N("Fila", resMejores);
            FilaH(fila, 0f, 0f, k * 44f, 44f);
            Text pos = T(fila, (k + 1) + ".", Estilo.Condensada, 20, esta ? Estilo.Acento : Estilo.TextoTer);
            LeftMid(pos.rectTransform, 0f, 30f, 44f);
            Text pts = T(fila, Estilo.Num(s.puntaje), Estilo.Condensada, 22, esta ? Estilo.Acento : Estilo.Texto);
            LeftMid(pts.rectTransform, 36f, 160f, 44f);
            Text det = T(fila, (esta ? "esta partida" : Estilo.FechaLarga(s.Fecha)) + (s.disparos > 0 ? "  ·  " + Estilo.Pct(s.precision) : ""), Estilo.Regular, 15, Estilo.TextoSec, TextAnchor.MiddleRight);
            Estirar(det.rectTransform);
            Image d = Img(fila, Estilo.Linea, "Divisor");
            d.rectTransform.anchorMin = new Vector2(0f, 0f);
            d.rectTransform.anchorMax = new Vector2(1f, 0f);
            d.rectTransform.pivot = new Vector2(0.5f, 0f);
            d.rectTransform.sizeDelta = new Vector2(0f, 1f);
        }
    }

    void ActualizarResultados(float dt)
    {
        // El puntaje "cuenta" hacia arriba durante 0,7 segundos, frenando al final
        if (resTiempo < 0.75f)
        {
            resTiempo += dt;
            float k = Mathf.Clamp01(resTiempo / 0.7f);
            k = 1f - Mathf.Pow(1f - k, 3f);
            resPuntaje.text = Estilo.Num(Mathf.RoundToInt(resObjetivo * k));
        }
        if (juego.estado == Juego.Estado.Resultados && Entrada.Escape()) IrABiblioteca();
    }
}
