using UnityEngine;

/// <summary>
/// Câmara atrás e ligeiramente acima do cubo. Segue de forma suave nos lados
/// e aumenta um pouco o campo de visão com a velocidade.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 4.2f, -8f);
    [Range(0f, 1f)] public float lateralFollow = 0.55f;
    public float lateralSmoothTime = 0.18f;
    public float lookAhead = 14f;
    public float lookHeight = 0.8f;
    public float rotationSharpness = 8f;

    [Header("Campo de visão")]
    public float baseFov = 60f;
    public float maxFov = 70f;
    public float fovSharpness = 3f;

    Camera cam;
    float velX;
    float lastZ;
    float speed;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 t = target.position;
        Vector3 pos = transform.position;
        pos.x = Mathf.SmoothDamp(pos.x, t.x * lateralFollow + offset.x, ref velX, lateralSmoothTime);
        pos.y = offset.y;
        pos.z = t.z + offset.z;
        transform.position = pos;

        Vector3 lookPoint = new Vector3(t.x * lateralFollow, lookHeight, t.z + lookAhead);
        Quaternion wanted = Quaternion.LookRotation(lookPoint - pos, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, wanted, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float dz = Mathf.Clamp((t.z - lastZ) / dt, 0f, 60f);
        lastZ = t.z;
        speed = Mathf.Lerp(speed, dz, 1f - Mathf.Exp(-4f * dt));

        float k = Mathf.InverseLerp(10f, 28f, speed);
        float fovAlvo = Mathf.Lerp(baseFov, maxFov, k);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovAlvo, 1f - Mathf.Exp(-fovSharpness * dt));
    }

    /// <summary>Coloca a câmara logo na posição certa (usado ao reiniciar o jogo).</summary>
    public void Snap()
    {
        if (target == null) return;
        velX = 0f;
        speed = 0f;
        lastZ = target.position.z;
        Vector3 t = target.position;
        Vector3 pos = new Vector3(t.x * lateralFollow + offset.x, offset.y, t.z + offset.z);
        transform.position = pos;
        Vector3 lookPoint = new Vector3(t.x * lateralFollow, lookHeight, t.z + lookAhead);
        transform.rotation = Quaternion.LookRotation(lookPoint - pos, Vector3.up);
        if (cam != null) cam.fieldOfView = baseFov;
    }
}
