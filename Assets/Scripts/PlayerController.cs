using UnityEngine;

/// <summary>
/// CUBE RUNNER - Controlo do cubo vermelho (jogador).
///
/// MATÉRIA DA AULA usada aqui:
///  - Rigidbody (Use Gravity, Mass, Drag, Angular Drag, Interpolate, Collision Detection, Constraints)
///  - AddForce() para mover o cubo (o cubo é empurrado por FORÇAS, não é teletransportado)
///  - Colliders: OnCollisionEnter (obstáculos) e OnTriggerEnter (moedas)
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimento para a frente (automático)")]
    public float startSpeed = 12f;            // velocidade inicial (m/s)
    public float maxSpeed = 28f;              // velocidade máxima
    public float metersPerSpeedStep = 100f;   // a cada X metros o cubo ganha +1 m/s
    public float forwardResponse = 12f;       // quão depressa a força "persegue" a velocidade alvo
    public float maxForwardAcceleration = 40f;

    [Header("Movimento lateral (A / D ou setas)")]
    public float lateralSpeed = 11f;          // velocidade lateral máxima
    public float lateralResponse = 14f;       // reação da força lateral
    public float maxLateralAcceleration = 60f;
    public float steerSmoothing = 6f;         // suavização do input (maior = mais rápido)
    public float trackLimit = 3.95f;          // limite lateral (as grades ficam em x = ±4.5)

    [Header("Efeito visual")]
    public Transform visual;                  // filho com a malha (inclina nas viragens)
    public float leanAngle = 14f;

    public bool IsAlive { get; private set; } = true;

    Rigidbody rb;
    Vector3 startPosition;
    float steer;                              // input suavizado entre -1 e 1

    // Compatível com Unity 2022 (velocity) e Unity 6 (linearVelocity)
    Vector3 Velocity
    {
        get
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }
        set
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = value;
#else
            rb.velocity = value;
#endif
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        startPosition = transform.position;

        // Garantias (os mesmos valores já estão no Inspector do Rigidbody):
        rb.useGravity = true;                                          // Use Gravity
        rb.isKinematic = false;                                        // Is Kinematic desligado
        rb.interpolation = RigidbodyInterpolation.Interpolate;         // movimento suave
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // não atravessa obstáculos
        rb.constraints = RigidbodyConstraints.FreezeRotation;          // o cubo não tomba

        // Pouco atrito para o cubo deslizar pela pista
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            var mat = col.material;
            mat.dynamicFriction = 0.05f;
            mat.staticFriction = 0.05f;
        }
    }

    /// <summary>Velocidade alvo para uma dada distância percorrida (usada também pelo TrackManager).</summary>
    public float TargetSpeedAt(float z)
    {
        float meters = Mathf.Max(0f, z - startPosition.z);
        return Mathf.Min(maxSpeed, startSpeed + meters / metersPerSpeedStep);
    }

    void Update()
    {
        float input = 0f;
        if (IsAlive)
        {
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) input -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) input += 1f;
        }

        // Suaviza o input para o movimento nunca ser brusco
        steer = Mathf.MoveTowards(steer, input, Time.deltaTime * steerSmoothing);

        if (visual != null && IsAlive)
        {
            Quaternion alvo = Quaternion.Euler(0f, steer * leanAngle * 0.5f, -steer * leanAngle);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, alvo, Time.deltaTime * 10f);
        }
    }

    void FixedUpdate()
    {
        if (!IsAlive) return;

        Vector3 v = Velocity;

        // 1) Avanço automático: força proporcional à diferença entre velocidade alvo e atual
        float alvoZ = TargetSpeedAt(rb.position.z);
        float az = Mathf.Clamp((alvoZ - v.z) * forwardResponse, -maxForwardAcceleration, maxForwardAcceleration);

        // 2) Movimento lateral: o mesmo princípio, com a velocidade lateral desejada
        float alvoX = steer * lateralSpeed;
        float ax = Mathf.Clamp((alvoX - v.x) * lateralResponse, -maxLateralAcceleration, maxLateralAcceleration);

        // AddForce com ForceMode.Acceleration (ignora a massa; com ForceMode.Force a massa influenciaria)
        rb.AddForce(new Vector3(ax, 0f, az), ForceMode.Acceleration);

        // 3) Limites laterais da pista
        Vector3 p = rb.position;
        if (Mathf.Abs(p.x) > trackLimit)
        {
            p.x = Mathf.Sign(p.x) * trackLimit;
            rb.position = p;
            v = Velocity;
            if (Mathf.Sign(v.x) == Mathf.Sign(p.x))
            {
                v.x = 0f;
                Velocity = v;
            }
        }

        // 4) Segurança: se cair da pista, perde
        if (p.y < -5f) Die();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!IsAlive) return;
        if (collision.collider.GetComponentInParent<Obstacle>() != null) Die();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsAlive) return;
        Coin coin = other.GetComponentInParent<Coin>();
        if (coin != null) coin.Collect();
    }

    public void Die()
    {
        if (!IsAlive) return;
        IsAlive = false;

        // Constraints: libertamos a rotação e o cubo tomba com o impacto
        rb.constraints = RigidbodyConstraints.None;
        if (visual != null) visual.localRotation = Quaternion.identity;
        rb.AddForce(new Vector3(Random.Range(-2f, 2f), 5f, -3f), ForceMode.Impulse);
        rb.AddTorque(Random.insideUnitSphere * 6f, ForceMode.Impulse);

        if (GameManager.Instance != null) GameManager.Instance.OnPlayerDied();
    }

    public void ResetPlayer()
    {
        IsAlive = true;
        steer = 0f;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        Velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = startPosition;
        rb.rotation = Quaternion.identity;
        transform.SetPositionAndRotation(startPosition, Quaternion.identity);
        if (visual != null) visual.localRotation = Quaternion.identity;
        Physics.SyncTransforms();
        rb.WakeUp();
    }
}
