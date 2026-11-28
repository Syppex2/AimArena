using UnityEngine;
using UnityEngine.UI;

// ¿QUÉ ES ESTO?
// La mira del centro de la pantalla, dibujada con formas simples según lo que el jugador
// eligió en Ajustes: estilo (cruz, punto, círculo...), tamaño, grosor, separación del centro,
// punto central, contorno negro y color.
//
// El contorno es la misma figura un poco más gruesa y en negro, dibujada ANTES (debajo).
// Sirve para que la mira se vea bien sobre fondos claros y oscuros.
public class Mira : MaskableGraphic
{
    public float escalaExtra = 1f;   // Para la vista previa en Ajustes, que se muestra más grande
    public int estiloForzado = -1;   // Si es 0 o más, dibuja ese estilo en vez del elegido (para los botones de estilo)

    public void Refrescar() => SetVerticesDirty();

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Vector2 c = rectTransform.rect.center;
        float k = escalaExtra;
        float largo = 7f * Configuracion.TamanoMira * k;
        float grosor = Mathf.Max(1f, Configuracion.GrosorMira * k);
        float separacion = Configuracion.SeparacionMira * k;
        int estilo = estiloForzado >= 0 ? estiloForzado : Configuracion.EstiloMira;
        Color32 col = Configuracion.Color;
        col.a = (byte)(color.a * 255f);   // Respeta la transparencia del Graphic

        if (Configuracion.ContornoMira) Dibujar(vh, c, estilo, largo, grosor, separacion, k, new Color32(0, 0, 0, (byte)(160 * color.a)), 1f * k);
        Dibujar(vh, c, estilo, largo, grosor, separacion, k, col, 0f);
    }

    // "extra" agranda cada pieza: con extra > 0 se dibuja el contorno
    static void Dibujar(VertexHelper vh, Vector2 c, int estilo, float largo, float g, float sep, float k, Color32 col, float extra)
    {
        float m = g * 0.5f + extra;   // Medio grosor
        switch (estilo)
        {
            case 0: // Cruz
                Brazos(vh, c, sep, largo, m, extra, col, true, true, true, true);
                break;
            case 1: // Punto (solo el punto central, más grande)
                break;
            case 2: // Círculo
                Malla.Anillo(vh, c, sep + largo * 0.6f, g + extra * 2f, col, 40);
                break;
            case 3: // Círculo y cruz
                Malla.Anillo(vh, c, sep + largo + 3f * k, g + extra * 2f, col, 44);
                Brazos(vh, c, sep, largo, m, extra, col, true, true, true, true);
                break;
            case 4: // En T (sin el brazo de arriba)
                Brazos(vh, c, sep, largo, m, extra, col, false, true, true, true);
                break;
            case 5: // En X (brazos en diagonal)
                for (int i = 0; i < 4; i++)
                {
                    float a = (45f + 90f * i) * Mathf.Deg2Rad;
                    Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Malla.Linea(vh, c + d * (sep - extra), c + d * (sep + largo + extra), g + extra * 2f, col);
                }
                break;
            case 6: // Esquinas
            {
                float s = sep + largo * 0.5f, l = largo * 0.6f + extra;
                Malla.Esquinas(vh, c.x - s - extra, c.y - s - extra, c.x + s + extra, c.y + s + extra, l, g + extra * 2f, col);
                break;
            }
        }

        bool punto = Configuracion.PuntoMira || estilo == 1;
        if (punto)
        {
            float r = (estilo == 1 ? Mathf.Max(2f, g * 1.4f) : Mathf.Max(1f, g * 0.75f)) + extra;
            Malla.Rect(vh, c.x - r, c.y - r, c.x + r, c.y + r, col);
        }
    }

    // Los cuatro brazos de la cruz (se puede omitir cualquiera)
    static void Brazos(VertexHelper vh, Vector2 c, float sep, float largo, float m, float extra, Color32 col, bool arriba, bool abajo, bool izquierda, bool derecha)
    {
        float d0 = sep - extra, d1 = sep + largo + extra;
        if (arriba) Malla.Rect(vh, c.x - m, c.y + d0, c.x + m, c.y + d1, col);
        if (abajo) Malla.Rect(vh, c.x - m, c.y - d1, c.x + m, c.y - d0, col);
        if (izquierda) Malla.Rect(vh, c.x - d1, c.y - m, c.x - d0, c.y + m, col);
        if (derecha) Malla.Rect(vh, c.x + d0, c.y - m, c.x + d1, c.y + m, col);
    }
}
