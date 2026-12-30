using UnityEngine;

/// <summary>
/// Céu (Skybox), nevoeiro e sombras suaves. Cria um Skybox "Procedural" azul claro
/// e ajusta a iluminação. Podes mudar os valores no Inspector (ou desligar a opção
/// e editar o Skybox em Window > Rendering > Lighting > Environment).
/// </summary>
public class EnvironmentSetup : MonoBehaviour
{
    [Header("Skybox")]
    public bool useCustomSkybox = true;
    public Color skyTint = new Color(0.5f, 0.5f, 0.5f, 1f);   // neutro = azul natural (um tom azulado aqui deixa o horizonte verde)
    public Color groundColor = new Color(0.47f, 0.56f, 0.68f, 1f);
    [Range(0f, 3f)] public float exposure = 1.9f;
    [Range(0f, 5f)] public float atmosphereThickness = 0.65f;
    [Range(0f, 1f)] public float sunSize = 0.05f;

    [Header("Nevoeiro (esconde o fim da pista)")]
    public bool useFog = true;
    public Color fogColor = new Color(0.72f, 0.84f, 0.96f, 1f);
    public float fogStart = 60f;
    public float fogEnd = 200f;

    [Header("Sombras")]
    public bool forceSoftShadows = true;
    public float shadowDistance = 90f;

    void Awake()
    {
        if (useCustomSkybox)
        {
            Shader sh = Shader.Find("Skybox/Procedural");
            if (sh != null)
            {
                Material m = new Material(sh);
                m.SetColor("_SkyTint", skyTint);
                m.SetColor("_GroundColor", groundColor);
                m.SetFloat("_Exposure", exposure);
                m.SetFloat("_AtmosphereThickness", atmosphereThickness);
                m.SetFloat("_SunSize", sunSize);
                RenderSettings.skybox = m;
                DynamicGI.UpdateEnvironment();
            }
        }

        RenderSettings.fog = useFog;
        if (useFog)
        {
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
        }

        if (forceSoftShadows)
        {
            QualitySettings.shadows = ShadowQuality.All;      // sombras suaves
            QualitySettings.shadowDistance = shadowDistance;
        }
    }
}
