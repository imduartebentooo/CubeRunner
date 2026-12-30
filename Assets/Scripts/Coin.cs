using UnityEngine;

/// <summary>
/// Moeda dourada: roda sobre si própria, flutua ligeiramente e é recolhida quando
/// o cubo entra no seu Collider (Is Trigger ligado).
/// </summary>
public class Coin : MonoBehaviour
{
    public float spinSpeed = 200f;
    public float bobHeight = 0.15f;
    public float bobSpeed = 3f;

    const float CollectDuration = 0.25f;

    bool collected;
    float baseY;
    float phase;
    float collectTimer;

    void Start()
    {
        baseY = transform.position.y;
        phase = Random.value * 6.28f;
    }

    void Update()
    {
        if (collected)
        {
            collectTimer += Time.deltaTime;
            float k = collectTimer / CollectDuration;
            transform.localScale = Vector3.one * Mathf.Lerp(1.3f, 0f, k);
            transform.Translate(0f, Time.deltaTime * 4f, 0f, Space.World);
            if (k >= 1f) Destroy(gameObject);
            return;
        }

        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        Vector3 p = transform.position;
        p.y = baseY + Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight;
        transform.position = p;
    }

    public void Collect()
    {
        if (collected) return;
        collected = true;

        Collider c = GetComponent<Collider>();
        if (c != null) c.enabled = false;

        if (GameManager.Instance != null) GameManager.Instance.AddCoin();
    }
}
