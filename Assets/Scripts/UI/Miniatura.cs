using UnityEngine;
using UnityEngine.UI;

// Dibujo esquemático de cada minijuego, hecho con formas simples.
// Le da a cada escenario una presentación propia en la biblioteca sin usar imágenes.
public class Miniatura : MaskableGraphic
{
    public string modo = "gridshot";
    public Color acento = Color.white;
    public Color tenue = new Color(1f, 1f, 1f, 0.22f);
    public bool conFondo;          // Cuadrícula de fondo, para las vistas grandes
    public Color colorFondo = new Color(1f, 1f, 1f, 0.04f);

    public void Mostrar(string id, Color colorAcento)
    {
        modo = id;
        acento = colorAcento;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        float s = Mathf.Min(r.width / 1.3f, r.height);
        float g = Mathf.Max(1.2f, s * 0.018f);   // Grosor de línea según el tamaño
        Vector2 c = r.center;
        Color32 a = acento, t = tenue;
        // P: posición de -1 a 1 dentro del dibujo (0,0 es el centro). R: un tamaño relativo al dibujo.
        float u = Mathf.Min(r.width / 2.6f, r.height / 2f);   // Misma escala en X y en Y, para que nada se vea aplastado
        System.Func<float, float, Vector2> P = (x, y) => c + new Vector2(x * u * 1.3f, y * u);
        System.Func<float, float> R = f => s * f;

        if (conFondo)
        {
            Color32 f = colorFondo;
            int columnas = Mathf.Max(4, Mathf.RoundToInt(r.width / 40f));
            int filas = Mathf.Max(3, Mathf.RoundToInt(r.height / 40f));
            for (int i = 1; i < columnas; i++) { float x = Mathf.Lerp(r.xMin, r.xMax, i / (float)columnas); Malla.Rect(vh, x, r.yMin, x + 1f, r.yMax, f); }
            for (int j = 1; j < filas; j++) { float y = Mathf.Lerp(r.yMin, r.yMax, j / (float)filas); Malla.Rect(vh, r.xMin, y, r.xMax, y + 1f, f); }
        }

        switch (modo)
        {
            case "gridshot":
                for (int i = 0; i < 5; i++)
                    for (int j = 0; j < 4; j++)
                    {
                        Vector2 p = P(-0.56f + i * 0.28f, -0.48f + j * 0.32f);
                        bool activo = (i == 1 && j == 2) || (i == 3 && j == 3) || (i == 4 && j == 1);
                        if (activo) Malla.Circulo(vh, p, R(0.075f), a);
                        else Malla.Anillo(vh, p, R(0.06f), g, t, 16);
                    }
                break;

            case "flick":
            {
                Vector2 desde = P(0f, 0f), hasta = P(0.55f, 0.42f);
                Malla.LineaPunteada(vh, desde, hasta, g, R(0.04f), R(0.03f), t);
                Malla.Anillo(vh, desde, R(0.035f), g, t, 12);
                Malla.Circulo(vh, hasta, R(0.08f), a);
                Malla.Anillo(vh, P(-0.6f, 0.35f), R(0.05f), g, t, 14);
                Malla.Anillo(vh, P(-0.35f, -0.5f), R(0.05f), g, t, 14);
                Malla.Anillo(vh, P(0.4f, -0.45f), R(0.05f), g, t, 14);
                break;
            }

            case "spidershot":
            {
                Vector2 centro = P(0f, 0f);
                Vector2[] puntos = { P(-0.6f, 0.45f), P(0.62f, 0.3f), P(0.35f, -0.55f), P(-0.45f, -0.45f) };
                foreach (Vector2 p in puntos)
                {
                    Malla.LineaPunteada(vh, centro, p, g, R(0.03f), R(0.025f), t);
                    Malla.Anillo(vh, p, R(0.055f), g, t, 14);
                }
                Malla.Circulo(vh, puntos[1], R(0.07f), a);
                Malla.Circulo(vh, centro, R(0.08f), a);
                break;
            }

            case "microshot":
                Malla.Circulo(vh, P(-0.4f, 0.2f), R(0.025f), a);
                Malla.Anillo(vh, P(-0.4f, 0.2f), R(0.08f), g * 0.7f, t, 18);
                Malla.Circulo(vh, P(0.3f, -0.15f), R(0.02f), a);
                Malla.Anillo(vh, P(0.3f, -0.15f), R(0.06f), g * 0.7f, t, 18);
                Malla.Circulo(vh, P(0.05f, 0.45f), R(0.015f), t);
                Malla.Circulo(vh, P(0.55f, 0.4f), R(0.015f), t);
                Malla.Circulo(vh, P(-0.15f, -0.5f), R(0.015f), t);
                break;

            case "tracking":
            {
                Vector2 previo = Vector2.zero;
                for (int k = 0; k <= 40; k++)
                {
                    float x = -0.75f + k * 1.5f / 40f;
                    Vector2 p = P(x, Mathf.Sin(x * 3.2f) * 0.35f + Mathf.Sin(x * 7f) * 0.08f);
                    if (k > 0) Malla.Linea(vh, previo, p, g, k > 22 ? t : a);
                    previo = p;
                }
                float xa = -0.75f + 22 * 1.5f / 40f;
                Vector2 objetivo = P(xa, Mathf.Sin(xa * 3.2f) * 0.35f + Mathf.Sin(xa * 7f) * 0.08f);
                Malla.Circulo(vh, objetivo, R(0.08f), a);
                break;
            }

            case "strafe":
            {
                float[] xs = { -0.7f, -0.25f, -0.5f, 0.15f, -0.05f, 0.55f };
                for (int k = 0; k < xs.Length - 1; k++)
                    Malla.Linea(vh, P(xs[k], 0.45f - k * 0.18f), P(xs[k + 1], 0.45f - (k + 1) * 0.18f), g, k >= 3 ? a : t);
                Malla.Circulo(vh, P(xs[xs.Length - 1], 0.45f - (xs.Length - 1) * 0.18f), R(0.08f), a);
                Malla.Rect(vh, P(-0.8f, 0).x, P(0, -0.62f).y, P(0.8f, 0).x, P(0, -0.62f).y + g, t);
                break;
            }

            case "reflejos":
            {
                Vector2 centro = P(0f, 0.05f);
                Malla.Circulo(vh, centro, R(0.16f), a);
                Malla.Anillo(vh, centro, R(0.3f), g, t, 40, 90f, 330f);
                for (int k = 0; k < 10; k++)
                {
                    float x = -0.55f + k * 0.122f;
                    Malla.Rect(vh, P(x, 0).x, P(0, -0.72f).y, P(x, 0).x + R(0.05f), P(0, -0.72f).y + g * 2f, k < 4 ? a : t);
                }
                break;
            }

            case "galeria":
                Muneco(vh, P(-0.45f, -0.35f), R(0.32f), a, g, true);
                Muneco(vh, P(0.05f, -0.4f), R(0.26f), t, g, false);
                Muneco(vh, P(0.5f, -0.33f), R(0.34f), a, g, true);
                Malla.Rect(vh, r.xMin + r.width * 0.08f, P(0, -0.42f).y, r.xMax - r.width * 0.08f, P(0, -0.42f).y + g, t);
                break;

            case "supervivencia":
            {
                Vector2 centro = P(0f, 0f);
                Malla.Anillo(vh, centro, R(0.36f), g, t, 40);
                Malla.Anillo(vh, centro, R(0.25f), g, t, 36);
                Malla.Circulo(vh, centro, R(0.13f), a);
                Malla.Circulo(vh, P(-0.62f, 0.45f), R(0.05f), a);
                Malla.Circulo(vh, P(0.6f, -0.4f), R(0.035f), a);
                for (int k = 0; k < 3; k++)
                    Malla.Rect(vh, P(0.48f + k * 0.1f, 0).x, P(0, 0.55f).y, P(0.48f + k * 0.1f, 0).x + R(0.045f), P(0, 0.55f).y + R(0.045f), k < 2 ? a : t);
                break;
            }

            case "lluvia":
            {
                float[] xs = { -0.55f, -0.15f, 0.25f, 0.6f };
                float[] ys = { 0.4f, -0.05f, 0.25f, -0.35f };
                for (int k = 0; k < xs.Length; k++)
                {
                    Malla.LineaPunteada(vh, P(xs[k], 0.75f), P(xs[k], ys[k] + 0.12f), g * 0.8f, R(0.03f), R(0.03f), t);
                    Malla.Circulo(vh, P(xs[k], ys[k]), R(0.065f), a);
                }
                Malla.Rect(vh, r.xMin + r.width * 0.08f, P(0, -0.62f).y, r.xMax - r.width * 0.08f, P(0, -0.62f).y + g, t);
                break;
            }

            case "duelo":
                Malla.Rect(vh, P(-0.7f, 0).x, P(0, -0.5f).y, P(-0.42f, 0).x, P(0, -0.22f).y, t);
                Malla.Rect(vh, P(0.25f, 0).x, P(0, -0.5f).y, P(0.4f, 0).x, P(0, 0.05f).y, t);
                Muneco(vh, P(-0.2f, -0.5f), R(0.3f), a, g, true);
                Muneco(vh, P(0.62f, -0.5f), R(0.24f), a, g, true);
                Malla.LineaPunteada(vh, P(-0.42f, -0.12f), P(-0.05f, -0.12f), g, R(0.03f), R(0.02f), t);
                Malla.Rect(vh, r.xMin + r.width * 0.06f, P(0, -0.5f).y - g, r.xMax - r.width * 0.06f, P(0, -0.5f).y, t);
                break;

            case "radar":
            {
                Vector2 centro = P(0f, 0f);
                Malla.Anillo(vh, centro, R(0.4f), g, t, 44);
                Malla.Anillo(vh, centro, R(0.22f), g * 0.7f, t, 32);
                Malla.Rect(vh, centro.x - g * 0.5f, centro.y - R(0.4f), centro.x + g * 0.5f, centro.y + R(0.4f), t);
                Malla.Rect(vh, centro.x - R(0.4f), centro.y - g * 0.5f, centro.x + R(0.4f), centro.y + g * 0.5f, t);
                Malla.Circulo(vh, centro + new Vector2(R(0.24f), R(0.25f)), R(0.045f), a);
                Malla.Circulo(vh, centro + new Vector2(-R(0.3f), -R(0.18f)), R(0.045f), a);
                Malla.Circulo(vh, centro + new Vector2(R(0.05f), -R(0.36f)), R(0.035f), a);
                Malla.Circulo(vh, centro, g * 1.6f, a);
                break;
            }
        }
    }

    // Silueta de un muñeco: cuerpo y cabeza
    static void Muneco(VertexHelper vh, Vector2 pies, float alto, Color32 col, float g, bool relleno)
    {
        float ancho = alto * 0.36f, cabeza = alto * 0.16f;
        float yCuerpo = pies.y + alto * 0.68f;
        if (relleno)
        {
            Malla.Rect(vh, pies.x - ancho * 0.5f, pies.y, pies.x + ancho * 0.5f, yCuerpo, col);
            Malla.Circulo(vh, new Vector2(pies.x, yCuerpo + cabeza * 1.35f), cabeza, col, 18);
        }
        else
        {
            Malla.Borde(vh, pies.x - ancho * 0.5f, pies.y, pies.x + ancho * 0.5f, yCuerpo, g, col);
            Malla.Anillo(vh, new Vector2(pies.x, yCuerpo + cabeza * 1.35f), cabeza, g, col, 18);
        }
    }
}
