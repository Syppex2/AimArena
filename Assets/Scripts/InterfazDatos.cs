using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Pantallas con datos del jugador: Estadísticas (gráficos), Historial, Récords y Perfil.
// IMPORTANTE: todos los números y gráficos salen del historial real (Historial.cs) y de los récords (Records.cs).
// Si todavía no hay datos, se muestra un mensaje explicando qué aparecerá ahí cuando juegues.
public partial class Interfaz
{
    // ---------- Selector de modo con flechas: "‹  Gridshot  ›" ----------

    class SelectorModo
    {
        public int indice;              // -1 = "Todos los modos" (solo si se permite)
        public bool permiteTodos;
        public Text texto;
        public Action alCambiar;
        public string Actual => indice < 0 ? null : Juego.Modos[indice].id;

        public void Mover(int paso)
        {
            int minimo = permiteTodos ? -1 : 0;
            int cantidad = Juego.Modos.Count - minimo;
            indice = ((indice - minimo + paso) % cantidad + cantidad) % cantidad + minimo;
            Mostrar();
            alCambiar?.Invoke();
        }

        public void Poner(string id)
        {
            indice = permiteTodos ? -1 : 0;
            for (int i = 0; i < Juego.Modos.Count; i++) if (Juego.Modos[i].id == id) indice = i;
            Mostrar();
        }

        public void Mostrar() => texto.text = indice < 0 ? "Todos los modos" : Juego.Modos[indice].nombre;
    }

    SelectorModo CrearSelectorModo(Transform padre, bool permiteTodos, Action alCambiar)
    {
        SelectorModo s = new SelectorModo { permiteTodos = permiteTodos, alCambiar = alCambiar, indice = permiteTodos ? -1 : 0 };
        RectTransform raiz = N("SelectorModo", padre);
        Marco borde = N("Borde", raiz).gameObject.AddComponent<Marco>();
        Estirar(borde.rectTransform);
        borde.color = Estilo.LineaFuerte;
        borde.raycastTarget = false;

        Elemento izq = CrearElemento(raiz, "Anterior");
        LeftMid((RectTransform)izq.transform, 0f, 40f, 0f);
        ((RectTransform)izq.transform).anchorMin = new Vector2(0f, 0f);
        ((RectTransform)izq.transform).anchorMax = new Vector2(0f, 1f);
        izq.fondoHover = Estilo.PanelAlto;
        izq.icono = Ico(izq.transform, Icono.Tipo.Izquierda, Estilo.TextoSec, 2f);
        Centro(((Icono)izq.icono).rectTransform, 0f, 0f, 14f, 14f);
        izq.alClic = () => s.Mover(-1);

        Elemento der = CrearElemento(raiz, "Siguiente");
        RightMid((RectTransform)der.transform, 0f, 40f, 0f);
        ((RectTransform)der.transform).anchorMin = new Vector2(1f, 0f);
        ((RectTransform)der.transform).anchorMax = new Vector2(1f, 1f);
        der.fondoHover = Estilo.PanelAlto;
        der.icono = Ico(der.transform, Icono.Tipo.Derecha, Estilo.TextoSec, 2f);
        Centro(((Icono)der.icono).rectTransform, 0f, 0f, 14f, 14f);
        der.alClic = () => s.Mover(1);

        s.texto = T(raiz, "", Estilo.Media, 17, Estilo.Texto, TextAnchor.MiddleCenter);
        Llenar(s.texto.rectTransform, 40f, 0f, 40f, 0f);
        s.Mostrar();
        selectorRaiz = raiz;
        return s;
    }
    RectTransform selectorRaiz;   // El último selector creado (para ubicarlo)

    // =====================================================================
    // ESTADÍSTICAS
    // =====================================================================

    static readonly string[] nombresMetrica = { "Puntaje", "Precisión", "Tiempo de reacción", "Aciertos" };
    static readonly string[] nombresPeriodo = { "7 días", "30 días", "Todo" };

    SelectorModo statsModo;
    Segmentado statsDificultad, statsPeriodo, statsMetrica;
    int statsDif = 1, statsPer = 1, statsMet;
    readonly Text[] statsValores = new Text[5];
    readonly Text[] statsDetalles = new Text[5];
    Icono statsFlecha;
    PanelGrafico statsGrafico, statsDias;
    RectTransform statsModos;

    void ConstruirEstadisticas(RectTransform r)
    {
        Encabezado(r, "Estadísticas", "Cómo ha evolucionado tu rendimiento. Pasa el mouse por los puntos para ver cada partida.");

        statsModo = CrearSelectorModo(r, false, RefrescarEstadisticas);
        TL(selectorRaiz, 0f, 92f, 280f, 38f);
        statsDificultad = CrearSegmentado(r, Configuracion.NombresDificultad, i => { statsDif = i; RefrescarEstadisticas(); });
        TL(statsDificultad.raiz, 300f, 92f, 300f, 38f);
        statsPeriodo = CrearSegmentado(r, nombresPeriodo, i => { statsPer = i; RefrescarEstadisticas(); });
        TR(statsPeriodo.raiz, 0f, 92f, 270f, 38f);

        statsMetrica = CrearSegmentado(r, nombresMetrica, i => { statsMet = i; RefrescarEstadisticas(); }, true, 17);
        TL(statsMetrica.raiz, 0f, 146f, 640f, 40f);
        Divisor(r, 186f);

        string[] nombres = { "Partidas", "Mejor", "Promedio", "Última", "Tendencia" };
        for (int i = 0; i < 5; i++)
        {
            RectTransform col = N("Dato", r);
            Rango(col, i / 5f, (i + 1) / 5f, 206f, 70f, i == 0 ? 0f : 24f, 0f);
            if (i > 0)
            {
                Image sep = Img(r, Estilo.Linea, "Separador");
                sep.rectTransform.anchorMin = sep.rectTransform.anchorMax = new Vector2(i / 5f, 1f);
                sep.rectTransform.pivot = new Vector2(0.5f, 1f);
                sep.rectTransform.sizeDelta = new Vector2(1f, 58f);
                sep.rectTransform.anchoredPosition = new Vector2(0f, -210f);
            }
            Text n = T(col, nombres[i], Estilo.Regular, 15, Estilo.TextoSec);
            FilaH(n.rectTransform, 0f, 0f, 0f, 20f);
            statsValores[i] = T(col, "–", Estilo.Condensada, 32, Estilo.Texto);
            FilaH(statsValores[i].rectTransform, i == 4 ? 22f : 0f, 0f, 20f, 38f);
            statsDetalles[i] = T(col, "", Estilo.Regular, 13, Estilo.TextoTer);
            FilaH(statsDetalles[i].rectTransform, 0f, 0f, 58f, 16f);
        }
        statsFlecha = Ico(r, Icono.Tipo.Arriba, Estilo.Acento);
        statsFlecha.rectTransform.anchorMin = statsFlecha.rectTransform.anchorMax = new Vector2(0.8f, 1f);
        statsFlecha.rectTransform.pivot = new Vector2(0f, 1f);
        statsFlecha.rectTransform.sizeDelta = new Vector2(14f, 14f);
        statsFlecha.rectTransform.anchoredPosition = new Vector2(24f, -239f);

        statsGrafico = PanelGrafico.Crear(r, false);
        Llenar((RectTransform)statsGrafico.transform, 0f, 300f, 0f, 232f);

        // Abajo: partidas por día y precisión media de cada modo
        RectTransform izq = N("PorDia", r);
        Bloque(izq, 0f, 0.5f, 0f, 0f, 0f, 24f);
        izq.anchorMax = new Vector2(0.5f, 0f);
        izq.offsetMax = new Vector2(-24f, 200f);
        Text rotDias = Rotulo(izq, "Partidas por día · este modo");
        FilaH(rotDias.rectTransform, 0f, 0f, 0f, 18f);
        statsDias = PanelGrafico.Crear(izq, false);
        Llenar((RectTransform)statsDias.transform, 0f, 22f, 0f, 0f);

        RectTransform der = N("PorModo", r);
        der.anchorMin = new Vector2(0.5f, 0f);
        der.anchorMax = new Vector2(1f, 0f);
        der.offsetMin = new Vector2(24f, 0f);
        der.offsetMax = new Vector2(0f, 200f);
        Text rotModos = Rotulo(der, "Precisión media por modo · período elegido");
        FilaH(rotModos.rectTransform, 0f, 0f, 0f, 18f);
        statsModos = N("Barras", der);
        Llenar(statsModos, 0f, 30f, 0f, 0f);

        refrescar[Seccion.Estadisticas] = () =>
        {
            if (Historial.Ultima != null && statsModo.indice == 0 && !statsTocado) { statsModo.Poner(Historial.Ultima.modo); statsDif = Historial.Ultima.dificultad; }
            statsTocado = true;
            RefrescarEstadisticas();
        };
    }
    bool statsTocado;

    // Saca de una partida el número que corresponde a la métrica elegida
    static float Metrica(Sesion s, int metrica)
    {
        switch (metrica)
        {
            case 1: return s.precision * 100f;
            case 2: return s.reaccion * 1000f;
            case 3: return s.aciertos;
            default: return s.puntaje;
        }
    }

    static string FormatoMetrica(float v, int metrica)
    {
        switch (metrica)
        {
            case 1: return Estilo.Num(v, "0.#") + " %";
            case 2: return Mathf.RoundToInt(v) + " ms";
            default: return Estilo.Num(Mathf.RoundToInt(v));
        }
    }

    DateTime? InicioPeriodo(int periodo)
    {
        if (periodo == 0) return DateTime.Now.AddDays(-7);
        if (periodo == 1) return DateTime.Now.AddDays(-30);
        return null;
    }

    void RefrescarEstadisticas()
    {
        statsDificultad.Marcar(statsDif);
        statsPeriodo.Marcar(statsPer);
        statsMetrica.Marcar(statsMet);

        string id = statsModo.Actual;
        InfoModo info = Info(id);
        List<Sesion> lista = Historial.Filtrar(id, statsDif, InicioPeriodo(statsPer));
        // La reacción no existe en todos los modos: se quitan las partidas que no la midieron
        if (statsMet == 2) lista.RemoveAll(s => s.reaccion < 0f);
        // Los aciertos tampoco existen en los modos de seguimiento
        if (statsMet == 3) lista.RemoveAll(s => s.disparos <= 0);

        bool menosEsMejor = statsMet == 2;   // En el tiempo de reacción, un número más bajo es mejor
        List<float> valores = new List<float>();
        foreach (Sesion s in lista) valores.Add(Metrica(s, statsMet));

        // ---- Franja de resumen ----
        statsValores[0].text = lista.Count.ToString();
        statsDetalles[0].text = Configuracion.NombresDificultad[statsDif] + ", " + nombresPeriodo[statsPer].ToLower();
        if (valores.Count > 0)
        {
            float mejor = valores[0], suma = 0f;
            int iMejor = 0;
            for (int i = 0; i < valores.Count; i++)
            {
                suma += valores[i];
                if (menosEsMejor ? valores[i] < mejor : valores[i] > mejor) { mejor = valores[i]; iMejor = i; }
            }
            statsValores[1].text = FormatoMetrica(mejor, statsMet);
            statsDetalles[1].text = Estilo.FechaCorta(lista[iMejor].Fecha);
            statsValores[2].text = FormatoMetrica(suma / valores.Count, statsMet);
            statsDetalles[2].text = "de " + valores.Count + " partidas";
            statsValores[3].text = FormatoMetrica(valores[valores.Count - 1], statsMet);
            statsDetalles[3].text = Estilo.Hace(lista[lista.Count - 1].Fecha);
        }
        else
        {
            for (int i = 1; i < 4; i++) { statsValores[i].text = "–"; statsDetalles[i].text = ""; }
        }

        // Tendencia: promedio de las últimas 5 partidas contra las 5 anteriores
        statsFlecha.gameObject.SetActive(false);
        statsValores[4].color = Estilo.Texto;
        if (valores.Count >= 4)
        {
            int n = Mathf.Min(5, valores.Count / 2);
            float reciente = 0f, anterior = 0f;
            for (int i = 0; i < n; i++)
            {
                reciente += valores[valores.Count - 1 - i];
                anterior += valores[valores.Count - 1 - n - i];
            }
            reciente /= n;
            anterior /= n;
            float cambio = anterior != 0f ? (reciente - anterior) / Mathf.Abs(anterior) : 0f;
            bool mejora = menosEsMejor ? cambio < 0f : cambio > 0f;
            statsValores[4].text = (cambio >= 0f ? "+" : "−") + Estilo.Num(Mathf.Abs(cambio) * 100f, "0.0") + " %";
            statsValores[4].color = Mathf.Abs(cambio) < 0.005f ? Estilo.Texto : mejora ? Estilo.Acento : Estilo.Negativo;
            statsDetalles[4].text = "últimas " + n + " vs. " + n + " anteriores";
            statsFlecha.gameObject.SetActive(Mathf.Abs(cambio) >= 0.005f);
            statsFlecha.Cambiar(cambio > 0f ? Icono.Tipo.Arriba : Icono.Tipo.Abajo);
            statsFlecha.color = statsValores[4].color;
        }
        else
        {
            statsValores[4].text = "–";
            statsDetalles[4].text = "se calcula desde 4 partidas";
        }

        // ---- Gráfico principal ----
        DatosGrafico d = new DatosGrafico { minimo = 2, pasoMinimo = (statsMet == 0 || statsMet == 3) ? 1f : 0f };  // puntaje y aciertos son enteros
        d.valores = valores;
        d.formatoY = v => FormatoMetrica(v, statsMet);
        d.leyenda.Add(new KeyValuePair<string, Color>("Partida", Estilo.Texto));
        if (valores.Count > 0)
        {
            // Evolución del récord: en cada punto, el mejor valor logrado hasta ese momento
            d.serie2 = new List<float>();
            float mejorHasta = valores[0];
            foreach (float v in valores)
            {
                mejorHasta = menosEsMejor ? Mathf.Min(mejorHasta, v) : Mathf.Max(mejorHasta, v);
                d.serie2.Add(mejorHasta);
            }
            float suma = 0f;
            foreach (float v in valores) suma += v;
            d.referencia = suma / valores.Count;
            d.leyenda.Add(new KeyValuePair<string, Color>("Mejor hasta ese momento", Estilo.Acento));
            d.leyenda.Add(new KeyValuePair<string, Color>("Promedio", Estilo.TextoTer));
        }
        foreach (Sesion s in lista) d.etiquetasX.Add(Estilo.EtiquetaPartida(s.Fecha, lista[0].Fecha, lista[lista.Count - 1].Fecha));
        if (statsMet == 1) { d.maxFijo = 100f; }
        d.tituloTooltip = i => "Partida " + (i + 1) + "  ·  " + Estilo.FechaHora(lista[i].Fecha) + (lista[i].record ? "  ·  récord" : "");
        d.valorTooltip = i => FormatoMetrica(valores[i], statsMet) + (statsMet == 0 && lista[i].disparos > 0 ? "   " + Estilo.Pct(lista[i].precision) : "");
        string nombreModo = info != null ? info.nombre : "";
        d.textoVacio = lista.Count == 1 ? "Una partida más y verás tu evolución" : "Sin partidas de " + nombreModo + " en " + Configuracion.NombresDificultad[statsDif] + " (" + nombresPeriodo[statsPer].ToLower() + ")";
        d.detalleVacio = statsMet == 2 && info != null && Historial.Filtrar(id).Count > 0
            ? "Este modo no mide el tiempo de reacción."
            : "Cuando juegues, aquí verás cada partida como un punto, la línea de tu mejor marca y tu promedio.";
        statsGrafico.Mostrar(d);

        // ---- Partidas por día (de este modo, en el período; "Todo" muestra los últimos 30 días) ----
        int dias = statsPer == 0 ? 7 : 30;
        DateTime primerDia = DateTime.Now.Date.AddDays(-(dias - 1));
        int[] porDia = new int[dias];
        foreach (Sesion s in Historial.Filtrar(id, statsDif, primerDia))
        {
            int i = (s.Fecha.Date - primerDia).Days;
            if (i >= 0 && i < dias) porDia[i]++;
        }
        DatosGrafico dd = new DatosGrafico { barras = true, minimo = 1, destacado = dias - 1, pasoMinimo = 1f };
        for (int i = 0; i < dias; i++)
        {
            dd.valores.Add(porDia[i]);
            dd.etiquetasX.Add(i == dias - 1 ? "Hoy" : Estilo.FechaCorta(primerDia.AddDays(i)));
        }
        dd.formatoY = v => Mathf.RoundToInt(v).ToString();
        dd.tituloTooltip = i => Estilo.DiaSemana(primerDia.AddDays(i)) + " " + Estilo.FechaCorta(primerDia.AddDays(i));
        dd.valorTooltip = i => porDia[i] == 1 ? "1 partida" : porDia[i] + " partidas";
        dd.textoVacio = "Sin partidas en estos días";
        dd.detalleVacio = "";
        statsDias.Mostrar(dd);

        // ---- Precisión media por modo (barras horizontales) ----
        foreach (Transform hijo in statsModos) Destroy(hijo.gameObject);
        List<KeyValuePair<InfoModo, float>> porModo = new List<KeyValuePair<InfoModo, float>>();
        List<int> cuantas = new List<int>();
        foreach (InfoModo m in Juego.Modos)
        {
            List<Sesion> ls = Historial.Filtrar(m.id, -1, InicioPeriodo(statsPer));
            if (ls.Count == 0) continue;
            float suma = 0f;
            foreach (Sesion s in ls) suma += s.precision;
            porModo.Add(new KeyValuePair<InfoModo, float>(m, suma / ls.Count));
            cuantas.Add(ls.Count);
        }
        if (porModo.Count == 0)
        {
            Text vacio = T(statsModos, "Aquí compararás tu precisión entre los distintos ejercicios.", Estilo.Regular, 16, Estilo.TextoTer, TextAnchor.UpperLeft, true);
            FilaH(vacio.rectTransform, 0f, 0f, 8f, 44f);
            return;
        }
        int filas = Mathf.Min(6, porModo.Count);
        // Se muestran los 6 modos con más partidas
        List<int> orden = new List<int>();
        for (int i = 0; i < porModo.Count; i++) orden.Add(i);
        orden.Sort((x, y) => cuantas[y].CompareTo(cuantas[x]));
        for (int k = 0; k < filas; k++)
        {
            int i = orden[k];
            FilaBarra(statsModos, k * 28f, porModo[i].Key.nombre, porModo[i].Key.categoria, porModo[i].Value, Estilo.Pct(porModo[i].Value), porModo[i].Key.id == id);
        }
    }

    // Una barra horizontal con nombre a la izquierda y valor a la derecha (fraccion de 0 a 1)
    static void FilaBarra(RectTransform padre, float y, string nombre, string categoria, float fraccion, string valor, bool destacada)
    {
        RectTransform fila = N("Fila", padre);
        FilaH(fila, 0f, 0f, y, 24f);
        Image tic = Img(fila, Estilo.ColorCategoria(categoria), "Tic");
        LeftMid(tic.rectTransform, 0f, 3f, 14f);
        Text n = T(fila, nombre, Estilo.Regular, 15, destacada ? Estilo.Texto : Estilo.TextoSec);
        LeftMid(n.rectTransform, 12f, 170f, 24f);
        Image pista = Img(fila, Estilo.Linea, "Pista");
        pista.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        pista.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        pista.rectTransform.offsetMin = new Vector2(190f, -3f);
        pista.rectTransform.offsetMax = new Vector2(-80f, 3f);
        Image relleno = Img(pista.transform, destacada ? Estilo.Acento : Estilo.TextoSec, "Relleno");
        relleno.rectTransform.anchorMin = Vector2.zero;
        relleno.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fraccion), 1f);
        relleno.rectTransform.offsetMin = Vector2.zero;
        relleno.rectTransform.offsetMax = Vector2.zero;
        Text v = T(fila, valor, Estilo.Media, 15, Estilo.Texto, TextAnchor.MiddleRight);
        RightMid(v.rectTransform, 0f, 72f, 24f);
    }

    // =====================================================================
    // HISTORIAL
    // =====================================================================

    SelectorModo histModo;
    Segmentado histDificultad;
    int histDif = -1;
    Text histCuenta;
    RectTransform histFilas;

    static readonly string[] columnasHist = { "Fecha", "Ejercicio", "Dificultad", "Puntaje", "Precisión", "Aciertos", "Reacción", "Duración" };
    static readonly float[] cortesHist = { 0f, 0.15f, 0.35f, 0.46f, 0.58f, 0.69f, 0.80f, 0.90f, 1f };

    void ConstruirHistorial(RectTransform r)
    {
        Encabezado(r, "Historial", "Todas tus partidas, de la más reciente a la más antigua.");

        histModo = CrearSelectorModo(r, true, RefrescarHistorial);
        TL(selectorRaiz, 0f, 92f, 280f, 38f);
        histDificultad = CrearSegmentado(r, new[] { "Todas", "Fácil", "Normal", "Difícil" }, i => { histDif = i - 1; RefrescarHistorial(); });
        TL(histDificultad.raiz, 300f, 92f, 360f, 38f);
        histCuenta = T(r, "", Estilo.Regular, 15, Estilo.TextoSec, TextAnchor.MiddleRight);
        TR(histCuenta.rectTransform, 0f, 92f, 400f, 38f);

        // Cabecera de la tabla
        RectTransform cab = N("Cabecera", r);
        FilaH(cab, 0f, 16f, 152f, 32f);
        for (int c = 0; c < columnasHist.Length; c++)
        {
            Text t = Rotulo(cab, columnasHist[c]);
            t.alignment = c >= 3 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            Columna(t.rectTransform, cortesHist[c], cortesHist[c + 1]);
        }
        Divisor(r, 184f, 0f, 16f);

        histFilas = CrearLista(r, out ScrollRect _, out RectTransform vista);
        Llenar(vista, 0f, 190f, 0f, 0f);

        refrescar[Seccion.Historial] = RefrescarHistorial;
    }

    // Ubica algo en una columna de la tabla (de x0 a x1, en fracciones del ancho)
    static void Columna(RectTransform rt, float x0, float x1)
    {
        rt.anchorMin = new Vector2(x0, 0f);
        rt.anchorMax = new Vector2(x1, 1f);
        rt.offsetMin = new Vector2(x0 > 0f ? 12f : 0f, 0f);
        rt.offsetMax = new Vector2(-12f, 0f);
    }

    void RefrescarHistorial()
    {
        histDificultad.Marcar(histDif + 1);
        foreach (Transform hijo in histFilas) Destroy(hijo.gameObject);

        List<Sesion> lista = Historial.Filtrar(histModo.Actual, histDif);
        histCuenta.text = lista.Count == 1 ? "1 partida" : Estilo.Num(lista.Count) + " partidas";
        if (lista.Count == 0)
        {
            AlturaLista(histFilas, 120f);
            Text vacio = T(histFilas, Historial.Cantidad == 0 ? "Todavía no has jugado ninguna partida." : "No hay partidas con este filtro.", Estilo.Media, 18, Estilo.TextoSec);
            FilaH(vacio.rectTransform, 0f, 0f, 30f, 26f);
            Text det = T(histFilas, "Cada partida que termines quedará guardada aquí con su puntaje, precisión y fecha.", Estilo.Regular, 16, Estilo.TextoTer);
            FilaH(det.rectTransform, 0f, 0f, 60f, 22f);
            return;
        }

        const int maximo = 300;   // Para que la lista no se vuelva lenta con miles de partidas
        int filas = Mathf.Min(maximo, lista.Count);
        const float alto = 44f;
        for (int k = 0; k < filas; k++)
        {
            Sesion s = lista[lista.Count - 1 - k];
            InfoModo m = Info(s.modo);
            RectTransform fila = N("Fila", histFilas);
            FilaH(fila, 0f, 0f, k * alto, alto);
            if (k % 2 == 1) Estirar(Img(fila, Estilo.ConAlfa(Estilo.Panel, 0.6f), "Franja").rectTransform);

            string[] celdas =
            {
                Estilo.FechaHora(s.Fecha),
                NombreModo(s.modo),
                Configuracion.NombresDificultad[s.dificultad],
                Estilo.Num(s.puntaje),
                s.disparos > 0 || s.precision > 0f ? Estilo.Pct(s.precision) : "–",
                s.disparos > 0 ? s.aciertos + " / " + s.disparos : "–",
                Estilo.Ms(s.reaccion),
                Estilo.Duracion(s.duracion)
            };
            for (int c = 0; c < celdas.Length; c++)
            {
                bool num = c >= 3;
                Color color = c == 0 ? Estilo.TextoSec : c == 3 && s.record ? Estilo.Acento : Estilo.Texto;
                Text t = T(fila, celdas[c], c == 3 ? Estilo.Condensada : Estilo.Regular, c == 3 ? 20 : 16, color, num ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                Columna(t.rectTransform, cortesHist[c], cortesHist[c + 1]);
                if (c == 1)
                {
                    t.rectTransform.offsetMin = new Vector2(24f, 0f);
                    Image tic = Img(fila, Estilo.ColorCategoria(m != null ? m.categoria : ""), "Tic");
                    tic.rectTransform.anchorMin = tic.rectTransform.anchorMax = new Vector2(cortesHist[1], 0.5f);
                    tic.rectTransform.pivot = new Vector2(0f, 0.5f);
                    tic.rectTransform.sizeDelta = new Vector2(3f, 16f);
                    tic.rectTransform.anchoredPosition = new Vector2(12f, 0f);
                }
            }
            if (s.record)
            {
                Text etiqueta = T(fila, "RÉCORD", Estilo.Seminegrita, 11, Estilo.Acento, TextAnchor.MiddleRight);
                etiqueta.rectTransform.anchorMin = new Vector2(cortesHist[3], 0f);
                etiqueta.rectTransform.anchorMax = new Vector2(cortesHist[4], 1f);
                etiqueta.rectTransform.offsetMin = new Vector2(12f, 0f);
                etiqueta.rectTransform.offsetMax = new Vector2(-92f, 0f);
            }
        }
        float total = filas * alto;
        if (lista.Count > maximo)
        {
            Text mas = T(histFilas, "Se muestran las " + maximo + " partidas más recientes.", Estilo.Regular, 15, Estilo.TextoTer, TextAnchor.MiddleCenter);
            FilaH(mas.rectTransform, 0f, 0f, total + 8f, 30f);
            total += 46f;
        }
        AlturaLista(histFilas, total);
    }

    // =====================================================================
    // RÉCORDS
    // =====================================================================

    RectTransform recFilas;
    Text recUltimo, recBorrarTexto;
    bool recConfirmar;
    static readonly float[] cortesRec = { 0f, 0.30f, 0.44f, 0.58f, 0.72f, 0.86f, 1f };

    void ConstruirRecords(RectTransform r)
    {
        Encabezado(r, "Récords", "Tu mejor puntaje en cada ejercicio y dificultad.");
        recUltimo = T(r, "", Estilo.Regular, 16, Estilo.TextoSec);
        FilaH(recUltimo.rectTransform, 0f, 0f, 92f, 24f);

        RectTransform cab = N("Cabecera", r);
        FilaH(cab, 0f, 16f, 134f, 32f);
        string[] columnas = { "Ejercicio", "Fácil", "Normal", "Difícil", "Mejor precisión", "Partidas" };
        for (int c = 0; c < columnas.Length; c++)
        {
            Text t = Rotulo(cab, columnas[c]);
            t.alignment = c >= 1 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            Columna(t.rectTransform, cortesRec[c], cortesRec[c + 1]);
        }
        Divisor(r, 166f, 0f, 16f);

        recFilas = CrearLista(r, out ScrollRect _, out RectTransform vista);
        Llenar(vista, 0f, 172f, 0f, 56f);

        Elemento borrar = BotonTexto(r, "Borrar todos los récords", null, 15);
        borrar.textoHover = Estilo.Negativo;
        BL((RectTransform)borrar.transform, 0f, 8f, 340f, 32f);
        recBorrarTexto = (Text)borrar.etiqueta;
        borrar.alClic = () =>
        {
            if (!recConfirmar) { recConfirmar = true; recBorrarTexto.text = "¿Seguro? Haz clic otra vez para borrar"; return; }
            Records.BorrarTodo(Juego.Modos);
            recConfirmar = false;
            RefrescarRecords();
        };

        refrescar[Seccion.Records] = RefrescarRecords;
    }

    static bool HayRecords()
    {
        foreach (InfoModo m in Juego.Modos)
            for (int d = 0; d < 3; d++)
                if (Records.MejorPuntaje(m.id, d) > 0) return true;
        return false;
    }

    void RefrescarRecords()
    {
        recConfirmar = false;
        recBorrarTexto.text = "Borrar todos los récords";
        foreach (Transform hijo in recFilas) Destroy(hijo.gameObject);

        // El récord más reciente según el historial
        Sesion ultimoRecord = null;
        foreach (Sesion s in Historial.Todas) if (s.record) ultimoRecord = s;
        recUltimo.text = ultimoRecord != null
            ? "Último récord: " + NombreModo(ultimoRecord.modo) + " en " + Configuracion.NombresDificultad[ultimoRecord.dificultad] + ", " + Estilo.Num(ultimoRecord.puntaje) + " puntos, " + Estilo.Hace(ultimoRecord.Fecha) + "."
            : HayRecords() ? "Estos son tus mejores puntajes. Desde ahora, cada récord nuevo también guardará su fecha."
                           : "Aún no tienes récords. Cada vez que superes tu mejor puntaje en un ejercicio, quedará aquí.";

        const float alto = 56f;
        for (int k = 0; k < Juego.Modos.Count; k++)
        {
            InfoModo m = Juego.Modos[k];
            RectTransform fila = N("Fila", recFilas);
            FilaH(fila, 0f, 0f, k * alto, alto);
            if (k % 2 == 1) Estirar(Img(fila, Estilo.ConAlfa(Estilo.Panel, 0.6f), "Franja").rectTransform);

            Image tic = Img(fila, Estilo.ColorCategoria(m.categoria), "Tic");
            LeftMid(tic.rectTransform, 0f, 3f, 22f);
            Miniatura mini = N("Mini", fila).gameObject.AddComponent<Miniatura>();
            LeftMid(mini.rectTransform, 14f, 44f, 34f);
            mini.raycastTarget = false;
            mini.tenue = Estilo.ConAlfa(Estilo.TextoSec, 0.4f);
            mini.Mostrar(m.id, Estilo.ColorCategoria(m.categoria));
            Text nombre = T(fila, m.nombre, Estilo.Media, 17, Estilo.Texto);
            nombre.rectTransform.anchorMin = new Vector2(0f, 0f);
            nombre.rectTransform.anchorMax = new Vector2(cortesRec[1], 1f);
            nombre.rectTransform.offsetMin = new Vector2(72f, 0f);
            nombre.rectTransform.offsetMax = new Vector2(-12f, 0f);

            float mejorPrecision = 0f;
            for (int d = 0; d < 3; d++)
            {
                int mejor = Records.MejorPuntaje(m.id, d);
                mejorPrecision = Mathf.Max(mejorPrecision, Records.MejorPrecision(m.id, d));
                RectTransform celda = N("Celda", fila);
                Columna(celda, cortesRec[d + 1], cortesRec[d + 2]);
                Text v = T(celda, mejor > 0 ? Estilo.Num(mejor) : "–", Estilo.Condensada, 22, mejor > 0 ? Estilo.Texto : Estilo.TextoTer, TextAnchor.MiddleRight);
                if (mejor > 0)
                {
                    // Cuándo se logró, según el historial (las marcas anteriores al historial no tienen fecha)
                    Sesion cuando = null;
                    foreach (Sesion s in Historial.Todas) if (s.modo == m.id && s.dificultad == d && s.record) cuando = s;
                    if (cuando != null)
                    {
                        v.rectTransform.offsetMin = new Vector2(0f, 10f);
                        v.rectTransform.offsetMax = new Vector2(0f, 4f);
                        Text f = T(celda, Estilo.FechaCorta(cuando.Fecha), Estilo.Regular, 12, Estilo.TextoTer, TextAnchor.LowerRight);
                        f.rectTransform.offsetMin = new Vector2(0f, 6f);
                        f.rectTransform.offsetMax = new Vector2(0f, -36f);
                    }
                }
            }
            Text prec = T(fila, mejorPrecision > 0f ? Estilo.Pct(mejorPrecision) : "–", Estilo.Regular, 16, Estilo.TextoSec, TextAnchor.MiddleRight);
            Columna(prec.rectTransform, cortesRec[4], cortesRec[5]);
            Text partidas = T(fila, Records.PartidasTotales(m.id).ToString(), Estilo.Regular, 16, Estilo.TextoSec, TextAnchor.MiddleRight);
            Columna(partidas.rectTransform, cortesRec[5], cortesRec[6]);
        }
        AlturaLista(recFilas, Juego.Modos.Count * alto);
    }

    // =====================================================================
    // PERFIL
    // =====================================================================

    InputField perfilNombre;
    Text perfilInicial, perfilDesde;
    readonly List<Text> perfilValores = new List<Text>();
    RectTransform perfilCategorias;
    PanelGrafico perfilProgreso;

    static readonly string[] datosPerfil = { "Partidas jugadas", "Tiempo entrenado", "Disparos", "Aciertos", "Precisión global", "Reacción media", "Mejor racha", "Ejercicio favorito" };

    void ConstruirPerfil(RectTransform r)
    {
        Encabezado(r, "Perfil", "Tu resumen como jugador, calculado con todas tus partidas.");

        // ---- Columna izquierda: identidad y totales ----
        RectTransform izq = N("Identidad", r);
        Bloque(izq, 0f, 0.38f, 96f, 0f, 0f, 24f);

        Disco avatar = N("Avatar", izq).gameObject.AddComponent<Disco>();
        avatar.color = Estilo.PanelAlto;
        avatar.raycastTarget = false;
        TL(avatar.rectTransform, 0f, 0f, 84f, 84f);
        perfilInicial = T(avatar.rectTransform, "J", Estilo.Seminegrita, 36, Estilo.Acento, TextAnchor.MiddleCenter);

        perfilNombre = CrearCampoTexto(izq, 30, 16);
        RectTransform rn = (RectTransform)perfilNombre.transform;
        rn.anchorMin = new Vector2(0f, 1f);
        rn.anchorMax = new Vector2(1f, 1f);
        rn.pivot = new Vector2(0.5f, 1f);
        rn.offsetMin = new Vector2(104f, -50f);
        rn.offsetMax = new Vector2(0f, -4f);
        perfilNombre.onEndEdit.AddListener(v =>
        {
            Historial.Nombre = v;
            perfilNombre.text = Historial.Nombre;
            RefrescarPerfil();
            RefrescarLateral();
        });
        Text pista = T(izq, "Haz clic en tu nombre para cambiarlo", Estilo.Regular, 14, Estilo.TextoTer);
        Rango(pista.rectTransform, 0f, 1f, 54f, 18f, 106f, 0f);
        perfilDesde = T(izq, "", Estilo.Regular, 14, Estilo.TextoTer);
        Rango(perfilDesde.rectTransform, 0f, 1f, 72f, 18f, 106f, 0f);

        Text rot = Rotulo(izq, "Totales");
        FilaH(rot.rectTransform, 0f, 0f, 124f, 18f);
        for (int i = 0; i < datosPerfil.Length; i++)
        {
            float y = 150f + i * 46f;
            Text n = T(izq, datosPerfil[i], Estilo.Regular, 16, Estilo.TextoSec);
            FilaH(n.rectTransform, 0f, 0f, y, 46f);
            Text v = T(izq, "–", Estilo.Media, 17, Estilo.Texto, TextAnchor.MiddleRight);
            FilaH(v.rectTransform, 0f, 0f, y, 46f);
            perfilValores.Add(v);
            Divisor(izq, y + 45f);
        }

        // ---- Columna derecha: habilidades por categoría y progreso ----
        RectTransform der = N("Habilidades", r);
        Bloque(der, 0.38f, 1f, 96f, 0f, 40f, 0f);
        Text rotCat = Rotulo(der, "Precisión media por tipo de entrenamiento");
        FilaH(rotCat.rectTransform, 0f, 0f, 0f, 18f);
        perfilCategorias = N("Categorias", der);
        FilaH(perfilCategorias, 0f, 0f, 30f, 7 * 34f);

        Text rotProg = Rotulo(der, "Progreso · precisión media por día de entrenamiento");
        FilaH(rotProg.rectTransform, 0f, 0f, 30f + 7 * 34f + 28f, 18f);
        perfilProgreso = PanelGrafico.Crear(der, false);
        Llenar((RectTransform)perfilProgreso.transform, 0f, 30f + 7 * 34f + 52f, 0f, 0f);

        refrescar[Seccion.Perfil] = RefrescarPerfil;
    }

    // Caja donde se puede escribir (para el nombre o para números)
    static InputField CrearCampoTexto(Transform padre, int tam, int limite)
    {
        Image fondo = Img(padre, Estilo.ConAlfa(Estilo.Panel, 0f), "Campo");
        fondo.raycastTarget = true;
        InputField campo = fondo.gameObject.AddComponent<InputField>();
        Text texto = T(fondo.transform, "", Estilo.Seminegrita, tam, Estilo.Texto);
        Llenar(texto.rectTransform, 8f, 0f, 8f, 0f);
        texto.supportRichText = false;
        Text placeholder = T(fondo.transform, "Escribe aquí", Estilo.Regular, tam, Estilo.TextoTer);
        Llenar(placeholder.rectTransform, 8f, 0f, 8f, 0f);
        campo.textComponent = texto;
        campo.placeholder = placeholder;
        campo.characterLimit = limite;
        campo.lineType = InputField.LineType.SingleLine;
        campo.caretColor = Estilo.Acento;
        campo.selectionColor = Estilo.ConAlfa(Estilo.Acento, 0.3f);
        campo.customCaretColor = true;
        Image linea = Img(fondo.transform, Estilo.LineaFuerte, "Linea");
        linea.rectTransform.anchorMin = new Vector2(0f, 0f);
        linea.rectTransform.anchorMax = new Vector2(1f, 0f);
        linea.rectTransform.pivot = new Vector2(0.5f, 0f);
        linea.rectTransform.sizeDelta = new Vector2(0f, 1f);
        ColorBlock cb = campo.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
        cb.selectedColor = Color.white;
        campo.colors = cb;
        campo.navigation = new Navigation { mode = Navigation.Mode.None };
        return campo;
    }

    void RefrescarPerfil()
    {
        string nombre = Historial.Nombre;
        if (!perfilNombre.isFocused) perfilNombre.text = nombre;
        perfilInicial.text = nombre.Length > 0 ? nombre.Substring(0, 1).ToUpper() : "J";

        List<Sesion> todas = Historial.Todas;
        perfilDesde.text = todas.Count > 0 ? "Entrenando desde el " + Estilo.FechaLarga(todas[0].Fecha) : "Aún no has jugado ninguna partida";

        float tiempo = 0f, sumaReaccion = 0f;
        int disparos = 0, aciertos = 0, conReaccion = 0, racha = 0;
        Dictionary<string, int> porModo = new Dictionary<string, int>();
        foreach (Sesion s in todas)
        {
            tiempo += s.duracion;
            disparos += s.disparos;
            aciertos += s.aciertos;
            racha = Mathf.Max(racha, s.mejorRacha);
            if (s.reaccion >= 0f) { sumaReaccion += s.reaccion; conReaccion++; }
            porModo[s.modo] = porModo.TryGetValue(s.modo, out int c) ? c + 1 : 1;
        }
        string favorito = "–";
        int maximo = 0;
        foreach (var par in porModo) if (par.Value > maximo) { maximo = par.Value; favorito = NombreModo(par.Key) + " (" + par.Value + ")"; }

        string[] valores =
        {
            todas.Count.ToString(),
            todas.Count > 0 ? Estilo.Duracion(tiempo) : "–",
            Estilo.Num(disparos),
            Estilo.Num(aciertos),
            disparos > 0 ? Estilo.Pct(aciertos / (float)disparos) : "–",
            conReaccion > 0 ? Estilo.Ms(sumaReaccion / conReaccion) : "–",
            racha > 0 ? racha.ToString() : "–",
            favorito
        };
        for (int i = 0; i < valores.Length; i++) perfilValores[i].text = valores[i];

        // Precisión media por categoría
        foreach (Transform hijo in perfilCategorias) Destroy(hijo.gameObject);
        for (int k = 0; k < Estilo.OrdenCategorias.Length; k++)
        {
            string cat = Estilo.OrdenCategorias[k];
            float suma = 0f;
            int n = 0;
            foreach (Sesion s in todas)
            {
                InfoModo m = Info(s.modo);
                if (m != null && m.categoria == cat) { suma += s.precision; n++; }
            }
            FilaBarra(perfilCategorias, k * 34f, cat, cat, n > 0 ? suma / n : 0f, n > 0 ? Estilo.Pct(suma / n) : "sin datos", false);
        }

        // Progreso: precisión media de cada día en que entrenaste (últimos 30 días con partidas)
        SortedDictionary<DateTime, List<float>> porDia = new SortedDictionary<DateTime, List<float>>();
        foreach (Sesion s in todas)
        {
            if (s.disparos <= 0 && s.precision <= 0f) continue;
            DateTime dia = s.Fecha.Date;
            if (!porDia.TryGetValue(dia, out List<float> l)) porDia[dia] = l = new List<float>();
            l.Add(s.precision * 100f);
        }
        List<DateTime> diasLista = new List<DateTime>(porDia.Keys);
        if (diasLista.Count > 30) diasLista.RemoveRange(0, diasLista.Count - 30);
        DatosGrafico d = new DatosGrafico { minimo = 2, maxFijo = 100f };
        List<int> partidasDia = new List<int>();
        foreach (DateTime dia in diasLista)
        {
            List<float> l = porDia[dia];
            float suma = 0f;
            foreach (float v in l) suma += v;
            d.valores.Add(suma / l.Count);
            d.etiquetasX.Add(Estilo.FechaCorta(dia));
            partidasDia.Add(l.Count);
        }
        d.formatoY = v => Estilo.Num(v, "0") + " %";
        d.tituloTooltip = i => Estilo.DiaSemana(diasLista[i]) + " " + Estilo.FechaCorta(diasLista[i]) + "  ·  " + partidasDia[i] + (partidasDia[i] == 1 ? " partida" : " partidas");
        d.valorTooltip = i => Estilo.Num(d.valores[i], "0.0") + " % de precisión";
        d.textoVacio = "Tu progreso aparecerá aquí";
        d.detalleVacio = "Se necesita haber entrenado al menos dos días distintos.";
        perfilProgreso.Mostrar(d);
    }
}
