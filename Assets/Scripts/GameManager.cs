using System.Collections;
using UnityEngine;

/// <summary>
/// Controla o estado do jogo: menu inicial, pontuação, distância, Game Over e reinício.
/// Também cria os sons (gerados por código, não precisa de ficheiros de áudio).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Referências")]
    public PlayerController player;
    public TrackManager track;
    public GameUI ui;
    public CameraFollow cameraFollow;

    [Header("Definições")]
    public float gameOverDelay = 1.1f;          // tempo para ver o cubo a tombar

    public int Coins { get; private set; }
    public float Distance { get; private set; }
    public float BestDistance { get; private set; }
    public bool IsPlaying { get; private set; }
    public bool InMenu { get; private set; }

    const string BestKey = "CubeRunner_BestDistance";

    AudioSource audioSource;
    AudioClip coinClip;
    AudioClip crashClip;
    float startZ;
    bool gameOverShown;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        coinClip = MakeClip("coin", 900f, 1500f, 0.18f, 0.35f, 0f);
        crashClip = MakeClip("crash", 140f, 40f, 0.5f, 0.6f, 0.55f);
    }

    void Start()
    {
        BestDistance = PlayerPrefs.GetFloat(BestKey, 0f);
        startZ = player.transform.position.z;
        ShowMenu();
    }

    void Update()
    {
        if (InMenu)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) PlayFromMenu();
            return;
        }

        if (IsPlaying)
        {
            Distance = Mathf.Max(0f, player.transform.position.z - startZ);
            ui.UpdateHud(Coins, Distance);
        }

        if (Input.GetKeyDown(KeyCode.Escape)) ShowMenu();
        else if (Input.GetKeyDown(KeyCode.R)) RestartGame();
        else if (gameOverShown && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            RestartGame();
    }

    /// <summary>Mostra o menu inicial, com a pista pronta e o cubo parado atrás.</summary>
    public void ShowMenu()
    {
        StopAllCoroutines();
        PrepareRun();
        InMenu = true;
        IsPlaying = false;
        player.enabled = false;                 // sem forças: o cubo fica parado
        ui.ShowMenu(BestDistance);
    }

    /// <summary>Botão JOGAR (ou ESPAÇO / ENTER) no menu inicial.</summary>
    public void PlayFromMenu()
    {
        if (InMenu) StartRun();
    }

    /// <summary>Botão SAIR no menu inicial.</summary>
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void StartRun()
    {
        PrepareRun();
        InMenu = false;
        player.enabled = true;
        ui.ShowHud();
        IsPlaying = true;
    }

    /// <summary>Repõe pontuação, cubo, pista e câmara no início.</summary>
    void PrepareRun()
    {
        Coins = 0;
        Distance = 0f;
        gameOverShown = false;

        player.ResetPlayer();
        track.Build();
        if (cameraFollow != null) cameraFollow.Snap();
    }

    public void RestartGame()
    {
        StopAllCoroutines();
        StartRun();
    }

    public void AddCoin()
    {
        if (!IsPlaying) return;
        Coins++;
        Play(coinClip);
    }

    public void OnPlayerDied()
    {
        if (!IsPlaying) return;
        IsPlaying = false;

        bool novoRecorde = Distance > BestDistance;
        if (novoRecorde)
        {
            BestDistance = Distance;
            PlayerPrefs.SetFloat(BestKey, BestDistance);
            PlayerPrefs.Save();
        }

        Play(crashClip);
        StartCoroutine(GameOverRoutine(novoRecorde));
    }

    IEnumerator GameOverRoutine(bool novoRecorde)
    {
        yield return new WaitForSeconds(gameOverDelay);
        gameOverShown = true;
        ui.ShowGameOver(Distance, Coins, BestDistance, novoRecorde);
    }

    void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    static AudioClip MakeClip(string clipName, float f0, float f1, float duration, float volume, float noise)
    {
        const int rate = 44100;
        int n = Mathf.CeilToInt(rate * duration);
        float[] data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float f = Mathf.Lerp(f0, f1, t);
            phase += 2f * Mathf.PI * f / rate;
            float env = (1f - t) * (1f - t);
            float s = Mathf.Sin(phase) * (1f - noise) + (Random.value * 2f - 1f) * noise;
            data[i] = s * env * volume;
        }
        AudioClip clip = AudioClip.Create(clipName, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
