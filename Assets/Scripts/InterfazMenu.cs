using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Pantallas "Inicio" y "Entrenar" (la biblioteca de ejercicios).
// Es parte de la misma clase Interfaz (ver la explicación al principio de Interfaz.cs).
public partial class Interfaz
{
    // Cómo se gana puntos en cada modo, para mostrarlo en la biblioteca
    static readonly Dictionary<string, string> comoSePuntua = new Dictionary<string, string>
    {
        { "gridshot", "100 puntos por cada objetivo." },
        { "flick", "100 puntos por objetivo, más hasta 150 si aciertas rápido." },
        { "spidershot", "100 puntos por objetivo." },
        { "microshot", "100 puntos, más hasta 100 si aciertas antes de que se encoja." },
        { "tracking", "100 puntos por cada segundo con la mira encima del objetivo." },
        { "strafe", "100 puntos por cada segundo con la mira encima del objetivo." },
        { "reflejos", "Hasta 1.000 puntos por ronda según tu tiempo. Adelantarte resta 200." },
        { "galeria", "100 al cuerpo, 200 a la cabeza y −250 si le das a un civil." },
        { "supervivencia", "100 puntos más 10 por cada nivel alcanzado." },
        { "lluvia", "100 puntos, más hasta 100 si lo rompes cuando aún está arriba." },
        { "duelo", "25 por golpe, 100 por eliminación y 150 si es a la cabeza." },
        { "radar", "100 puntos, más hasta 150 si aciertas rápido." },
    };

    // Cómo termina cada modo: por tiempo, por vidas o por rondas
    static string ComoTermina(InfoModo m)
    {
        ModoBase prueba = m.crear();   // Crear un modo no hace nada en pantalla, solo sirve para preguntarle cosas
        if (prueba.PorTiempo) return "Por tiempo";
        return m.id == "reflejos" ? "10 rondas" : "Hasta perder 3 vidas";
    }

    // =====================================================================
    // INICIO
    // =====================================================================

    Text inicioSaludo, inicioFecha, heroRotulo, heroNombre, heroMeta, heroRecord;
    Miniatura heroMiniatura;
    InfoModo heroModo;
    readonly Text[] inicioValores = new Text[4];
    readonly Text[] inicioDetalles = new Text[4];
    PanelGrafico inicioActividad;
    RectTransform inicioRecientes;

    void ConstruirInicio(RectTransform r)
    {
        inicioSaludo = T(r, "", Estilo.Seminegrita, 34, Estilo.Texto);
        FilaH(inicioSaludo.rectTransform, 0f, 0f, 0f, 42f);
        inicioFecha = T(r, "", Estilo.Regular, 17, Estilo.TextoSec);
        FilaH(inicioFecha.rectTransform, 0f, 0f, 44f, 24f);

        // ---- Bloque principal: seguir entrenando ----
        Image hero = Img(r, Estilo.Panel, "Hero");
        FilaH(hero.rectTransform, 0f, 0f, 96f, 236f);
        RectTransform rh = hero.rectTransform;

        heroRotulo = Rotulo(rh, "Continuar entrenando");
        TL(heroRotulo.rectTransform, 36f, 30f, 400f, 18f);
        heroNombre = T(rh, "", Estilo.Seminegrita, 40, Estilo.Texto);
        TL(heroNombre.rectTransform, 34f, 52f, 600f, 50f);
        heroMeta = T(rh, "", Estilo.Regular, 17, Estilo.TextoSec);
        TL(heroMeta.rectTransform, 36f, 106f, 600f, 24f);
        heroRecord = T(rh, "", Estilo.Regular, 17, Estilo.TextoSec);
        TL(heroRecord.rectTransform, 36f, 132f, 600f, 24f);

        Elemento jugar = BotonPrimario(rh, "Jugar", () => { if (heroModo != null) juego.ElegirModo(heroModo); });
        TL((RectTransform)jugar.transform, 36f, 168f, 170f, 44f);
        Elemento otro = BotonSecundario(rh, "Elegir otro ejercicio", () => IrA(Seccion.Entrenar));
        TL((RectTransform)otro.transform, 222f, 168f, 220f, 44f);

        // A la derecha, el dibujo del modo dentro de un visor
        RectTransform visor = N("Visor", rh);
        visor.anchorMin = new Vector2(0.56f, 0f);
        visor.anchorMax = new Vector2(1f, 1f);
        visor.offsetMin = new Vector2(0f, 20f);
        visor.offsetMax = new Vector2(-20f, -20f);
        Image fondoVisor = Img(visor, Estilo.ConAlfa(Estilo.Fondo, 0.6f), "FondoVisor");
        Estirar(fondoVisor.rectTransform);
        heroMiniatura = N("Miniatura", visor).gameObject.AddComponent<Miniatura>();
        Llenar(heroMiniatura.rectTransform, 24f, 18f, 24f, 18f);
        heroMiniatura.raycastTarget = false;
        heroMiniatura.conFondo = true;
        Marco esquinas = N("Esquinas", visor).gameObject.AddComponent<Marco>();
        Estirar(esquinas.rectTransform);
        esquinas.soloEsquinas = true;
        esquinas.grosor = 2f;
        esquinas.color = Estilo.ConAlfa(Estilo.Acento, 0.7f);
        esquinas.raycastTarget = false;

        // ---- Franja con números de los últimos 7 días ----
        Text rotSemana = Rotulo(r, "Últimos 7 días");
        FilaH(rotSemana.rectTransform, 0f, 0f, 360f, 18f);
        string[] nombres = { "Partidas", "Tiempo entrenado", "Precisión media", "Récords batidos" };
        for (int i = 0; i < 4; i++)
        {
            RectTransform col = N("Dato", r);
            Rango(col, i / 4f, (i + 1) / 4f, 386f, 74f, i == 0 ? 0f : 28f, 0f);
            if (i > 0)
            {
                Image sep = Img(r, Estilo.Linea, "Separador");
                sep.rectTransform.anchorMin = sep.rectTransform.anchorMax = new Vector2(i / 4f, 1f);
                sep.rectTransform.pivot = new Vector2(0.5f, 1f);
                sep.rectTransform.sizeDelta = new Vector2(1f, 62f);
                sep.rectTransform.anchoredPosition = new Vector2(0f, -392f);
            }
            Text n = T(col, nombres[i], Estilo.Regular, 15, Estilo.TextoSec);
            FilaH(n.rectTransform, 0f, 0f, 0f, 20f);
            inicioValores[i] = T(col, "–", Estilo.Condensada, 36, Estilo.Texto);
            FilaH(inicioValores[i].rectTransform, 0f, 0f, 20f, 42f);
            inicioDetalles[i] = T(col, "", Estilo.Regular, 14, Estilo.TextoTer);
            FilaH(inicioDetalles[i].rectTransform, 0f, 0f, 60f, 18f);
        }

        // ---- Abajo a la izquierda: actividad de los últimos 14 días ----
        RectTransform izq = N("Actividad", r);
        Bloque(izq, 0f, 0.58f, 492f, 0f, 0f, 24f);
        Text rotAct = Rotulo(izq, "Actividad · últimos 14 días");
        FilaH(rotAct.rectTransform, 0f, 0f, 0f, 18f);
        inicioActividad = PanelGrafico.Crear(izq, false);
        Llenar((RectTransform)inicioActividad.transform, 0f, 26f, 0f, 0f);

        // ---- Abajo a la derecha: partidas recientes ----
        RectTransform der = N("Recientes", r);
        Bloque(der, 0.58f, 1f, 492f, 0f, 24f, 0f);
        Text rotRec = Rotulo(der, "Partidas recientes");
        FilaH(rotRec.rectTransform, 0f, 0f, 0f, 18f);
        Elemento verTodo = BotonTexto(der, "Ver historial", () => IrA(Seccion.Historial), 15, TextAnchor.MiddleRight);
        TR((RectTransform)verTodo.transform, 0f, -4f, 140f, 24f);
        inicioRecientes = N("Filas", der);
        Llenar(inicioRecientes, 0f, 30f, 0f, 0f);

        refrescar[Seccion.Inicio] = RefrescarInicio;
    }

    void RefrescarInicio()
    {
        DateTime hoy = DateTime.Now;
        inicioSaludo.text = "Hola, " + Historial.Nombre;
        string dia = Estilo.DiaSemana(hoy);
        inicioFecha.text = char.ToUpper(dia[0]) + dia.Substring(1) + " " + Estilo.FechaCorta(hoy) +
                           (Historial.Cantidad == 0 ? ". Juega tu primera partida para empezar a ver tu progreso." : ". Listo para entrenar.");

        // Bloque principal: el último modo jugado o, si no hay ninguno, Gridshot
        Sesion ultima = Historial.Ultima;
        heroModo = ultima != null ? Info(ultima.modo) : null;
        if (heroModo == null) heroModo = Juego.Modos[0];
        heroMiniatura.Mostrar(heroModo.id, Estilo.Acento);
        heroNombre.text = heroModo.nombre;
        if (ultima != null && ultima.modo == heroModo.id)
        {
            heroRotulo.text = "CONTINUAR ENTRENANDO";
            heroMeta.text = heroModo.categoria + "  ·  " + Configuracion.NombresDificultad[ultima.dificultad] +
                            "  ·  última partida " + Estilo.Hace(ultima.Fecha) + ": " + Estilo.Num(ultima.puntaje) + " puntos";
            int mejor = Records.MejorPuntaje(heroModo.id, ultima.dificultad);
            heroRecord.text = "Récord " + Estilo.Num(mejor) + "  ·  " + Records.PartidasTotales(heroModo.id) + " partidas en este modo";
        }
        else
        {
            heroRotulo.text = "EMPIEZA AQUÍ";
            heroMeta.text = "El ejercicio clásico para calentar: tres objetivos en una cuadrícula.";
            heroRecord.text = "Dura " + Configuracion.Duracion + " segundos. Puedes cambiarlo en Entrenar.";
        }

        // Números de la semana (todos salen del historial real)
        List<Sesion> semana = Historial.Filtrar(null, -1, hoy.AddDays(-7));
        float tiempo = 0f; int aciertos = 0, disparos = 0, records = 0;
        foreach (Sesion s in semana)
        {
            tiempo += s.duracion;
            aciertos += s.aciertos;
            disparos += s.disparos;
            if (s.record) records++;
        }
        inicioValores[0].text = semana.Count.ToString();
        inicioDetalles[0].text = Historial.Cantidad + " en total";
        inicioValores[1].text = semana.Count > 0 ? Estilo.Duracion(tiempo) : "–";
        inicioDetalles[1].text = "sumando todas las partidas";
        inicioValores[2].text = disparos > 0 ? Estilo.Pct(aciertos / (float)disparos) : "–";
        inicioDetalles[2].text = disparos > 0 ? Estilo.Num(aciertos) + " de " + Estilo.Num(disparos) + " disparos" : "sin disparos esta semana";
        inicioValores[3].text = records.ToString();
        inicioDetalles[3].text = "mejores puntajes nuevos";

        // Actividad: partidas por día en los últimos 14 días
        DatosGrafico d = new DatosGrafico { barras = true, minimo = 1, pasoMinimo = 1f };
        DateTime primerDia = hoy.Date.AddDays(-13);
        int[] porDia = new int[14];
        foreach (Sesion s in Historial.Filtrar(null, -1, primerDia))
        {
            int i = (s.Fecha.Date - primerDia).Days;
            if (i >= 0 && i < 14) porDia[i]++;
        }
        for (int i = 0; i < 14; i++)
        {
            DateTime f = primerDia.AddDays(i);
            d.valores.Add(porDia[i]);
            d.etiquetasX.Add(i == 13 ? "Hoy" : Estilo.FechaCorta(f));
        }
        d.destacado = 13;
        d.formatoY = v => Mathf.RoundToInt(v).ToString();
        d.tituloTooltip = i => i == 13 ? "Hoy" : Estilo.DiaSemana(primerDia.AddDays(i)) + " " + Estilo.FechaCorta(primerDia.AddDays(i));
        d.valorTooltip = i => porDia[i] == 1 ? "1 partida" : porDia[i] + " partidas";
        d.textoVacio = "Sin partidas en los últimos 14 días";
        d.detalleVacio = "Cada partida que juegues aparecerá aquí como una barra por día.";
        inicioActividad.Mostrar(d);

        // Partidas recientes
        foreach (Transform hijo in inicioRecientes) Destroy(hijo.gameObject);
        List<Sesion> todas = Historial.Todas;
        if (todas.Count == 0)
        {
            Text vacio = T(inicioRecientes, "Aquí verás tus últimas partidas.", Estilo.Regular, 17, Estilo.TextoTer, TextAnchor.UpperLeft);
            FilaH(vacio.rectTransform, 0f, 0f, 12f, 24f);
            return;
        }
        int filas = Mathf.Min(6, todas.Count);
        for (int k = 0; k < filas; k++)
        {
            Sesion s = todas[todas.Count - 1 - k];
            InfoModo m = Info(s.modo);
            float y = k * 50f;
            Elemento fila = CrearElemento(inicioRecientes, "Fila");
            FilaH((RectTransform)fila.transform, 0f, 0f, y, 50f);
            fila.fondoHover = Estilo.ConAlfa(Estilo.PanelAlto, 0.6f);
            string id = s.modo;
            fila.alClic = () => { seleccionEntrenar = id; IrA(Seccion.Entrenar); };
            Image marca = Img(fila.transform, Estilo.ColorCategoria(m != null ? m.categoria : ""), "Marca");
            LeftMid(marca.rectTransform, 0f, 3f, 22f);
            Text nombre = T(fila.transform, NombreModo(s.modo), Estilo.Media, 17, Estilo.Texto);
            Rango(nombre.rectTransform, 0f, 1f, 6f, 22f, 16f, 160f);
            Text cuando = T(fila.transform, Estilo.Hace(s.Fecha) + "  ·  " + Configuracion.NombresDificultad[s.dificultad], Estilo.Regular, 14, Estilo.TextoTer);
            Rango(cuando.rectTransform, 0f, 1f, 27f, 18f, 16f, 160f);
            Text puntos = T(fila.transform, Estilo.Num(s.puntaje), Estilo.Condensada, 22, s.record ? Estilo.Acento : Estilo.Texto, TextAnchor.MiddleRight);
            RightMid(puntos.rectTransform, 8f, 150f, 26f);
            puntos.rectTransform.anchoredPosition = new Vector2(-8f, 6f);
            Text prec = T(fila.transform, s.disparos > 0 || s.precision > 0f ? Estilo.Pct(s.precision) : "", Estilo.Regular, 13, Estilo.TextoTer, TextAnchor.MiddleRight);
            RightMid(prec.rectTransform, 8f, 150f, 18f);
            prec.rectTransform.anchoredPosition = new Vector2(-8f, -13f);
            if (k < filas - 1) Divisor(fila.transform, 49f);
        }
    }

    // =====================================================================
    // ENTRENAR (biblioteca de ejercicios)
    // =====================================================================

    string seleccionEntrenar;
    readonly Dictionary<string, Elemento> filasEntrenar = new Dictionary<string, Elemento>();
    readonly Dictionary<string, Text> recordsEntrenar = new Dictionary<string, Text>();
    Miniatura detMiniatura;
    Text detCategoria, detNombre, detMeta, detDescripcion, detPuntuacion, detNotaDuracion;
    readonly Text[] detValores = new Text[4];
    Image detMarca;
    PanelGrafico detGrafico;
    Segmentado detDificultad, detDuracion;

    void ConstruirEntrenar(RectTransform r)
    {
        Encabezado(r, "Entrenar", Juego.Modos.Count + " ejercicios en " + Estilo.OrdenCategorias.Length + " categorías. Elige uno para ver sus detalles.");

        // ---- Lista a la izquierda, agrupada por categoría ----
        RectTransform columna = N("ColumnaLista", r);
        columna.anchorMin = new Vector2(0f, 0f);
        columna.anchorMax = new Vector2(0f, 1f);
        columna.pivot = new Vector2(0f, 1f);
        columna.offsetMin = new Vector2(0f, 0f);
        columna.offsetMax = new Vector2(470f, -96f);
        RectTransform lista = CrearLista(columna, out ScrollRect _, out RectTransform vista);
        Estirar(vista);

        float y = 0f;
        foreach (string categoria in Estilo.OrdenCategorias)
        {
            List<InfoModo> modos = Juego.Modos.FindAll(m => m.categoria == categoria);
            if (modos.Count == 0) continue;

            Image tic = Img(lista, Estilo.ColorCategoria(categoria), "Tic");
            TL(tic.rectTransform, 0f, y + 14f, 10f, 2f);
            Text cab = Rotulo(lista, categoria);
            TL(cab.rectTransform, 18f, y + 6f, 300f, 18f);
            y += 32f;

            foreach (InfoModo m in modos)
            {
                y = FilaEjercicio(lista, m, y);
            }
            y += 10f;
        }
        AlturaLista(lista, y);

        // ---- Detalle a la derecha ----
        RectTransform det = N("Detalle", r);
        Llenar(det, 510f, 96f, 0f, 0f);

        Image vistaPrevia = Img(det, Estilo.Panel, "VistaPrevia");
        FilaH(vistaPrevia.rectTransform, 0f, 0f, 0f, 220f);
        detMiniatura = N("Miniatura", vistaPrevia.transform).gameObject.AddComponent<Miniatura>();
        Llenar(detMiniatura.rectTransform, 40f, 26f, 40f, 26f);
        detMiniatura.conFondo = true;
        detMiniatura.raycastTarget = false;
        Marco esquinas = N("Esquinas", vistaPrevia.transform).gameObject.AddComponent<Marco>();
        Llenar(esquinas.rectTransform, 14f, 14f, 14f, 14f);
        esquinas.soloEsquinas = true;
        esquinas.grosor = 2f;
        esquinas.color = Estilo.ConAlfa(Estilo.Acento, 0.6f);
        esquinas.raycastTarget = false;
        detMarca = Img(vistaPrevia.transform, Estilo.TextoSec, "Marca");
        TL(detMarca.rectTransform, 30f, 32f, 10f, 2f);
        detCategoria = Rotulo(vistaPrevia.transform, "");
        TL(detCategoria.rectTransform, 48f, 24f, 300f, 18f);

        detNombre = T(det, "", Estilo.Seminegrita, 38, Estilo.Texto);
        FilaH(detNombre.rectTransform, 0f, 0f, 240f, 46f);
        detMeta = T(det, "", Estilo.Regular, 16, Estilo.TextoSec);
        FilaH(detMeta.rectTransform, 0f, 0f, 288f, 22f);
        detDescripcion = T(det, "", Estilo.Regular, 18, Estilo.Texto, TextAnchor.UpperLeft, true);
        Rango(detDescripcion.rectTransform, 0f, 0.75f, 320f, 50f);
        detPuntuacion = T(det, "", Estilo.Regular, 16, Estilo.TextoTer, TextAnchor.UpperLeft, true);
        Rango(detPuntuacion.rectTransform, 0f, 0.75f, 372f, 24f);

        string[] nombres = { "Récord", "Última", "Promedio (10)", "Partidas" };
        for (int i = 0; i < 4; i++)
        {
            RectTransform col = N("Dato", det);
            Rango(col, i / 4f, (i + 1) / 4f, 410f, 60f, i == 0 ? 0f : 24f, 0f);
            if (i > 0)
            {
                Image sep = Img(det, Estilo.Linea, "Separador");
                sep.rectTransform.anchorMin = sep.rectTransform.anchorMax = new Vector2(i / 4f, 1f);
                sep.rectTransform.pivot = new Vector2(0.5f, 1f);
                sep.rectTransform.sizeDelta = new Vector2(1f, 50f);
                sep.rectTransform.anchoredPosition = new Vector2(0f, -414f);
            }
            Text n = T(col, nombres[i], Estilo.Regular, 14, Estilo.TextoSec);
            FilaH(n.rectTransform, 0f, 0f, 0f, 18f);
            detValores[i] = T(col, "–", Estilo.Condensada, 30, Estilo.Texto);
            FilaH(detValores[i].rectTransform, 0f, 0f, 20f, 36f);
        }

        Text rotGraf = Rotulo(det, "Tus últimas 10 partidas en esta dificultad");
        FilaH(rotGraf.rectTransform, 0f, 0f, 490f, 18f);
        detGrafico = PanelGrafico.Crear(det, true);
        FilaH((RectTransform)detGrafico.transform, 0f, 0f, 514f, 56f);

        // ---- Controles abajo: dificultad, duración y botón ----
        RectTransform abajo = N("Controles", det);
        abajo.anchorMin = new Vector2(0f, 0f);
        abajo.anchorMax = new Vector2(1f, 0f);
        abajo.pivot = new Vector2(0.5f, 0f);
        abajo.offsetMin = new Vector2(0f, 0f);
        abajo.offsetMax = new Vector2(0f, 150f);
        Image linea = Img(abajo, Estilo.Linea, "Linea");
        FilaH(linea.rectTransform, 0f, 0f, 0f, 1f);

        Text rotDif = Rotulo(abajo, "Dificultad");
        TL(rotDif.rectTransform, 0f, 18f, 200f, 18f);
        detDificultad = CrearSegmentado(abajo, Configuracion.NombresDificultad, i => { Configuracion.Dificultad = i; RefrescarDetalle(); });
        TL(detDificultad.raiz, 0f, 42f, 300f, 38f);

        Text rotDur = Rotulo(abajo, "Duración");
        TL(rotDur.rectTransform, 324f, 18f, 200f, 18f);
        detDuracion = CrearSegmentado(abajo, new[] { "30 s", "60 s", "90 s" }, i => Configuracion.IndiceDuracion = i);
        TL(detDuracion.raiz, 324f, 42f, 220f, 38f);
        detNotaDuracion = T(abajo, "", Estilo.Regular, 14, Estilo.TextoTer);
        TL(detNotaDuracion.rectTransform, 324f, 84f, 320f, 18f);

        Elemento comenzar = BotonPrimario(abajo, "Comenzar", ComenzarSeleccionado, 19);
        BL((RectTransform)comenzar.transform, 0f, 0f, 240f, 50f);
        Text pista = T(abajo, "o presiona Enter", Estilo.Regular, 15, Estilo.TextoTer);
        BL(pista.rectTransform, 258f, 0f, 200f, 50f);

        refrescar[Seccion.Entrenar] = RefrescarEntrenar;
    }

    // Una fila de la lista: marca de color, miniatura, nombre, categoría y récord
    float FilaEjercicio(RectTransform lista, InfoModo m, float y)
    {
        Elemento fila = CrearElemento(lista, m.nombre);
        FilaH((RectTransform)fila.transform, 0f, 0f, y, 58f);
        fila.fondoHover = Estilo.ConAlfa(Estilo.PanelAlto, 0.55f);
        fila.fondoSeleccionado = Estilo.PanelAlto;
        fila.textoNormal = Estilo.Texto;
        fila.textoHover = fila.textoSeleccionado = Estilo.Texto;
        Image barra = Img(fila.transform, Estilo.Acento, "Barra");
        barra.rectTransform.anchorMin = new Vector2(0f, 0f);
        barra.rectTransform.anchorMax = new Vector2(0f, 1f);
        barra.rectTransform.pivot = new Vector2(0f, 0.5f);
        barra.rectTransform.sizeDelta = new Vector2(3f, 0f);
        fila.barra = barra;

        Miniatura mini = N("Mini", fila.transform).gameObject.AddComponent<Miniatura>();
        LeftMid(mini.rectTransform, 16f, 54f, 40f);
        mini.raycastTarget = false;
        mini.tenue = Estilo.ConAlfa(Estilo.TextoSec, 0.45f);
        mini.Mostrar(m.id, Estilo.ColorCategoria(m.categoria));

        Text nombre = T(fila.transform, m.nombre, Estilo.Media, 18, Estilo.Texto);
        Rango(nombre.rectTransform, 0f, 1f, 9f, 22f, 86f, 110f);
        Text sub = T(fila.transform, ComoTermina(m), Estilo.Regular, 14, Estilo.TextoTer);
        Rango(sub.rectTransform, 0f, 1f, 31f, 18f, 86f, 110f);
        Text rec = T(fila.transform, "", Estilo.Condensada, 20, Estilo.TextoSec, TextAnchor.MiddleRight);
        RightMid(rec.rectTransform, 14f, 100f, 24f);

        string id = m.id;
        fila.alClic = () => { seleccionEntrenar = id; RefrescarEntrenar(); };
        fila.alDobleClic = () => { seleccionEntrenar = id; RefrescarEntrenar(); ComenzarSeleccionado(); };
        filasEntrenar[id] = fila;
        recordsEntrenar[id] = rec;
        return y + 60f;
    }

    void RefrescarEntrenar()
    {
        if (seleccionEntrenar == null || Info(seleccionEntrenar) == null)
            seleccionEntrenar = Historial.Ultima != null ? Historial.Ultima.modo : Juego.Modos[0].id;
        if (Info(seleccionEntrenar) == null) seleccionEntrenar = Juego.Modos[0].id;

        int dif = Configuracion.Dificultad;
        foreach (var par in filasEntrenar)
        {
            par.Value.seleccionado = par.Key == seleccionEntrenar;
            int mejor = Records.MejorPuntaje(par.Key, dif);
            recordsEntrenar[par.Key].text = mejor > 0 ? Estilo.Num(mejor) : "–";
        }
        RefrescarDetalle();
    }

    void RefrescarDetalle()
    {
        InfoModo m = Info(seleccionEntrenar);
        if (m == null) return;
        int dif = Configuracion.Dificultad;
        Color colorCat = Estilo.ColorCategoria(m.categoria);

        detMiniatura.Mostrar(m.id, Estilo.Acento);
        detMarca.color = colorCat;
        detCategoria.text = m.categoria.ToUpper();
        detNombre.text = m.nombre;
        string termina = ComoTermina(m);
        detMeta.text = m.categoria + "  ·  " + termina + (m.id == "duelo" ? "  ·  con movimiento (WASD y salto)" : m.id == "tracking" || m.id == "strafe" ? "  ·  mantén el clic" : "");
        detDescripcion.text = m.descripcion;
        detPuntuacion.text = comoSePuntua.TryGetValue(m.id, out string p) ? "Puntuación: " + p : "";

        // Datos reales de esta dificultad
        List<Sesion> lista = Historial.Filtrar(m.id, dif);
        int mejor = Records.MejorPuntaje(m.id, dif);
        detValores[0].text = mejor > 0 ? Estilo.Num(mejor) : "–";
        detValores[0].color = mejor > 0 ? Estilo.Acento : Estilo.Texto;
        detValores[1].text = lista.Count > 0 ? Estilo.Num(lista[lista.Count - 1].puntaje) : "–";
        int desde = Mathf.Max(0, lista.Count - 10);
        float suma = 0f;
        for (int i = desde; i < lista.Count; i++) suma += lista[i].puntaje;
        detValores[2].text = lista.Count > 0 ? Estilo.Num(Mathf.RoundToInt(suma / (lista.Count - desde))) : "–";
        detValores[3].text = Records.Partidas(m.id, dif).ToString();

        DatosGrafico d = new DatosGrafico { minimo = 2 };
        for (int i = desde; i < lista.Count; i++) d.valores.Add(lista[i].puntaje);
        d.destacado = d.valores.Count - 1;
        d.textoVacio = lista.Count == 1 ? "Juega una vez más para ver tu tendencia" : "Aún no has jugado este modo en " + Configuracion.NombresDificultad[dif];
        detGrafico.grafico.colorLinea = Estilo.TextoSec;
        detGrafico.Mostrar(d);

        detDificultad.Marcar(dif);
        detDuracion.Marcar(Configuracion.IndiceDuracion);
        bool porTiempo = termina == "Por tiempo";
        detDuracion.Habilitar(porTiempo);
        detNotaDuracion.text = porTiempo ? "" : "Este modo no usa el tiempo: termina por " + (m.id == "reflejos" ? "rondas." : "vidas.");
    }

    void ComenzarSeleccionado()
    {
        InfoModo m = Info(seleccionEntrenar);
        if (m != null) juego.ElegirModo(m);
    }
}
