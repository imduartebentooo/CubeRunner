using UnityEngine;

/// <summary>
/// Um pedaço da pista (40 m). O TrackManager reutiliza estes segmentos
/// à medida que o cubo avança, criando uma pista infinita.
/// </summary>
public class TrackSegment : MonoBehaviour
{
    public Renderer floorRenderer;   // malha do chão (para alternar o tom de cinzento)
    public Transform content;        // aqui dentro nascem obstáculos e moedas

    public float StartZ { get { return transform.position.z; } }

    public void SetStartZ(float z)
    {
        transform.position = new Vector3(0f, 0f, z);
    }

    public void SetFloorMaterial(Material m)
    {
        if (floorRenderer != null && m != null) floorRenderer.sharedMaterial = m;
    }

    public void ClearContent()
    {
        if (content == null) return;
        for (int i = content.childCount - 1; i >= 0; i--)
            Destroy(content.GetChild(i).gameObject);
    }
}
