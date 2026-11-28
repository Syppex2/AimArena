using System.Collections.Generic;
using UnityEngine;

// ¿QUÉ ES ESTO?
// Los pedacitos (cubos chicos) que salen volando cuando rompes un objetivo.
//
// ¿QUÉ ES UN "POOL"?
// Crear y borrar objetos en Unity cuesta tiempo. Si en cada acierto creáramos 12 cubos nuevos
// y después los borráramos, el juego podría ir a tirones. Por eso, cuando un pedacito termina
// su animación, NO se borra: se esconde y se guarda en una pila ("libres") para reutilizarlo
// en la próxima explosión. Esa técnica se llama "object pooling".
public class Efectos : MonoBehaviour
{
    class Fragmento
    {
        public Transform transform;
        public Renderer renderer;
        public Vector3 velocidad;
        public float vida, vidaTotal, tamano;
    }

    readonly List<Fragmento> activos = new List<Fragmento>();
    readonly Stack<Fragmento> libres = new Stack<Fragmento>();
    readonly Dictionary<Color, Material> materiales = new Dictionary<Color, Material>();
    Material materialBase;

    public void Inicializar(Material baseMat) => materialBase = baseMat;

    Material MaterialDe(Color c)
    {
        if (!materiales.TryGetValue(c, out Material m))
        {
            m = new Material(materialBase) { color = c };
            materiales[c] = m;
        }
        return m;
    }

    Fragmento Obtener()
    {
        if (libres.Count > 0)
        {
            Fragmento f = libres.Pop();
            f.transform.gameObject.SetActive(true);
            return f;
        }

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Fragmento";
        go.layer = 2; // Ignore Raycast: los disparos no chocan con los fragmentos
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        return new Fragmento { transform = go.transform, renderer = go.GetComponent<Renderer>() };
    }

    public void Explosion(Vector3 posicion, Color color, int cantidad = 12, float tamano = 0.11f)
    {
        Material m = MaterialDe(color);
        for (int i = 0; i < cantidad; i++)
        {
            Fragmento f = Obtener();
            f.renderer.sharedMaterial = m;
            f.transform.position = posicion + Random.insideUnitSphere * 0.1f;
            f.transform.rotation = Random.rotation;
            f.velocidad = Random.onUnitSphere * Random.Range(2.5f, 6.5f) + Vector3.up * 1.5f;
            f.vidaTotal = f.vida = Random.Range(0.25f, 0.45f);
            f.tamano = tamano * Random.Range(0.7f, 1.3f);
            activos.Add(f);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = activos.Count - 1; i >= 0; i--)
        {
            Fragmento f = activos[i];
            f.vida -= dt;
            if (f.vida <= 0f)
            {
                f.transform.gameObject.SetActive(false);
                activos.RemoveAt(i);
                libres.Push(f);
                continue;
            }
            f.velocidad += Physics.gravity * 0.7f * dt;
            f.transform.position += f.velocidad * dt;
            f.transform.localScale = Vector3.one * (f.tamano * (f.vida / f.vidaTotal));
        }
    }

    public void LimpiarTodo()
    {
        foreach (Fragmento f in activos)
        {
            f.transform.gameObject.SetActive(false);
            libres.Push(f);
        }
        activos.Clear();
    }
}
