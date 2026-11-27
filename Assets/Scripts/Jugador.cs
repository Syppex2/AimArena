using UnityEngine;

// Jugador en primera persona: cámara con el mouse, movimiento con WASD, salto y gravedad.
// Basado en los scripts de Movimiento de personaje y Manejo de cámara de la unidad 2.
[RequireComponent(typeof(CharacterController))]
public class Jugador : MonoBehaviour
{
    public Camera camara;
    public bool controlActivo;   // Si el mouse mueve la cámara
    public bool puedeMoverse;    // Si WASD y el salto están habilitados (modos con movimiento)

    public float velocidadMovimiento = 6.5f;
    public float alturaSalto = 1.25f;
    public float gravedad = -22f;

    CharacterController controlador;
    float giroHorizontal, giroVertical;
    Vector3 velocidadVertical;

    public static Jugador Crear()
    {
        GameObject go = new GameObject("Jugador");
        CharacterController cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;

        GameObject cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        cam.transform.SetParent(go.transform, false);
        cam.transform.localPosition = new Vector3(0f, Arena.AlturaOjos, 0f);
        Camera c = cam.AddComponent<Camera>();
        c.nearClipPlane = 0.05f;
        c.farClipPlane = 200f;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Arena.ColorFondo;
        cam.AddComponent<AudioListener>();

        Jugador j = go.AddComponent<Jugador>();
        j.camara = c;
        return j;
    }

    void Awake() => controlador = GetComponent<CharacterController>();

    // Ubica al jugador en una posición, mirando en una dirección (grados)
    public void Colocar(Vector3 posicion, float direccion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        giroHorizontal = direccion;
        giroVertical = 0f;
        velocidadVertical = Vector3.zero;
        AplicarRotacion();
    }

    // Para la cámara animada del menú principal
    public void Mirar(float horizontal, float vertical)
    {
        giroHorizontal = horizontal;
        giroVertical = vertical;
        AplicarRotacion();
    }

    void Update()
    {
        camara.fieldOfView = Configuracion.CampoVision;

        if (controlActivo)
        {
            float s = Configuracion.Sensibilidad;
            giroHorizontal += Entrada.MouseX() * s;
            giroVertical -= Entrada.MouseY() * s;
            giroVertical = Mathf.Clamp(giroVertical, -89f, 89f);
            AplicarRotacion();
        }

        Vector3 desplazamiento = Vector3.zero;
        if (controlActivo && puedeMoverse)
        {
            Vector3 direccion = transform.right * Entrada.Horizontal() + transform.forward * Entrada.Vertical();
            if (direccion.sqrMagnitude > 1f) direccion.Normalize(); // En diagonal no va más rápido
            desplazamiento = direccion * (velocidadMovimiento * Time.deltaTime);

            if (controlador.isGrounded && Entrada.Saltar())
                velocidadVertical.y = Mathf.Sqrt(alturaSalto * -2f * gravedad);
        }

        if (controlador.isGrounded && velocidadVertical.y < 0f) velocidadVertical.y = -2f;
        velocidadVertical.y += gravedad * Time.deltaTime;

        // Un solo Move por frame para que el CharacterController detecte bien el suelo
        controlador.Move(desplazamiento + velocidadVertical * Time.deltaTime);
    }

    void AplicarRotacion()
    {
        transform.rotation = Quaternion.Euler(0f, giroHorizontal, 0f);
        camara.transform.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    // Rayo desde el centro de la pantalla (la mira). Ignora la capa "Ignore Raycast".
    public bool Apuntar(out RaycastHit golpe)
    {
        Transform c = camara.transform;
        return Physics.Raycast(c.position, c.forward, out golpe, 250f, ~(1 << 2), QueryTriggerInteraction.Ignore);
    }
}
