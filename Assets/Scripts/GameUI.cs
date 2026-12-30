using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interface: HUD (moedas e distância), dica de controlos e ecrã de Game Over com botão de reinício.
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("HUD")]
    public Text coinsText;
    public Text distanceText;
    public GameObject hintPanel;
    public float hintDuration = 7f;

    [Header("Game Over")]
    public GameObject gameOverPanel;
    public Text finalDistanceText;
    public Text finalCoinsText;
    public Text bestText;
    public Button restartButton;

    int lastCoins = -1;
    int lastDistance = -1;
    float hintTimer;

    void Awake()
    {
        // Se por algum motivo o tipo de letra não carregou, usa o do sistema
        Font fallback = null;
        foreach (Text t in GetComponentsInChildren<Text>(true))
        {
            if (t.font != null) continue;
            if (fallback == null)
            {
                try { fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                if (fallback == null) fallback = Font.CreateDynamicFontFromOSFont("Arial", 16);
            }
            t.font = fallback;
        }

        if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    void Update()
    {
        if (hintPanel != null && hintPanel.activeSelf)
        {
            hintTimer -= Time.deltaTime;
            if (hintTimer <= 0f) hintPanel.SetActive(false);
        }
    }

    public void ShowHud()
    {
        lastCoins = -1;
        lastDistance = -1;
        hintTimer = hintDuration;
        if (hintPanel != null) hintPanel.SetActive(true);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        UpdateHud(0, 0f);
    }

    public void UpdateHud(int coins, float distance)
    {
        int d = Mathf.FloorToInt(distance);
        if (coins != lastCoins)
        {
            lastCoins = coins;
            if (coinsText != null) coinsText.text = "MOEDAS  " + coins;
        }
        if (d != lastDistance)
        {
            lastDistance = d;
            if (distanceText != null) distanceText.text = d + " m";
        }
    }

    public void ShowGameOver(float distance, int coins, float best, bool novoRecorde)
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        if (finalDistanceText != null) finalDistanceText.text = "Distância: " + Mathf.FloorToInt(distance) + " m";
        if (finalCoinsText != null) finalCoinsText.text = "Moedas: " + coins;
        if (bestText != null)
            bestText.text = novoRecorde ? "NOVO RECORDE!" : "Recorde: " + Mathf.FloorToInt(best) + " m";
    }

    void OnRestartClicked()
    {
        if (GameManager.Instance != null) GameManager.Instance.RestartGame();
    }
}
