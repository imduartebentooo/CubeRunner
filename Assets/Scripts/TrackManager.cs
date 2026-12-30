using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pista infinita: mantém alguns segmentos à frente do cubo e reutiliza os que ficaram para trás.
/// Em cada segmento cria "filas" de obstáculos com um corredor livre (gap) e linhas de moedas.
/// </summary>
public class TrackManager : MonoBehaviour
{
    [Header("Referências")]
    public PlayerController player;
    public GameObject segmentPrefab;
    public GameObject[] obstaclePrefabs;
    public GameObject coinPrefab;
    public Material floorMaterialA;
    public Material floorMaterialB;
    public Material coinMaterial;

    [Header("Pista")]
    public int segmentCount = 7;
    public float segmentLength = 40f;
    public float trackHalfWidth = 4.5f;
    public float recycleDistanceBehind = 40f;
    public float safeZone = 55f;                 // sem obstáculos no início

    [Header("Dificuldade (aumenta com a distância)")]
    public float difficultyDistance = 2000f;
    public float rowIntervalStart = 1.7f;        // segundos entre filas de obstáculos (início)
    public float rowIntervalEnd = 0.6f;          // segundos entre filas (dificuldade máxima)
    public float minRowSpacing = 11f;
    public float gapHalfStart = 2.2f;            // metade da largura do corredor livre
    public float gapHalfEnd = 1.5f;
    public float maxGapShift = 4.5f;

    [Header("Moedas")]
    public float coinSpacing = 4f;                              // metros entre moedas
    [Range(0f, 1f)] public float coinRowChance = 0.55f;         // probabilidade de um troço ter moedas
    [Range(0f, 1f)] public float coinChance = 0.85f;            // probabilidade de cada moeda aparecer
    public float coinHeight = 0.9f;

    readonly List<TrackSegment> segments = new List<TrackSegment>();
    int segmentIndex;
    float nextRowZ;
    float lastGap;
    float lastRowZ;
    bool hasLastRow;

    void Awake()
    {
        // As moedas brilham (emissão); garantimos que o "keyword" está ativo
        if (coinMaterial != null) coinMaterial.EnableKeyword("_EMISSION");
    }

    float Difficulty(float z)
    {
        return Mathf.Clamp01(z / difficultyDistance);
    }

    /// <summary>(Re)constrói a pista desde o início. Chamado no arranque e ao reiniciar.</summary>
    public void Build()
    {
        // Reaproveita segmentos que já estejam na cena (filhos deste objeto)
        if (segments.Count == 0)
        {
            TrackSegment[] existentes = GetComponentsInChildren<TrackSegment>(true);
            segments.AddRange(existentes);
        }
        while (segments.Count < segmentCount)
        {
            GameObject go = Instantiate(segmentPrefab, transform);
            segments.Add(go.GetComponent<TrackSegment>());
        }

        segments.Sort((a, b) => a.StartZ.CompareTo(b.StartZ));

        segmentIndex = 0;
        hasLastRow = false;
        lastGap = 0f;
        nextRowZ = safeZone;

        for (int i = 0; i < segments.Count; i++)
        {
            TrackSegment seg = segments[i];
            seg.gameObject.SetActive(true);
            seg.SetStartZ(-segmentLength + i * segmentLength);
            seg.SetFloorMaterial(segmentIndex % 2 == 0 ? floorMaterialA : floorMaterialB);
            segmentIndex++;
            seg.ClearContent();
            Populate(seg);
        }
    }

    void Update()
    {
        if (player == null || segments.Count == 0) return;
        float pz = player.transform.position.z;
        while (pz - (segments[0].StartZ + segmentLength) > recycleDistanceBehind)
            RecycleFirst();
    }

    void RecycleFirst()
    {
        TrackSegment seg = segments[0];
        segments.RemoveAt(0);
        float newZ = segments[segments.Count - 1].StartZ + segmentLength;
        seg.SetStartZ(newZ);
        seg.SetFloorMaterial(segmentIndex % 2 == 0 ? floorMaterialA : floorMaterialB);
        segmentIndex++;
        seg.ClearContent();
        Populate(seg);
        segments.Add(seg);
    }

    // ---------------------------------------------------------------- conteúdo

    float RowSpacing(float z)
    {
        float d = Difficulty(z);
        float interval = Mathf.Lerp(rowIntervalStart, rowIntervalEnd, d);
        float speed = player != null ? player.TargetSpeedAt(z) : 15f;
        return Mathf.Max(minRowSpacing, speed * interval);
    }

    void Populate(TrackSegment seg)
    {
        float end = seg.StartZ + segmentLength;
        while (nextRowZ < end)
        {
            if (nextRowZ >= seg.StartZ) SpawnRow(seg, nextRowZ);
            nextRowZ += RowSpacing(nextRowZ);
        }
    }

    void SpawnRow(TrackSegment seg, float z)
    {
        float d = Difficulty(z);
        float half = Mathf.Lerp(gapHalfStart, gapHalfEnd, d);
        float interval = Mathf.Lerp(rowIntervalStart, rowIntervalEnd, d);
        float lateral = player != null ? player.lateralSpeed : 11f;

        // O corredor livre nunca "salta" mais do que o cubo consegue percorrer
        float shiftMax = Mathf.Min(maxGapShift, (2f * half - 1f) + 0.6f * lateral * interval);
        float limit = trackHalfWidth - half;
        float gap = Mathf.Clamp(lastGap + Random.Range(-shiftMax, shiftMax), -limit, limit);

        // Obstáculos à esquerda e à direita do corredor livre
        PlaceObstacle(seg, -trackHalfWidth, gap - half, z);
        PlaceObstacle(seg, gap + half, trackHalfWidth, z);

        // Moedas: caminho suave desde o corredor anterior até este
        float zA = hasLastRow ? lastRowZ + 2.5f : z - 14f;
        float zB = z - 2.5f;
        float xA = hasLastRow ? lastGap : gap;
        if (zB > zA && Random.value < coinRowChance)
        {
            int n = Mathf.Max(1, Mathf.FloorToInt((zB - zA) / coinSpacing) + 1);
            for (int i = 0; i < n; i++)
            {
                if (Random.value > coinChance) continue;
                float t = n == 1 ? 0.5f : (float)i / (n - 1);
                float s = t * t * (3f - 2f * t);
                SpawnCoin(seg, Mathf.Lerp(xA, gap, s), Mathf.Lerp(zA, zB, t));
            }
        }

        lastGap = gap;
        lastRowZ = z;
        hasLastRow = true;
    }

    void PlaceObstacle(TrackSegment seg, float xMin, float xMax, float z)
    {
        float w = xMax - xMin;
        if (w < 0.9f) return;
        if (Random.value < 0.12f) return;       // às vezes deixa o lado vazio

        float width, x;
        if (w < 2.2f || Random.value < 0.55f)
        {
            width = w;                          // parede que ocupa todo o lado
            x = (xMin + xMax) * 0.5f;
        }
        else
        {
            width = Random.Range(1.2f, Mathf.Min(w - 0.4f, 3.2f));   // bloco mais pequeno
            x = Random.Range(xMin + width * 0.5f, xMax - width * 0.5f);
        }

        bool alto = width <= 1.6f && Random.value < 0.3f;             // pilar alto
        float height = alto ? 3f : Random.Range(1.0f, 1.7f);
        float depth = Random.Range(1.0f, 2.0f);

        GameObject prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
        GameObject o = Instantiate(prefab, seg.content);
        o.transform.position = new Vector3(x, height * 0.5f, z);
        o.transform.localScale = new Vector3(width, height, depth);
    }

    void SpawnCoin(TrackSegment seg, float x, float z)
    {
        GameObject c = Instantiate(coinPrefab, seg.content);
        c.transform.position = new Vector3(x, coinHeight, z);
    }
}
