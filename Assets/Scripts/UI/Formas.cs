using UnityEngine;
using UnityEngine.UI;

// ¿QUÉ ES ESTO?
// Herramientas para dibujar figuras simples (rectángulos, líneas, círculos, anillos) por código.
//
// ¿CÓMO SE DIBUJA EN UNITY?
// Todo lo que ves en pantalla está hecho de triángulos. Una "malla" (mesh) es una lista de puntos
// (vértices) y de triángulos que unen esos puntos. Por ejemplo, un rectángulo son 4 puntos y 2 triángulos;
// un círculo es un punto al centro y muchos triangulitos alrededor, como una pizza.
// VertexHelper es la herramienta de Unity para ir agregando esos puntos y triángulos.
//
// Dibujar así (en vez de usar imágenes) hace que los iconos y gráficos se vean nítidos en cualquier pantalla.
public static class Malla
{
    public static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 col)
    {
        int i = vh.currentVertCount;
        vh.AddVert(a, col, Vector2.zero);
        vh.AddVert(b, col, Vector2.zero);
        vh.AddVert(c, col, Vector2.zero);
        vh.AddVert(d, col, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }

    public static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 ca, Color32 cb, Color32 cc, Color32 cd)
    {
        int i = vh.currentVertCount;
        vh.AddVert(a, ca, Vector2.zero);
        vh.AddVert(b, cb, Vector2.zero);
        vh.AddVert(c, cc, Vector2.zero);
        vh.AddVert(d, cd, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }

    public static void Rect(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 col) =>
        Quad(vh, new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1, y0), col);

    public static void Triangulo(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color32 col)
    {
        int i = vh.currentVertCount;
        vh.AddVert(a, col, Vector2.zero);
        vh.AddVert(b, col, Vector2.zero);
        vh.AddVert(c, col, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2);
    }

    public static void Linea(VertexHelper vh, Vector2 p0, Vector2 p1, float grosor, Color32 col)
    {
        Vector2 dir = p1 - p0;
        if (dir.sqrMagnitude < 0.0001f) return;
        Vector2 n = new Vector2(-dir.y, dir.x).normalized * (grosor * 0.5f);
        Quad(vh, p0 + n, p1 + n, p1 - n, p0 - n, col);
    }

    public static void LineaPunteada(VertexHelper vh, Vector2 p0, Vector2 p1, float grosor, float trazo, float hueco, Color32 col)
    {
        float largo = Vector2.Distance(p0, p1);
        if (largo < 0.01f) return;
        Vector2 dir = (p1 - p0) / largo;
        for (float d = 0f; d < largo; d += trazo + hueco)
            Linea(vh, p0 + dir * d, p0 + dir * Mathf.Min(d + trazo, largo), grosor, col);
    }

    public static void Circulo(VertexHelper vh, Vector2 c, float r, Color32 col, int segmentos = 20)
    {
        int centro = vh.currentVertCount;
        vh.AddVert(c, col, Vector2.zero);
        for (int k = 0; k <= segmentos; k++)
        {
            float a = k * Mathf.PI * 2f / segmentos;
            vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, col, Vector2.zero);
            if (k > 0) vh.AddTriangle(centro, centro + k, centro + k + 1);
        }
    }

    // Anillo (o arco si desde/hasta no cubren la vuelta completa), ángulos en grados
    public static void Anillo(VertexHelper vh, Vector2 c, float r, float grosor, Color32 col, int segmentos = 28, float desde = 0f, float hasta = 360f)
    {
        float r0 = r - grosor * 0.5f, r1 = r + grosor * 0.5f;
        float a0 = desde * Mathf.Deg2Rad, a1 = hasta * Mathf.Deg2Rad;
        for (int k = 0; k < segmentos; k++)
        {
            float t0 = Mathf.Lerp(a0, a1, k / (float)segmentos);
            float t1 = Mathf.Lerp(a0, a1, (k + 1) / (float)segmentos);
            Vector2 d0 = new Vector2(Mathf.Cos(t0), Mathf.Sin(t0)), d1 = new Vector2(Mathf.Cos(t1), Mathf.Sin(t1));
            Quad(vh, c + d0 * r0, c + d0 * r1, c + d1 * r1, c + d1 * r0, col);
        }
    }

    // Borde de un rectángulo, por dentro
    public static void Borde(VertexHelper vh, float x0, float y0, float x1, float y1, float g, Color32 col)
    {
        Rect(vh, x0, y0, x1, y0 + g, col);
        Rect(vh, x0, y1 - g, x1, y1, col);
        Rect(vh, x0, y0 + g, x0 + g, y1 - g, col);
        Rect(vh, x1 - g, y0 + g, x1, y1 - g, col);
    }

    // Esquinas en forma de L, como el visor de una mira
    public static void Esquinas(VertexHelper vh, float x0, float y0, float x1, float y1, float largo, float g, Color32 col)
    {
        Rect(vh, x0, y1 - g, x0 + largo, y1, col); Rect(vh, x0, y1 - largo, x0 + g, y1, col);
        Rect(vh, x1 - largo, y1 - g, x1, y1, col); Rect(vh, x1 - g, y1 - largo, x1, y1, col);
        Rect(vh, x0, y0, x0 + largo, y0 + g, col); Rect(vh, x0, y0, x0 + g, y0 + largo, col);
        Rect(vh, x1 - largo, y0, x1, y0 + g, col); Rect(vh, x1 - g, y0, x1, y0 + largo, col);
    }
}

// Borde fino o esquinas de visor alrededor de un rectángulo
public class Marco : MaskableGraphic
{
    public float grosor = 1f;
    public bool soloEsquinas;
    public float largoEsquina = 14f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        if (soloEsquinas) Malla.Esquinas(vh, r.xMin, r.yMin, r.xMax, r.yMax, largoEsquina, grosor, color);
        else Malla.Borde(vh, r.xMin, r.yMin, r.xMax, r.yMax, grosor, color);
    }
}

// Iconos de trazo fino, todos con el mismo grosor para que se vean como una familia
public class Icono : MaskableGraphic
{
    public enum Tipo { Inicio, Entrenar, Estadisticas, Historial, Records, Perfil, Ajustes, Salir, Volver, Jugar, Arriba, Abajo, Izquierda, Derecha, Check, Circulo, Anillo, Mira, Reloj, Vidas }
    public Tipo tipo;
    public float trazo = 2f;

    public void Cambiar(Tipo t) { tipo = t; SetVerticesDirty(); }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        float s = Mathf.Min(r.width, r.height);
        Vector2 c = r.center;
        float g = trazo;
        Color32 col = color;
        // P convierte coordenadas de -1 a 1 (como en un plano cartesiano) a píxeles dentro del icono
        System.Func<float, float, Vector2> P = (x, y) => c + new Vector2(x, y) * (s * 0.5f);

        switch (tipo)
        {
            case Tipo.Inicio:
                Malla.Linea(vh, P(-0.8f, 0.05f), P(0f, 0.8f), g, col);
                Malla.Linea(vh, P(0f, 0.8f), P(0.8f, 0.05f), g, col);
                Malla.Linea(vh, P(-0.55f, 0.2f), P(-0.55f, -0.75f), g, col);
                Malla.Linea(vh, P(0.55f, 0.2f), P(0.55f, -0.75f), g, col);
                Malla.Linea(vh, P(-0.55f, -0.75f), P(0.55f, -0.75f), g, col);
                break;
            case Tipo.Entrenar:
            case Tipo.Mira:
                Malla.Anillo(vh, c, s * 0.32f, g, col, 24);
                Malla.Linea(vh, P(0f, 0.95f), P(0f, 0.45f), g, col);
                Malla.Linea(vh, P(0f, -0.95f), P(0f, -0.45f), g, col);
                Malla.Linea(vh, P(-0.95f, 0f), P(-0.45f, 0f), g, col);
                Malla.Linea(vh, P(0.95f, 0f), P(0.45f, 0f), g, col);
                Malla.Circulo(vh, c, g * 0.9f, col, 10);
                break;
            case Tipo.Estadisticas:
                Malla.Rect(vh, P(-0.75f, -0.8f).x, P(0, -0.8f).y, P(-0.75f, 0).x + g, P(0, -0.1f).y, col);
                Malla.Rect(vh, P(-0.15f, 0).x, P(0, -0.8f).y, P(-0.15f, 0).x + g, P(0, 0.75f).y, col);
                Malla.Rect(vh, P(0.45f, 0).x, P(0, -0.8f).y, P(0.45f, 0).x + g, P(0, 0.3f).y, col);
                Malla.Linea(vh, P(-0.95f, -0.85f), P(0.95f, -0.85f), g * 0.8f, col);
                break;
            case Tipo.Historial:
            case Tipo.Reloj:
                Malla.Anillo(vh, c, s * 0.4f, g, col, 28);
                Malla.Linea(vh, c, P(0f, 0.5f), g, col);
                Malla.Linea(vh, c, P(0.35f, -0.12f), g, col);
                break;
            case Tipo.Records:
                Malla.Anillo(vh, P(0f, 0.25f), s * 0.3f, g, col, 24, 180f, 360f);
                Malla.Linea(vh, P(-0.6f, 0.25f), P(-0.6f, 0.75f), g, col);
                Malla.Linea(vh, P(0.6f, 0.25f), P(0.6f, 0.75f), g, col);
                Malla.Linea(vh, P(-0.6f, 0.75f), P(0.6f, 0.75f), g, col);
                Malla.Linea(vh, P(0f, -0.35f), P(0f, -0.7f), g, col);
                Malla.Linea(vh, P(-0.4f, -0.75f), P(0.4f, -0.75f), g, col);
                break;
            case Tipo.Perfil:
                Malla.Anillo(vh, P(0f, 0.35f), s * 0.22f, g, col, 24);
                Malla.Anillo(vh, P(0f, -0.8f), s * 0.42f, g, col, 24, 20f, 160f);
                break;
            case Tipo.Ajustes:
                Malla.Anillo(vh, c, s * 0.2f, g, col, 20);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * 45f * Mathf.Deg2Rad;
                    Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Malla.Linea(vh, c + d * s * 0.3f, c + d * s * 0.46f, g * 1.6f, col);
                }
                Malla.Anillo(vh, c, s * 0.33f, g, col, 28);
                break;
            case Tipo.Salir:
                Malla.Linea(vh, P(-0.2f, 0.8f), P(-0.8f, 0.8f), g, col);
                Malla.Linea(vh, P(-0.8f, 0.8f), P(-0.8f, -0.8f), g, col);
                Malla.Linea(vh, P(-0.8f, -0.8f), P(-0.2f, -0.8f), g, col);
                Malla.Linea(vh, P(-0.25f, 0f), P(0.85f, 0f), g, col);
                Malla.Linea(vh, P(0.5f, 0.35f), P(0.85f, 0f), g, col);
                Malla.Linea(vh, P(0.5f, -0.35f), P(0.85f, 0f), g, col);
                break;
            case Tipo.Volver:
            case Tipo.Izquierda:
                Malla.Linea(vh, P(0.3f, 0.6f), P(-0.3f, 0f), g, col);
                Malla.Linea(vh, P(-0.3f, 0f), P(0.3f, -0.6f), g, col);
                break;
            case Tipo.Derecha:
                Malla.Linea(vh, P(-0.3f, 0.6f), P(0.3f, 0f), g, col);
                Malla.Linea(vh, P(0.3f, 0f), P(-0.3f, -0.6f), g, col);
                break;
            case Tipo.Jugar:
                Malla.Triangulo(vh, P(-0.5f, 0.7f), P(0.7f, 0f), P(-0.5f, -0.7f), col);
                break;
            case Tipo.Arriba:
                Malla.Triangulo(vh, P(-0.7f, -0.45f), P(0f, 0.55f), P(0.7f, -0.45f), col);
                break;
            case Tipo.Abajo:
                Malla.Triangulo(vh, P(-0.7f, 0.45f), P(0.7f, 0.45f), P(0f, -0.55f), col);
                break;
            case Tipo.Check:
                Malla.Linea(vh, P(-0.7f, 0f), P(-0.2f, -0.5f), g, col);
                Malla.Linea(vh, P(-0.2f, -0.5f), P(0.75f, 0.5f), g, col);
                break;
            case Tipo.Circulo:
                Malla.Circulo(vh, c, s * 0.5f, col, 28);
                break;
            case Tipo.Anillo:
                Malla.Anillo(vh, c, s * 0.5f - g * 0.5f, g, col, 40);
                break;
            case Tipo.Vidas:
                Malla.Rect(vh, P(-0.6f, 0).x, P(0, -0.6f).y, P(0.6f, 0).x, P(0, 0.6f).y, col);
                break;
        }
    }
}

// Malla simple de un color: un círculo o un rectángulo (para puntos de radar, avatar, etc.)
public class Disco : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        Malla.Circulo(vh, r.center, Mathf.Min(r.width, r.height) * 0.5f, color, 32);
    }
}
