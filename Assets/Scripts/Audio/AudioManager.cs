using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sound Effects si muzica (Sprint 3).
///
/// Se creeaza singur la pornirea jocului (din Resources/Audio/SoundLibrary) si ramane
/// intre scene, deci muzica nu se reia la fiecare nivel. Nu trebuie pus in nicio scena.
///
/// La fiecare scena incarcata se leaga automat de:
///   - ProjectileLauncher  -> sunet de lansare; proiectilele primesc ImpactSound
///   - PhysicsBlock        -> ImpactSound (impact + spargere, dupa material)
///   - GameManager         -> sunet de victorie / infrangere (muzica scade)
///
/// Volumul vine din setarile din meniul de pauza (PauseMenuUI) si se aplica prin
/// Audio Mixer (grupurile Music si SFX). Daca mixer-ul lipseste, volumul se aplica
/// direct pe surse, deci jocul are sunet oricum.
///
/// Alte sisteme pot reda sunete prin AudioManager.PlayExplosionAt / PlayImpactAt / PlayBreakAt
/// (ex. butoaiele cu praf de pusca).
/// </summary>
[DefaultExecutionOrder(-50)]
public class AudioManager : MonoBehaviour
{
    public const string MusicVolumeKey = "CastleCrash.MusicVolume";
    public const string SfxVolumeKey = "CastleCrash.SfxVolume";
    private const string LibraryResource = "Audio/SoundLibrary";
    private const float MinDecibels = -80f;

    public static AudioManager Instance { get; private set; }

    [SerializeField] private SoundLibrary library;

    [Header("Voci")]
    [SerializeField, Min(1)] private int voices = 16;
    [Tooltip("Acelasi clip nu se reda de doua ori la un interval mai mic (multe blocuri care cad deodata).")]
    [SerializeField, Min(0f)] private float sameClipInterval = 0.05f;
    [Tooltip("Cat de mult se aude in stanga / dreapta in functie de pozitia pe ecran.")]
    [SerializeField, Range(0f, 1f)] private float stereoWidth = 0.35f;
    [Tooltip("La inceputul nivelului blocurile se aseaza; impacturile din aceasta perioada nu se aud.")]
    [SerializeField, Min(0f)] private float impactMuteAfterLoad = 0.75f;

    [Header("Muzica")]
    [Tooltip("Volumul muzicii (fractie) cat timp se aude jingle-ul de victorie / infrangere.")]
    [SerializeField, Range(0f, 1f)] private float musicDuckOnLevelEnd = 0.35f;
    [SerializeField, Min(0.01f)] private float musicDuckSpeed = 2f;

    public SoundLibrary Library => library;
    public float MusicVolume { get; private set; } = 1f;
    public float SfxVolume { get; private set; } = 1f;
    /// <summary>true daca volumul se aplica prin Audio Mixer (parametrii expusi au fost gasiti).</summary>
    public bool UsingMixer { get; private set; }

    private AudioSource musicSource;
    private AudioSource[] sfxSources;
    private int nextVoice;
    private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();
    private readonly HashSet<int> hookedScenes = new HashSet<int>();
    private float musicDuck = 1f;
    private float musicDuckTarget = 1f;
    private float sceneLoadTime;

    // ------------------------------------------------------------------ pornire

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;

        var lib = Resources.Load<SoundLibrary>(LibraryResource);
        if (lib == null)
        {
            Debug.LogWarning($"AudioManager: lipseste Resources/{LibraryResource}; jocul nu va avea sunet.");
            return;
        }

        var go = new GameObject("AudioManager");
        go.SetActive(false); // Awake abia dupa ce are library
        go.AddComponent<AudioManager>().library = lib;
        go.SetActive(true);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        MusicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
        SfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);
        CreateSources();

        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    private void Start()
    {
        // AudioMixer.SetFloat nu are efect in Awake, de aceea volumul se aplica abia aici.
        AudioListener.volume = 1f;
        ApplyVolumes();
        PlayMusic();
        HookScene(SceneManager.GetActiveScene());
    }

    private void CreateSources()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.priority = 0;
        musicSource.outputAudioMixerGroup = library != null ? library.MusicGroup : null;

        sfxSources = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.outputAudioMixerGroup = library != null ? library.SfxGroup : null;
            sfxSources[i] = s;
        }
    }

    private void Update()
    {
        if (Mathf.Approximately(musicDuck, musicDuckTarget)) return;
        musicDuck = Mathf.MoveTowards(musicDuck, musicDuckTarget, musicDuckSpeed * Time.unscaledDeltaTime);
        UpdateMusicSourceVolume();
    }

    // ------------------------------------------------------------------ volum

    /// <summary>Aplica volumul (0..1) pentru muzica si efecte. Il apeleaza meniul de pauza.</summary>
    public static void SetVolumes(float music, float sfx)
    {
        if (Instance == null) return;
        Instance.MusicVolume = Mathf.Clamp01(music);
        Instance.SfxVolume = Mathf.Clamp01(sfx);
        Instance.ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        UsingMixer = false;
        if (library != null && library.Mixer != null)
        {
            bool music = library.Mixer.SetFloat(library.MusicVolumeParameter, ToDecibels(MusicVolume));
            bool sfx = library.Mixer.SetFloat(library.SfxVolumeParameter, ToDecibels(SfxVolume));
            UsingMixer = music && sfx;
            if (!UsingMixer)
                Debug.LogWarning("AudioManager: parametrii de volum nu sunt expusi in mixer; volumul se aplica direct pe surse.", library.Mixer);
        }
        UpdateMusicSourceVolume();
    }

    private void UpdateMusicSourceVolume()
    {
        if (musicSource == null || library == null) return;
        float user = UsingMixer ? 1f : MusicVolume;
        musicSource.volume = library.MusicVolume * user * musicDuck;
    }

    private static float ToDecibels(float linear) =>
        linear <= 0.0001f ? MinDecibels : Mathf.Max(MinDecibels, 20f * Mathf.Log10(linear));

    // ------------------------------------------------------------------ muzica

    private void PlayMusic()
    {
        if (library == null || library.Music == null) return;
        if (musicSource.isPlaying && musicSource.clip == library.Music) return; // deja porneste
        musicSource.clip = library.Music;
        musicSource.Play();
    }

    // ------------------------------------------------------------------ redare

    /// <summary>Reda un sunet; position (world) da doar panoramarea stanga / dreapta.</summary>
    public void Play(SoundLibrary.Sound sound, Vector2? position = null, float volumeScale = 1f, float pitchScale = 1f)
    {
        if (sound == null || volumeScale <= 0f) return;
        AudioClip clip = sound.Pick();
        if (clip == null) return;

        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(clip, out float last) && now - last < sameClipInterval) return;
        lastPlayed[clip] = now;

        AudioSource source = NextVoice();
        source.clip = clip;
        source.volume = Mathf.Clamp01(sound.volume * volumeScale * (UsingMixer ? 1f : SfxVolume));
        source.pitch = sound.PickPitch() * pitchScale;
        source.panStereo = position.HasValue ? PanFor(position.Value) : 0f;
        source.Play();
    }

    private AudioSource NextVoice()
    {
        for (int i = 0; i < sfxSources.Length; i++)
        {
            AudioSource s = sfxSources[(nextVoice + i) % sfxSources.Length];
            if (!s.isPlaying)
            {
                nextVoice = (nextVoice + i + 1) % sfxSources.Length;
                return s;
            }
        }
        AudioSource stolen = sfxSources[nextVoice]; // toate ocupate: o luam pe cea mai veche
        nextVoice = (nextVoice + 1) % sfxSources.Length;
        return stolen;
    }

    private float PanFor(Vector2 position)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic || stereoWidth <= 0f) return 0f;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float x = (position.x - cam.transform.position.x) / Mathf.Max(0.01f, halfWidth);
        return Mathf.Clamp(x, -1f, 1f) * stereoWidth;
    }

    /// <summary>Impactul pe un material; intensity 0..1 regleaza volumul.</summary>
    public void PlayImpact(SurfaceMaterial material, Vector2 position, float intensity)
    {
        if (library == null || Time.unscaledTime - sceneLoadTime < impactMuteAfterLoad) return;
        float volume = Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(intensity));
        Play(library.For(material).impact, position, volume, Mathf.Lerp(1.05f, 0.95f, intensity));
    }

    public void PlayBreak(SurfaceMaterial material, Vector2 position)
    {
        if (library != null) Play(library.For(material).breakSound, position);
    }

    public void PlayExplosion(Vector2 position)
    {
        if (library != null) Play(library.Explosion, position);
    }

    public static void PlayImpactAt(SurfaceMaterial material, Vector2 position, float intensity)
    {
        if (Instance != null) Instance.PlayImpact(material, position, intensity);
    }

    public static void PlayBreakAt(SurfaceMaterial material, Vector2 position)
    {
        if (Instance != null) Instance.PlayBreak(material, position);
    }

    public static void PlayExplosionAt(Vector2 position)
    {
        if (Instance != null) Instance.PlayExplosion(position);
    }

    // ------------------------------------------------------------------ legarea scenei

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
        {
            musicDuckTarget = 1f;
            ApplyVolumes();
            PlayMusic();
        }
        HookScene(scene);
    }

    private void OnSceneUnloaded(Scene scene) => hookedScenes.Remove(scene.handle);

    private void HookScene(Scene scene)
    {
        if (!scene.IsValid() || !hookedScenes.Add(scene.handle)) return;
        sceneLoadTime = Time.unscaledTime;

        foreach (ProjectileLauncher launcher in FindObjectsByType<ProjectileLauncher>(FindObjectsSortMode.None))
        {
            if (launcher.gameObject.scene != scene) continue;
            launcher.ProjectileLoaded += OnProjectileLoaded;
            launcher.ProjectileLaunched += OnProjectileLaunched;
            if (launcher.LoadedProjectile != null) OnProjectileLoaded(launcher.LoadedProjectile);
        }

        foreach (PhysicsBlock block in FindObjectsByType<PhysicsBlock>(FindObjectsSortMode.None))
            if (block.gameObject.scene == scene) ImpactSound.Ensure(block.gameObject);

        GameManager gm = GameManager.Instance;
        if (gm != null && gm.gameObject.scene == scene) gm.StateChanged += OnGameStateChanged;
    }

    private void OnProjectileLoaded(Projectile projectile)
    {
        if (projectile != null) ImpactSound.Ensure(projectile.gameObject);
    }

    private void OnProjectileLaunched(Projectile projectile)
    {
        if (library != null) Play(library.Launch, projectile != null ? (Vector2)projectile.transform.position : (Vector2?)null);
    }

    private void OnGameStateChanged(GameState state)
    {
        if (library == null || state == GameState.Playing) return;
        musicDuckTarget = musicDuckOnLevelEnd;
        Play(state == GameState.Won ? library.Victory : library.Defeat);
    }
}
