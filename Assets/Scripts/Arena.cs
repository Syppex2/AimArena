using UnityEngine;

// ¿QUÉ ES ESTO?
// El "constructor" del escenario. Arma con cubos el suelo, las cuatro paredes y una plataforma
// donde se para el jugador, pone la luz y la niebla, y agrega cajas y muros bajos para el modo Duelo.
//
// También es la "fábrica" de objetivos: cuando un modo necesita una esfera o un muñeco,
// se lo pide a Arena con CrearEsfera() o CrearMuneco().
//
// Nota: en Unity un "GameObject" es cualquier cosa que existe en la escena (un cubo, una luz, la cámara).
// GameObject.CreatePrimitive(PrimitiveType.Cube) crea un cubo listo para usar, con forma y colisión.
public class Arena
{
    public static readonly Vector3 PosEstacion = Vector3.zero; // Donde se para el jugador en los modos estáticos
    public const float AlturaOjos = 1.6f;
    public const float MinX = -24f, MaxX = 24f, MinZ = -14f, MaxZ = 34f;

    public static readonly Color ColorFondo = new Color(0.04f, 0.05f, 0.07f);

    readonly Material materialBase;
    readonly Texture2D texturaRejilla;
    readonly Transform raiz;
    readonly Transform obstaculos;

    public Arena(Material baseMat)
    {
        materialBase = baseMat;
        texturaRejilla = CrearTexturaRejilla();
        raiz = new GameObject("Arena").transform;

        ConfigurarAmbiente();

        float anchoX = MaxX - MinX, largoZ = MaxZ - MinZ;
        Vector3 centro = new Vector3((MinX + MaxX) / 2f, 0f, (MinZ + MaxZ) / 2f);
        const float alturaMuro = 12f;

        Color colorSuelo = new Color(0.125f, 0.14f, 0.17f);
        Color colorMuro = new Color(0.16f, 0.18f, 0.22f);
        Color colorFrente = new Color(0.20f, 0.225f, 0.27f);

        Bloque("Suelo", centro + Vector3.down * 0.5f, new Vector3(anchoX, 1f, largoZ), colorSuelo, raiz, 2f);
        Bloque("Muro frontal", new Vector3(centro.x, alturaMuro / 2f, MaxZ + 0.5f), new Vector3(anchoX, alturaMuro, 1f), colorFrente, raiz, 2f);
        Bloque("Muro trasero", new Vector3(centro.x, alturaMuro / 2f, MinZ - 0.5f), new Vector3(anchoX, alturaMuro, 1f), colorMuro, raiz, 2f);
        Bloque("Muro izquierdo", new Vector3(MinX - 0.5f, alturaMuro / 2f, centro.z), new Vector3(1f, alturaMuro, largoZ), colorMuro, raiz, 2f);
        Bloque("Muro derecho", new Vector3(MaxX + 0.5f, alturaMuro / 2f, centro.z), new Vector3(1f, alturaMuro, largoZ), colorMuro, raiz, 2f);

        // Plataforma donde se para el jugador en los modos estáticos
        Bloque("Estacion", new Vector3(0f, -0.45f, 0f), new Vector3(3f, 1f, 3f), new Color(0.12f, 0.45f, 0.48f), raiz, 1f);

        obstaculos = new GameObject("Obstaculos").transform;
        obstaculos.SetParent(raiz, false);
        CrearObstaculos();
    }

    void ConfigurarAmbiente()
    {
        GameObject luz = new GameObject("Luz direccional");
        luz.transform.SetParent(raiz, false);
        Light l = luz.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.1f;
        l.color = new Color(1f, 0.97f, 0.92f);
        l.shadows = LightShadows.Soft;
        luz.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.40f, 0.43f, 0.50f);
        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = ColorFondo;
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 120f;
    }

    // Cajas, pilares y muros bajos para moverse y cubrirse en el duelo
    void CrearObstaculos()
    {
        Color caja = new Color(0.32f, 0.36f, 0.44f);
        Color acento = new Color(0.20f, 0.55f, 0.60f);

        Bloque("Caja 1", new Vector3(-8f, 0.5f, 8f), new Vector3(1.5f, 1f, 1.5f), caja, obstaculos, 1f);
        Bloque("Caja 2", new Vector3(-6.5f, 1f, 8.5f), new Vector3(1.5f, 2f, 1.5f), caja, obstaculos, 1f);
        Bloque("Caja 3", new Vector3(6f, 0.5f, 11f), new Vector3(2f, 1f, 2f), caja, obstaculos, 1f);
        Bloque("Muro bajo 1", new Vector3(-3f, 0.6f, 15f), new Vector3(4f, 1.2f, 0.8f), acento, obstaculos, 1f);
        Bloque("Bloque grande", new Vector3(12f, 1.5f, 18f), new Vector3(3f, 3f, 3f), caja, obstaculos, 1f);
        Bloque("Escalon", new Vector3(10f, 0.5f, 18f), new Vector3(1f, 1f, 2f), caja, obstaculos, 1f);
        Bloque("Muro largo", new Vector3(-14f, 1f, 20f), new Vector3(2f, 2f, 6f), caja, obstaculos, 1f);
        Bloque("Pilar", new Vector3(0f, 2f, 23f), new Vector3(1.5f, 4f, 1.5f), acento, obstaculos, 1f);
        Bloque("Caja 4", new Vector3(8f, 0.5f, 26f), new Vector3(1.5f, 1f, 1.5f), caja, obstaculos, 1f);
        Bloque("Muro bajo 2", new Vector3(-7f, 0.6f, 28f), new Vector3(4f, 1.2f, 0.8f), acento, obstaculos, 1f);
        Bloque("Cobertura izquierda", new Vector3(-19f, 0.6f, 12f), new Vector3(0.8f, 1.2f, 7f), acento, obstaculos, 1f);
        Bloque("Cobertura derecha", new Vector3(19f, 0.6f, 14f), new Vector3(0.8f, 1.2f, 7f), acento, obstaculos, 1f);
        Bloque("Plataforma", new Vector3(16f, 0.5f, 29f), new Vector3(6f, 1f, 4f), caja, obstaculos, 1f);
    }

    public void ActivarObstaculos(bool activos) => obstaculos.gameObject.SetActive(activos);

    // Crea un bloque (cubo estirado) y le pone la textura de cuadrícula, repetida según su tamaño
    // para que los cuadritos se vean del mismo porte en un muro largo y en una caja chica
    void Bloque(string nombre, Vector3 centro, Vector3 tamano, Color color, Transform padre, float tamanoCelda)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.position = centro;
        go.transform.localScale = tamano;

        Material m = new Material(materialBase) { color = color, mainTexture = texturaRejilla };
        float a = Mathf.Max(tamano.x, tamano.z) / tamanoCelda;
        float b = (tamano.y > 1.5f ? tamano.y : Mathf.Min(tamano.x, tamano.z)) / tamanoCelda;
        m.mainTextureScale = new Vector2(Mathf.Max(1f, a), Mathf.Max(1f, b));
        go.GetComponent<Renderer>().sharedMaterial = m;
    }

    // Dibuja por código una imagen de 128x128 píxeles: blanca con un borde gris.
    // Repetida muchas veces forma la cuadrícula. El color de cada material la "tiñe".
    static Texture2D CrearTexturaRejilla()
    {
        const int tam = 128, grosor = 3;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, true);
        Color32 fondo = new Color32(255, 255, 255, 255);
        Color32 linea = new Color32(165, 172, 185, 255);
        Color32[] px = new Color32[tam * tam];
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                bool borde = x < grosor || y < grosor || x >= tam - grosor || y >= tam - grosor;
                px[y * tam + x] = borde ? linea : fondo;
            }
        tex.SetPixels32(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Trilinear;
        tex.anisoLevel = 4;
        tex.Apply(true);
        return tex;
    }

    // ---------- Fábrica de objetivos ----------

    public Objetivo CrearEsfera(Vector3 posicion, float radio, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Objetivo";
        go.transform.position = posicion;
        Objetivo o = go.AddComponent<Objetivo>();
        o.escalaBase = Vector3.one * (radio * 2f);
        o.posicionBase = posicion;
        go.transform.localScale = Vector3.one * 0.001f;

        Material m = new Material(materialBase) { color = color };
        m.SetFloat("_Glossiness", 0.55f);
        go.GetComponent<Renderer>().sharedMaterial = m;
        o.RegistrarMaterial(m, color);
        return o;
    }

    // Muñeco: cuerpo (cápsula) y cabeza (esfera llamada "Cabeza", que vale más puntos).
    // Con conControlador = true se le agrega un CharacterController: un componente de Unity que
    // permite mover algo chocando con las paredes y obstáculos (lo usan los bots del Duelo).
    public Objetivo CrearMuneco(Vector3 pies, Color color, bool conControlador)
    {
        GameObject raizMuneco = new GameObject("Muneco");
        raizMuneco.transform.position = pies;
        Objetivo o = raizMuneco.AddComponent<Objetivo>();
        o.animarEscala = false;
        o.posicionBase = pies;

        Material m = new Material(materialBase) { color = color };
        o.RegistrarMaterial(m, color);

        GameObject cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        cuerpo.name = "Cuerpo";
        cuerpo.transform.SetParent(raizMuneco.transform, false);
        cuerpo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        cuerpo.transform.localScale = new Vector3(0.8f, 0.7f, 0.8f); // 1,4 m de alto
        cuerpo.GetComponent<Renderer>().sharedMaterial = m;

        GameObject cabeza = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cabeza.name = "Cabeza";
        cabeza.transform.SetParent(raizMuneco.transform, false);
        cabeza.transform.localPosition = new Vector3(0f, 1.65f, 0f);
        cabeza.transform.localScale = Vector3.one * 0.45f;
        cabeza.GetComponent<Renderer>().sharedMaterial = m;

        if (conControlador)
        {
            Object.Destroy(cuerpo.GetComponent<Collider>());
            CharacterController cc = raizMuneco.AddComponent<CharacterController>();
            cc.height = 1.4f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.7f, 0f);
            cc.stepOffset = 0.3f;
            // Sin esto el CharacterController choca con la cabeza del propio muñeco y se traba
            Physics.IgnoreCollision(cc, cabeza.GetComponent<Collider>());
        }
        return o;
    }
}
