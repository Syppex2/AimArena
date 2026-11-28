using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ¿QUÉ ES ESTO?
// Un "Elemento" es cualquier cosa de la interfaz a la que se le puede hacer clic:
// un botón, una opción del menú lateral, una fila de una lista, etc.
//
// ¿PARA QUÉ SIRVE?
// Se encarga de que el elemento "reaccione" al mouse:
//   - Cuando el mouse pasa por encima, se aclara un poco (estado "hover").
//   - Cuando lo aprietas, se oscurece un poco (estado "presionado").
//   - Si está "seleccionado" (por ejemplo, la sección en la que estás), se marca con una barrita de color.
//   - Si está "deshabilitado", se ve apagado y no hace nada al hacer clic.
// Los colores no cambian de golpe: van cambiando de a poco en unos pocos milisegundos,
// para que se sienta suave (eso es lo que hace el "Lerp" más abajo).
//
// Las interfaces IPointer... son "avisos" que Unity nos manda automáticamente:
// por ejemplo, OnPointerEnter se llama solo cuando el mouse entra al elemento.
public class Elemento : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    // Las piezas que se pintan. Cualquiera puede estar vacía (null) si el elemento no la tiene.
    public Graphic fondo;      // El rectángulo de atrás
    public Graphic etiqueta;   // El texto
    public Graphic icono;      // El dibujito
    public Graphic barra;      // La barrita que marca lo seleccionado
    public Graphic borde;      // El contorno fino

    // Colores para cada estado
    public Color fondoNormal = Color.clear, fondoHover = Estilo.PanelAlto, fondoSeleccionado = Estilo.PanelAlto, fondoPresionado = Estilo.Panel;
    public Color textoNormal = Estilo.TextoSec, textoHover = Estilo.Texto, textoSeleccionado = Estilo.Texto, textoDeshabilitado = Estilo.TextoTer;
    public Color bordeNormal = Estilo.LineaFuerte, bordeHover = Estilo.TextoTer;
    public Color colorBarra = Estilo.Acento;

    public bool seleccionado;
    public bool deshabilitado;
    public bool sonido = true;            // ¿Suena al hacer clic?
    public bool sonidoConfirmar;          // Si es true, usa el sonido de "confirmar" (botones importantes)

    // Lo que pasa al hacer clic. Quien crea el elemento decide qué poner aquí.
    public Action alClic;
    public Action alDobleClic;

    bool encima, presionado;

    void OnEnable() => Aplicar(true);

    public void OnPointerEnter(PointerEventData e)
    {
        encima = true;
        if (!deshabilitado && sonido) Sonidos.Hover();
    }
    public void OnPointerExit(PointerEventData e) { encima = false; presionado = false; }
    public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) presionado = true; }
    public void OnPointerUp(PointerEventData e) => presionado = false;

    public void OnPointerClick(PointerEventData e)
    {
        if (deshabilitado || e.button != PointerEventData.InputButton.Left) return;
        if (sonido) { if (sonidoConfirmar) Sonidos.Confirmar(); else Sonidos.Clic(); }
        // clickCount cuenta los clics seguidos: 2 significa doble clic
        if (e.clickCount == 2 && alDobleClic != null) alDobleClic();
        else alClic?.Invoke();
    }

    void Update() => Aplicar(false);

    // Calcula qué color le toca a cada pieza según el estado y lo aplica.
    // Si "inmediato" es true, lo pone de una (se usa al aparecer); si no, se acerca de a poco.
    public void Aplicar(bool inmediato)
    {
        Color f, t, b;
        if (deshabilitado) { f = fondoNormal; t = textoDeshabilitado; b = bordeNormal; }
        else if (presionado) { f = fondoPresionado; t = textoHover; b = bordeHover; }
        else if (seleccionado) { f = fondoSeleccionado; t = textoSeleccionado; b = bordeHover; }
        else if (encima) { f = fondoHover; t = textoHover; b = bordeHover; }
        else { f = fondoNormal; t = textoNormal; b = bordeNormal; }

        // Velocidad del cambio: unscaledDeltaTime funciona incluso con el juego en pausa
        float k = inmediato ? 1f : Mathf.Clamp01(Time.unscaledDeltaTime * 16f);
        if (fondo != null) fondo.color = Color.Lerp(fondo.color, f, k);
        if (etiqueta != null) etiqueta.color = Color.Lerp(etiqueta.color, t, k);
        if (icono != null) icono.color = Color.Lerp(icono.color, t, k);
        if (borde != null) borde.color = Color.Lerp(borde.color, b, k);
        if (barra != null)
        {
            Color destino = seleccionado ? colorBarra : Estilo.ConAlfa(colorBarra, 0f);
            barra.color = Color.Lerp(barra.color, destino, k);
        }
    }
}
