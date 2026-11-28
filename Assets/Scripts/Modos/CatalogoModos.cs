using System.Collections.Generic;
using UnityEngine;

// ¿QUÉ ES ESTO?
// La lista de los 12 minijuegos, con su nombre, categoría, color y descripción.
// El menú lee esta lista para mostrar los ejercicios.
//
// "() => new ModoGridshot()" es una función cortita (lambda) que crea el modo cuando se necesita.
// Para agregar un modo nuevo: se crea su clase (heredando de ModoBase) y se agrega una línea aquí.
public static class CatalogoModos
{
    public static readonly Color Clic = new Color(0.20f, 0.85f, 0.95f);
    public static readonly Color Precision = new Color(1.00f, 0.80f, 0.22f);
    public static readonly Color Seguimiento = new Color(0.38f, 0.95f, 0.45f);
    public static readonly Color Reaccion = new Color(0.80f, 0.50f, 1.00f);
    public static readonly Color Supervivencia = new Color(1.00f, 0.55f, 0.22f);
    public static readonly Color Movimiento = new Color(1.00f, 0.35f, 0.38f);
    public static readonly Color Orientacion = new Color(0.40f, 0.62f, 1.00f);

    public static List<InfoModo> Crear() => new List<InfoModo>
    {
        new InfoModo("gridshot", "Gridshot", "Clic", Clic,
            "Tres objetivos en una cuadrícula. Cada vez que rompes uno aparece otro.",
            () => new ModoGridshot()),
        new InfoModo("flick", "Flick", "Clic", Clic,
            "Un objetivo a la vez en cualquier lugar. Mientras más rápido, más puntos.",
            () => new ModoFlick()),
        new InfoModo("spidershot", "Spidershot", "Clic", Clic,
            "Se alternan un objetivo al centro y otro al azar. Entrena volver al centro.",
            () => new ModoSpidershot()),
        new InfoModo("microshot", "Microshot", "Precisión", Precision,
            "Objetivos diminutos que se encogen y desaparecen. La precisión es todo.",
            () => new ModoMicroshot()),
        new InfoModo("tracking", "Seguimiento suave", "Seguimiento", Seguimiento,
            "Mantén el clic y sigue al objetivo mientras se desliza por la pared.",
            () => new ModoTrackingSuave()),
        new InfoModo("strafe", "Strafe", "Seguimiento", Seguimiento,
            "El objetivo cambia de dirección de golpe y salta. Mantén la mira encima.",
            () => new ModoTrackingStrafe()),
        new InfoModo("reflejos", "Reflejos", "Reacción", Reaccion,
            "10 rondas. Espera a que aparezca y dispara. Si te adelantas, pierdes puntos.",
            () => new ModoReflejos()),
        new InfoModo("galeria", "Galería de tiro", "Reacción", Reaccion,
            "Dispara a los muñecos rojos y no a los civiles azules. La cabeza vale doble.",
            () => new ModoGaleria()),
        new InfoModo("supervivencia", "Supervivencia", "Supervivencia", Supervivencia,
            "Los objetivos se encogen y salen cada vez más rápido. Tienes tres vidas.",
            () => new ModoSupervivencia()),
        new InfoModo("lluvia", "Lluvia de objetivos", "Supervivencia", Supervivencia,
            "Rómpelos antes de que toquen el suelo. Arriba dan más puntos.",
            () => new ModoLluvia()),
        new InfoModo("duelo", "Duelo en movimiento", "Movimiento", Movimiento,
            "Muévete con WASD y salta mientras eliminas bots que esquivan de lado a lado.",
            () => new ModoDuelo()),
        new InfoModo("radar", "Radar 360°", "Orientación", Orientacion,
            "Los objetivos aparecen a tu alrededor, también detrás. Usa el radar.",
            () => new ModoRadar()),
    };
}
