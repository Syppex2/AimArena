using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ¿QUÉ ES ESTO?
// Los gráficos de las estadísticas, hechos desde cero (Unity no trae gráficos).
// Hay dos piezas:
//   Grafico      -> DIBUJA: la cuadrícula, la línea (o las barras), los puntos, el promedio
//                   y la línea escalonada del récord.
//   PanelGrafico -> ORGANIZA: los números de los ejes, la leyenda, el cuadrito con datos (tooltip)
//                   que aparece al pasar el mouse, y el mensaje cuando todavía no hay datos.
//
// Los valores se pasan a "coordenadas normalizadas" (de 0 a 1): 0 es el borde izquierdo o inferior
// del gráfico y 1 el derecho o superior. Así el gráfico funciona con cualquier tamaño.
public class Grafico : MaskableGraphic
{
    public readonly List<float> valores = new List<float>();
    public readonly List<float> serie2 = new List<float>();
    public readonly List<float> marcasY = new List<float>();
    public float min = 0f, max = 1f;
    public float referencia = float.NaN;
    public int destacado = -1, hover = -1;
    public float progreso = 1f;
    public bool barras, compacto;

    public Color colorLinea = Estilo.Texto;
    public Color colorAcento = Estilo.Acento;
    public Color colorSerie2 = Estilo.Acento;
    public Color colorReferencia = Estilo.TextoTer;
    public Color colorCuadricula = Estilo.Linea;
    public Color colorBarra = Estilo.LineaFuerte;

    public float NormX(int i)
    {
        int n = valores.Count;
        if (barras) return n == 0 ? 0.5f : (i + 0.5f) / n;
        return n <= 1 ? 0.5f : i / (float)(n - 1);
    }

    public float NormY(float v) => max > min ? Mathf.Clamp01((v - min) / (max - min)) : 0.5f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        float w = r.width, h = r.height;
        if (w <= 1f || h <= 1f) return;

        if (valores.Count == 0) return;   // Sin datos no se dibuja nada (el panel muestra su mensaje)

        Color32 cuad = colorCuadricula;
        foreach (float m in marcasY)
        {
            float y = r.yMin + NormY(m) * h;
            Malla.Rect(vh, r.xMin, y, r.xMax, y + 1f, cuad);
        }
        if (!compacto) Malla.Rect(vh, r.xMin, r.yMin, r.xMax, r.yMin + 1f, (Color32)Estilo.LineaFuerte);

        int n = valores.Count;
        if (n == 0) return;
        float avance = 1f - Mathf.Pow(1f - Mathf.Clamp01(progreso), 3f);

        if (barras)
        {
            float slot = w / n;
            float ancho = Mathf.Min(slot * 0.55f, 22f);
            for (int i = 0; i < n; i++)
            {
                float x = r.xMin + NormX(i) * w;
                float alto = NormY(valores[i]) * h * avance;
                if (valores[i] > 0f) alto = Mathf.Max(alto, 2f);
                Color col = i == destacado ? colorAcento : i == hover ? Estilo.TextoSec : colorBarra;
                Malla.Rect(vh, x - ancho * 0.5f, r.yMin, x + ancho * 0.5f, r.yMin + alto, col);
            }
            return;
        }

        Vector2[] p = new Vector2[n];
        for (int i = 0; i < n; i++) p[i] = new Vector2(r.xMin + NormX(i) * w, r.yMin + NormY(valores[i]) * h);
        float limite = r.xMin + avance * w + 0.5f;

        // Relleno suave bajo la línea
        Color32 arriba = Estilo.ConAlfa(colorLinea, compacto ? 0.08f : 0.10f), abajo = Estilo.ConAlfa(colorLinea, 0f);
        for (int i = 0; i < n - 1; i++)
        {
            if (p[i].x > limite) break;
            Vector2 b = p[i + 1];
            if (b.x > limite) b = Vector2.Lerp(p[i], p[i + 1], (limite - p[i].x) / (p[i + 1].x - p[i].x));
            Malla.Quad(vh, new Vector2(p[i].x, r.yMin), p[i], b, new Vector2(b.x, r.yMin), abajo, arriba, arriba, abajo);
        }

        // Línea de referencia (promedio)
        if (!float.IsNaN(referencia))
        {
            float y = r.yMin + NormY(referencia) * h;
            Malla.LineaPunteada(vh, new Vector2(r.xMin, y), new Vector2(r.xMax, y), 1.2f, 5f, 5f, colorReferencia);
        }

        // Serie escalonada: evolución del récord personal
        if (serie2.Count == n && n > 1)
        {
            Color32 c2 = Estilo.ConAlfa(colorSerie2, 0.75f);
            for (int i = 0; i < n - 1; i++)
            {
                if (p[i].x > limite) break;
                float y0 = r.yMin + NormY(serie2[i]) * h, y1 = r.yMin + NormY(serie2[i + 1]) * h;
                float x1 = Mathf.Min(p[i + 1].x, limite);
                Malla.LineaPunteada(vh, new Vector2(p[i].x, y0), new Vector2(x1, y0), 1.5f, 4f, 3f, c2);
                if (p[i + 1].x <= limite && Mathf.Abs(y1 - y0) > 0.5f) Malla.Linea(vh, new Vector2(x1, y0), new Vector2(x1, y1), 1.5f, c2);
            }
        }

        // Línea principal
        float grosor = compacto ? 1.8f : 2.4f;
        for (int i = 0; i < n - 1; i++)
        {
            if (p[i].x > limite) break;
            Vector2 b = p[i + 1];
            if (b.x > limite) b = Vector2.Lerp(p[i], p[i + 1], (limite - p[i].x) / (p[i + 1].x - p[i].x));
            Malla.Linea(vh, p[i], b, grosor, colorLinea);
        }

        // Guía vertical del cursor
        if (hover >= 0 && hover < n)
            Malla.Rect(vh, p[hover].x - 0.5f, r.yMin, p[hover].x + 0.5f, r.yMax, (Color32)Estilo.ConAlfa(Estilo.Texto, 0.18f));

        // Puntos
        for (int i = 0; i < n; i++)
        {
            if (p[i].x > limite) break;
            if (i == destacado)
            {
                Malla.Anillo(vh, p[i], 8f, 1.5f, colorAcento, 24);
                Malla.Circulo(vh, p[i], 4.5f, colorAcento, 16);
            }
            else if (i == hover)
            {
                Malla.Circulo(vh, p[i], 5.5f, colorLinea, 16);
                Malla.Circulo(vh, p[i], 3f, (Color32)Estilo.Fondo, 12);
            }
            else if (!compacto && n <= 40)
            {
                Malla.Circulo(vh, p[i], 3f, colorLinea, 12);
            }
        }
    }
}

// Datos que recibe un gráfico
public class DatosGrafico
{
    public List<float> valores = new List<float>();
    public List<string> etiquetasX = new List<string>();
    public Func<int, string> tituloTooltip;
    public Func<int, string> valorTooltip;
    public Func<float, string> formatoY = v => Estilo.Num(Mathf.RoundToInt(v));
    public int destacado = -1;
    public List<float> serie2;
    public float referencia = float.NaN;
    public bool barras;
    public bool desdeCero;
    public float minFijo = float.NaN, maxFijo = float.NaN;
    public int minimo = 2;                 // Datos mínimos para dibujar
    public float pasoMinimo;               // Para contar cosas enteras (partidas, aciertos): que la escala no use decimales
    public string textoVacio = "Aún no hay datos";
    public string detalleVacio = "";
    public List<KeyValuePair<string, Color>> leyenda = new List<KeyValuePair<string, Color>>();
}

// Gráfico completo: ejes con etiquetas, leyenda, tooltip al pasar el cursor,
// estado vacío y animación al cargar. Todo se ubica con anclas relativas,
// así se adapta a cualquier resolución.
public class PanelGrafico : MonoBehaviour
{
    public Grafico grafico;
    RectTransform area;
    readonly List<Text> etiquetasY = new List<Text>();
    readonly List<Text> etiquetasX = new List<Text>();
    RectTransform tooltip, leyenda;
    Text tooltipTitulo, tooltipValor;
    GameObject vacio;
    Text vacioTitulo, vacioDetalle;
    DatosGrafico datos;
    bool compacto;
    float tiempo = 10f;

    public static PanelGrafico Crear(Transform padre, bool compacto)
    {
        Estilo.Cargar();
        GameObject go = new GameObject("Grafico", typeof(RectTransform));
        go.transform.SetParent(padre, false);
        PanelGrafico pg = go.AddComponent<PanelGrafico>();
        pg.compacto = compacto;
        pg.Construir();
        return pg;
    }

    void Construir()
    {
        GameObject a = new GameObject("Area", typeof(RectTransform), typeof(CanvasRenderer));
        a.transform.SetParent(transform, false);
        area = (RectTransform)a.transform;
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = compacto ? Vector2.zero : new Vector2(64f, 34f);
        area.offsetMax = compacto ? Vector2.zero : new Vector2(-8f, -36f);
        grafico = a.AddComponent<Grafico>();
        grafico.compacto = compacto;
        grafico.raycastTarget = false;

        if (!compacto)
        {
            for (int i = 0; i < 6; i++) etiquetasY.Add(Etiqueta(area, TextAnchor.MiddleRight));
            for (int i = 0; i < 8; i++) etiquetasX.Add(Etiqueta(area, TextAnchor.UpperCenter));

            leyenda = Nuevo("Leyenda", transform);
            leyenda.anchorMin = new Vector2(0f, 1f);
            leyenda.anchorMax = new Vector2(1f, 1f);
            leyenda.pivot = new Vector2(1f, 1f);
            leyenda.offsetMin = new Vector2(64f, -26f);
            leyenda.offsetMax = new Vector2(-8f, 0f);

            tooltip = Nuevo("Tooltip", area);
            tooltip.sizeDelta = new Vector2(200f, 58f);
            Image fondo = tooltip.gameObject.AddComponent<Image>();
            fondo.color = Estilo.PanelAlto;
            fondo.raycastTarget = false;
            Marco borde = Nuevo("Borde", tooltip).gameObject.AddComponent<Marco>();
            Estirar(borde.rectTransform);
            borde.color = Estilo.LineaFuerte;
            borde.raycastTarget = false;
            tooltipTitulo = Texto(tooltip, Estilo.Regular, 15, Estilo.TextoSec, TextAnchor.UpperLeft);
            tooltipTitulo.rectTransform.offsetMin = new Vector2(12f, 8f);
            tooltipTitulo.rectTransform.offsetMax = new Vector2(-12f, -8f);
            tooltipValor = Texto(tooltip, Estilo.Seminegrita, 19, Estilo.Texto, TextAnchor.LowerLeft);
            tooltipValor.rectTransform.offsetMin = new Vector2(12f, 8f);
            tooltipValor.rectTransform.offsetMax = new Vector2(-12f, -8f);
            tooltip.gameObject.SetActive(false);
        }

        vacio = Nuevo("Vacio", transform).gameObject;
        Estirar((RectTransform)vacio.transform);
        Icono ic = Nuevo("Icono", vacio.transform).gameObject.AddComponent<Icono>();
        ic.tipo = Icono.Tipo.Estadisticas;
        ic.color = Estilo.TextoTer;
        ic.raycastTarget = false;
        RectTransform rIc = ic.rectTransform;
        rIc.anchorMin = rIc.anchorMax = new Vector2(0.5f, 0.5f);
        rIc.sizeDelta = compacto ? new Vector2(18f, 18f) : new Vector2(30f, 30f);
        rIc.anchoredPosition = compacto ? new Vector2(0f, 10f) : new Vector2(0f, 34f);
        vacioTitulo = Texto(vacio.transform, Estilo.Media, compacto ? 15 : 19, Estilo.TextoSec, TextAnchor.MiddleCenter);
        vacioTitulo.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        vacioTitulo.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        vacioTitulo.rectTransform.sizeDelta = new Vector2(-24f, 28f);
        vacioTitulo.rectTransform.anchoredPosition = compacto ? new Vector2(0f, -10f) : new Vector2(0f, 0f);
        vacioDetalle = Texto(vacio.transform, Estilo.Regular, 16, Estilo.TextoTer, TextAnchor.UpperCenter);
        vacioDetalle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        vacioDetalle.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        vacioDetalle.rectTransform.sizeDelta = new Vector2(-80f, 48f);
        vacioDetalle.rectTransform.anchoredPosition = new Vector2(0f, -36f);
        vacio.SetActive(false);
    }

    public void Mostrar(DatosGrafico d)
    {
        datos = d;
        Grafico g = grafico;
        g.valores.Clear();
        g.serie2.Clear();
        g.marcasY.Clear();
        g.hover = -1;

        bool hayDatos = d.valores.Count >= d.minimo;
        if (d.barras && hayDatos)
        {
            hayDatos = false;
            foreach (float v in d.valores) if (v > 0f) hayDatos = true;
        }

        vacio.SetActive(!hayDatos);
        if (tooltip != null) tooltip.gameObject.SetActive(false);
        foreach (Text t in etiquetasY) t.gameObject.SetActive(false);
        foreach (Text t in etiquetasX) t.gameObject.SetActive(false);
        if (leyenda != null) foreach (Transform hijo in leyenda) Destroy(hijo.gameObject);

        if (!hayDatos)
        {
            vacioTitulo.text = d.textoVacio;
            vacioDetalle.text = compacto ? "" : d.detalleVacio;
            g.SetVerticesDirty();
            return;
        }

        g.valores.AddRange(d.valores);
        if (d.serie2 != null && d.serie2.Count == d.valores.Count) g.serie2.AddRange(d.serie2);
        g.barras = d.barras;
        g.destacado = d.destacado;
        g.referencia = d.referencia;

        float lo = float.MaxValue, hi = float.MinValue;
        foreach (float v in d.valores) { lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); }
        foreach (float v in g.serie2) { lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); }
        if (!float.IsNaN(d.referencia)) { lo = Mathf.Min(lo, d.referencia); hi = Mathf.Max(hi, d.referencia); }
        if (d.desdeCero || d.barras) lo = Mathf.Min(0f, lo);
        if (d.barras) hi *= 1.2f;   // Un poco de aire arriba de la barra más alta
        if (!float.IsNaN(d.minFijo)) lo = d.minFijo;
        if (!float.IsNaN(d.maxFijo)) hi = Mathf.Max(hi, d.maxFijo);

        EscalaBonita(lo, hi, compacto ? 2 : 4, out float min, out float max, out float paso);
        // Si contamos cosas enteras, el paso entre marcas también tiene que ser entero.
        // Ejemplo: un paso de 2,5 se mostraría como "2" y "8" (redondeado) y confunde, así que usamos 2.
        if (d.pasoMinimo > 0f && (paso < d.pasoMinimo || Mathf.Abs(paso % d.pasoMinimo) > 0.001f))
        {
            paso = Mathf.Max(d.pasoMinimo, Mathf.Floor(paso / d.pasoMinimo) * d.pasoMinimo);
            min = Mathf.Floor(lo / paso) * paso;
            max = Mathf.Max(min + paso, Mathf.Ceil(hi / paso) * paso);
        }
        if (!float.IsNaN(d.minFijo)) min = d.minFijo;
        if (!float.IsNaN(d.maxFijo) && d.maxFijo >= hi) max = d.maxFijo;
        g.min = min;
        g.max = max;
        for (float m = min; m <= max + paso * 0.01f; m += paso) g.marcasY.Add(m);

        if (!compacto)
        {
            for (int i = 0; i < g.marcasY.Count && i < etiquetasY.Count; i++)
            {
                Text t = etiquetasY[i];
                t.gameObject.SetActive(true);
                t.text = d.formatoY(g.marcasY[i]);
                RectTransform rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, g.NormY(g.marcasY[i]));
                rt.pivot = new Vector2(1f, 0.5f);
                rt.sizeDelta = new Vector2(60f, 20f);
                rt.anchoredPosition = new Vector2(-10f, 0f);
            }

            // Etiquetas del eje X: una cada "salto" posiciones, contando desde la última (así "Hoy" siempre aparece)
            int n = d.valores.Count;
            int maximo = d.barras ? 7 : 6;
            int salto = Mathf.Max(1, Mathf.CeilToInt(n / (float)maximo));
            int k = 0;
            for (int i = n - 1; i >= 0 && k < etiquetasX.Count && d.etiquetasX.Count == n; i -= salto, k++)
            {
                Text t = etiquetasX[k];
                t.gameObject.SetActive(true);
                t.text = d.etiquetasX[i];
                RectTransform rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(g.NormX(i), 0f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(90f, 20f);
                rt.anchoredPosition = new Vector2(0f, -9f);
            }

            // Leyenda alineada a la derecha
            float x = 0f;
            for (int j = d.leyenda.Count - 1; j >= 0; j--)
            {
                string nombre = d.leyenda[j].Key;
                float anchoTexto = nombre.Length * 7.6f + 6f;
                Text t = Texto(leyenda, Estilo.Regular, 15, Estilo.TextoSec, TextAnchor.MiddleLeft);
                t.text = nombre;
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                t.rectTransform.pivot = new Vector2(1f, 0.5f);
                t.rectTransform.sizeDelta = new Vector2(anchoTexto, 20f);
                t.rectTransform.anchoredPosition = new Vector2(-x, 0f);
                x += anchoTexto + 8f;
                Image muestra = Nuevo("Muestra", leyenda).gameObject.AddComponent<Image>();
                muestra.color = d.leyenda[j].Value;
                muestra.raycastTarget = false;
                muestra.rectTransform.anchorMin = muestra.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                muestra.rectTransform.pivot = new Vector2(1f, 0.5f);
                muestra.rectTransform.sizeDelta = new Vector2(16f, 3f);
                muestra.rectTransform.anchoredPosition = new Vector2(-x, 0f);
                x += 16f + 22f;
            }
        }

        tiempo = 0f;
        g.progreso = 0f;
        g.SetVerticesDirty();
    }

    void Update()
    {
        if (grafico == null) return;
        if (tiempo < 0.6f)
        {
            tiempo += Time.unscaledDeltaTime;
            grafico.progreso = Mathf.Clamp01(tiempo / 0.55f);
            grafico.SetVerticesDirty();
        }

        if (compacto || tooltip == null || datos == null || grafico.valores.Count == 0) return;

        int nuevo = -1;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, Entrada.PosicionMouse(), null, out Vector2 local))
        {
            Rect r = area.rect;
            if (local.x >= r.xMin - 8f && local.x <= r.xMax + 8f && local.y >= r.yMin - 4f && local.y <= r.yMax + 4f)
            {
                float nx = (local.x - r.xMin) / r.width;
                float mejor = float.MaxValue;
                for (int i = 0; i < grafico.valores.Count; i++)
                {
                    float d = Mathf.Abs(grafico.NormX(i) - nx);
                    if (d < mejor) { mejor = d; nuevo = i; }
                }
            }
        }

        if (nuevo != grafico.hover)
        {
            grafico.hover = nuevo;
            grafico.SetVerticesDirty();
            tooltip.gameObject.SetActive(nuevo >= 0);
            if (nuevo >= 0)
            {
                tooltipTitulo.text = datos.tituloTooltip != null ? datos.tituloTooltip(nuevo) : "";
                tooltipValor.text = datos.valorTooltip != null ? datos.valorTooltip(nuevo) : datos.formatoY(grafico.valores[nuevo]);
                float nx = grafico.NormX(nuevo), ny = grafico.NormY(grafico.valores[nuevo]);
                if (grafico.barras) ny = Mathf.Max(ny, 0.1f);
                tooltip.anchorMin = tooltip.anchorMax = new Vector2(nx, ny);
                tooltip.pivot = new Vector2(nx > 0.65f ? 1.06f : -0.06f, ny > 0.55f ? 1.12f : -0.12f);
                tooltip.anchoredPosition = Vector2.zero;
                tooltip.SetAsLastSibling();
            }
        }
    }

    // Escala con pasos "redondos" (1, 2, 2.5 o 5 por una potencia de 10)
    public static void EscalaBonita(float lo, float hi, int marcas, out float min, out float max, out float paso)
    {
        if (hi - lo < 1e-4f)
        {
            float margen = Mathf.Max(1f, Mathf.Abs(hi) * 0.1f);
            lo -= margen;
            hi += margen;
            if (lo < 0f && hi > 0f && Mathf.Abs(hi) > margen * 0.5f) lo = 0f;
        }
        float bruto = (hi - lo) / marcas;
        float mag = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(bruto)));
        float f = bruto / mag;
        float bonito = f <= 1f ? 1f : f <= 2f ? 2f : f <= 2.5f ? 2.5f : f <= 5f ? 5f : 10f;
        paso = bonito * mag;
        min = Mathf.Floor(lo / paso) * paso;
        max = Mathf.Ceil(hi / paso) * paso;
        if (max - min < paso) max = min + paso;
    }

    // ---------- ayudantes ----------

    static RectTransform Nuevo(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Text Texto(Transform padre, Font fuente, int tam, Color color, TextAnchor alineacion)
    {
        RectTransform rt = Nuevo("Texto", padre);
        Estirar(rt);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = fuente;
        t.fontSize = tam;
        t.color = color;
        t.alignment = alineacion;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Text Etiqueta(Transform padre, TextAnchor alineacion)
    {
        Text t = Texto(padre, Estilo.Regular, 14, Estilo.TextoTer, alineacion);
        t.gameObject.SetActive(false);
        return t;
    }
}
