using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Efectos de sonido del juego
public enum Sfx { Click, LayerDrop, LayerLand, Whoosh, Piece, Topping, Remove, OrderDing, Tick, TickHigh, OrderFail, Stars1, Stars2, Stars3, Hover, Confirm, DoorBell }

// Pistas de música
public enum Music { None, Menu, Game, Tension, Victory, Defeat }

// Sistema de audio central. Se crea solo al iniciar el juego y sobrevive a los cambios de escena,
// así la música no se corta al pasar del menú al juego.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    const string MenuScene = "MainMenu";
    const int PoolSize = 12;   // efectos que pueden sonar a la vez
    const int UiPoolSize = 4;  // clics de UI (siguen sonando en pausa)

    // Datos de cada efecto: archivos (en Resources/Audio/Sfx), volumen, rango de tono,
    // cuántos pueden sonar a la vez, tiempo mínimo entre repeticiones y si baja la música.
    class SoundDef
    {
        public string[] files; public float volume; public float pitchMin, pitchMax;
        public int maxInstances; public float cooldown; public bool ui; public bool duck;
        public AudioClip[] clips; public float lastPlayed = -10f; public int lastClip = -1;
    }

    static SoundDef Def(float volume, float pitchMin, float pitchMax, int max, float cooldown, params string[] files)
        => new SoundDef { files = files, volume = volume, pitchMin = pitchMin, pitchMax = pitchMax, maxInstances = max, cooldown = cooldown };

    static SoundDef AsUi(SoundDef d) { d.ui = true; return d; }          // suena aunque el juego esté en pausa
    static SoundDef Ducking(SoundDef d) { d.duck = true; return d; }     // baja la música mientras suena

    // El orden debe ser el mismo que el enum Sfx
    readonly SoundDef[] sounds =
    {
        AsUi(Def(0.6f, 0.97f, 1.03f, 2, 0.06f, "ui_click")),
        Def(0.7f, 0.95f, 1.05f, 2, 0.08f, "layer_drop"),
        Def(0.9f, 0.95f, 1.08f, 2, 0.08f, "layer_land_1", "layer_land_2"),
        Def(0.5f, 0.95f, 1.05f, 2, 0.08f, "fx_whoosh"),
        Def(0.9f, 0.95f, 1.08f, 2, 0.08f, "piece_plop_1", "piece_plop_2"),
        Def(0.7f, 0.98f, 1.03f, 1, 0.10f, "topping_sparkle"),
        Def(0.6f, 0.95f, 1.05f, 2, 0.08f, "layer_remove"),
        Def(0.8f, 1f, 1f, 1, 0.50f, "order_ding"),
        Def(0.6f, 1f, 1f, 1, 0.50f, "timer_tick"),
        Def(0.6f, 1f, 1f, 1, 0.50f, "timer_tick_high"),
        Ducking(Def(0.45f, 1f, 1f, 1, 0.50f, "order_fail")),
        Ducking(Def(0.8f, 1f, 1f, 1, 0.30f, "deliver_1star")),
        Ducking(Def(0.8f, 1f, 1f, 1, 0.30f, "deliver_2star")),
        Ducking(Def(0.8f, 1f, 1f, 1, 0.30f, "deliver_3star")),
        AsUi(Def(0.35f, 0.92f, 1.1f, 1, 0.07f, "ui_hover")),                 // pop de masa al seleccionar
        AsUi(Ducking(Def(0.7f, 1f, 1f, 1, 0.40f, "ui_confirm"))),          // campanita de horno
        Def(0.45f, 0.97f, 1.03f, 1, 0.5f, "door_bell"),                      // campanita de la puerta
    };

    // Archivos de música (en Resources/Audio/Music), en el orden del enum Music
    readonly string[] musicFiles = { null, "music_menu", "music_game", "music_tension", "music_victory", "music_defeat" };
    AudioClip[] musicClips;

    AudioSource[] pool;
    Sfx[] poolOwner;           // qué efecto está sonando en cada fuente
    AudioSource[] uiPool;

    // Música: dos fuentes para el crossfade
    readonly AudioSource[] music = new AudioSource[2];
    readonly float[] musicLevel = new float[2];  // volumen del fade (0..1)
    int activeMusic;
    Coroutine fadeRoutine;
    public Music CurrentMusic { get; private set; } = Music.None;

    float duck = 1f;           // baja la música un momento (estrellas, tiempo agotado)
    float duckUntil;

    // --- Ajustes guardados ---
    const string KeyMaster = "audio.master", KeyMusic = "audio.music", KeySfx = "audio.sfx", KeyMuted = "audio.muted";
    public const float DefaultMaster = 0.8f, DefaultMusic = 0.7f, DefaultSfx = 0.8f;

    public float MasterVolume { get; private set; }
    public float MusicVolume { get; private set; }
    public float SfxVolume { get; private set; }
    public bool Muted { get; private set; }

    // --- Arranque ---

    // Unity llama esto antes de cargar la primera escena: el AudioManager existe siempre,
    // aunque se dé Play directamente en la escena del juego.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance == null) new GameObject("AudioManager").AddComponent<AudioManager>();
    }

    // Por si el Domain Reload está desactivado: limpia el estático entre sesiones de Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadClips();
        CreateSources();
        LoadSettings();

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    void LoadClips()
    {
        foreach (SoundDef d in sounds)
        {
            d.clips = new AudioClip[d.files.Length];
            for (int i = 0; i < d.files.Length; i++)
            {
                d.clips[i] = Resources.Load<AudioClip>("Audio/Sfx/" + d.files[i]);
                if (d.clips[i] == null) Debug.LogWarning("AudioManager: no se encontró Audio/Sfx/" + d.files[i]);
            }
        }
        musicClips = new AudioClip[musicFiles.Length];
        for (int i = 1; i < musicFiles.Length; i++)
        {
            musicClips[i] = Resources.Load<AudioClip>("Audio/Music/" + musicFiles[i]);
            if (musicClips[i] == null) Debug.LogWarning("AudioManager: no se encontró Audio/Music/" + musicFiles[i]);
        }
    }

    AudioSource NewSource(bool ignorePause)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;              // 2D: se oye igual sin importar la cámara
        s.ignoreListenerPause = ignorePause;
        return s;
    }

    void CreateSources()
    {
        pool = new AudioSource[PoolSize];
        poolOwner = new Sfx[PoolSize];
        for (int i = 0; i < PoolSize; i++) pool[i] = NewSource(false);

        uiPool = new AudioSource[UiPoolSize];
        for (int i = 0; i < UiPoolSize; i++) uiPool[i] = NewSource(true);

        for (int i = 0; i < 2; i++)
        {
            music[i] = NewSource(true);   // la música sigue en pausa (más bajita)
            music[i].priority = 0;        // la música nunca se queda sin voz
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusic(scene.name == MenuScene ? Music.Menu : Music.Game);

        // Clic en todos los botones de la escena (los de opciones de pastel ya suenan en CakeBuilder)
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
            {
                // Los botones con campanita propia (tarjetas de modo) no llevan además el clic
                BakeryButtonFx fx = b.GetComponent<BakeryButtonFx>();
                if (fx != null && fx.confirmSound) continue;
                b.onClick.AddListener(() => Play(Sfx.Click));
            }
    }

    // --- Efectos ---

    // Atajo: AudioManager.Play(Sfx.Piece) desde cualquier script, sin revisar si existe.
    // ignorePause = true lo hace sonar aunque el juego esté en pausa (sonido de prueba de ajustes).
    public static void Play(Sfx id, bool ignorePause = false)
    {
        if (Instance != null) Instance.PlaySfx(id, ignorePause);
    }

    public void PlaySfx(Sfx id, bool ignorePause = false)
    {
        SoundDef d = sounds[(int)id];
        if (d.clips == null || d.clips.Length == 0) return;

        // Evita repetir el mismo sonido demasiado rápido (clics seguidos)
        if (Time.unscaledTime - d.lastPlayed < d.cooldown) return;

        AudioSource source = d.ui || ignorePause ? FindFree(uiPool) : FindFreeFor(id, d.maxInstances);
        if (source == null) return;

        // Elige un archivo al azar, sin repetir el último si hay más de uno
        int index = Random.Range(0, d.clips.Length);
        if (d.clips.Length > 1 && index == d.lastClip) index = (index + 1) % d.clips.Length;
        AudioClip clip = d.clips[index];
        if (clip == null) return;

        source.clip = clip;
        source.volume = d.volume * SfxVolume;
        source.pitch = Random.Range(d.pitchMin, d.pitchMax);   // variación para que no canse
        source.Play();

        d.lastPlayed = Time.unscaledTime;
        d.lastClip = index;
        if (d.duck) Duck(clip.length);
    }

    // Fuente libre del pool general, respetando el límite de instancias del efecto
    AudioSource FindFreeFor(Sfx id, int maxInstances)
    {
        int playing = 0;
        AudioSource free = null;
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i].isPlaying)
            {
                if (poolOwner[i] == id) playing++;
            }
            else if (free == null)
            {
                free = pool[i];
                poolOwner[i] = id;
            }
        }
        return playing >= maxInstances ? null : free;
    }

    static AudioSource FindFree(AudioSource[] list)
    {
        foreach (AudioSource s in list)
            if (!s.isPlaying) return s;
        return null;
    }

    void Duck(float seconds)
    {
        duckUntil = Time.unscaledTime + seconds;
    }

    // --- Música ---

    public static void PlayMusic(Music track, float fadeTime = 1f)
    {
        if (Instance != null) Instance.ChangeMusic(track, fadeTime);
    }

    void ChangeMusic(Music track, float fadeTime)
    {
        if (track == CurrentMusic) return;   // ya suena: no la reinicia (por ejemplo al Reintentar)
        CurrentMusic = track;

        AudioClip clip = musicClips[(int)track];
        bool loop = track == Music.Menu || track == Music.Game || track == Music.Tension;

        // La fuente que estaba apagándose pasa a ser la nueva; la que sonaba se apaga
        int next = 1 - activeMusic;
        music[next].Stop();
        music[next].clip = clip;
        music[next].loop = loop;
        musicLevel[next] = 0f;
        if (clip != null) music[next].Play();
        activeMusic = next;

        // Si había un fade a medias, el nuevo empieza desde los volúmenes actuales (sin saltos)
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Crossfade(fadeTime));
    }

    IEnumerator Crossfade(float time)
    {
        int inIdx = activeMusic, outIdx = 1 - activeMusic;
        float outStart = musicLevel[outIdx];
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;   // tiempo real: funciona aunque el juego esté en pausa
            float k = Mathf.Clamp01(t / time);
            musicLevel[inIdx] = k;
            musicLevel[outIdx] = outStart * (1f - k);
            yield return null;
        }
        musicLevel[inIdx] = 1f;
        musicLevel[outIdx] = 0f;
        music[outIdx].Stop();
        fadeRoutine = null;
    }

    void Update()
    {
        // Baja la música mientras suena un sonido importante o el juego está en pausa
        float target = Time.unscaledTime < duckUntil ? 0.35f : (AudioListener.pause ? 0.6f : 1f);
        duck = Mathf.MoveTowards(duck, target, Time.unscaledDeltaTime * 3f);

        for (int i = 0; i < 2; i++)
            music[i].volume = musicLevel[i] * MusicVolume * duck;
    }

    // --- Ajustes de volumen ---

    static float ReadVolume(string key, float def)
    {
        float v = PlayerPrefs.GetFloat(key, def);
        return float.IsNaN(v) ? def : Mathf.Clamp01(v);   // valor corrupto o fuera de rango
    }

    void LoadSettings()
    {
        MasterVolume = ReadVolume(KeyMaster, DefaultMaster);
        MusicVolume = ReadVolume(KeyMusic, DefaultMusic);
        SfxVolume = ReadVolume(KeySfx, DefaultSfx);
        Muted = PlayerPrefs.GetInt(KeyMuted, 0) == 1;
        ApplyMaster();
    }

    // El volumen general controla el AudioListener: afecta a todo lo que suena
    void ApplyMaster() { AudioListener.volume = Muted ? 0f : MasterVolume; }

    public void SetMasterVolume(float v) { MasterVolume = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KeyMaster, MasterVolume); ApplyMaster(); }
    public void SetMusicVolume(float v) { MusicVolume = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KeyMusic, MusicVolume); }
    public void SetSfxVolume(float v) { SfxVolume = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KeySfx, SfxVolume); }
    public void SetMuted(bool m) { Muted = m; PlayerPrefs.SetInt(KeyMuted, m ? 1 : 0); ApplyMaster(); }

    public void ResetSettings()
    {
        SetMasterVolume(DefaultMaster);
        SetMusicVolume(DefaultMusic);
        SetSfxVolume(DefaultSfx);
        SetMuted(false);
    }

    // Escribe los ajustes en disco (al cerrar el panel y al salir del juego)
    public void SaveSettings() { PlayerPrefs.Save(); }

    void OnApplicationQuit() { SaveSettings(); }
}
