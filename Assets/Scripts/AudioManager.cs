using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine;

// Reproduce los efectos de sonido del juego.
// Los clips se cargan desde Assets/Resources/Audio con su ruta exacta,
// por ejemplo "01_Firearms/pistol_shot". No hay que asignar nada en el Inspector.
// Usa una reserva de AudioSource para que varios sonidos suenen a la vez
// sin crear objetos durante la partida.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const int SourceCount = 16;
    private readonly List<AudioSource> sources = new List<AudioSource>();
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private int nextSource;
    private AudioSource ambienceSource; // Viento en bucle.
    private AudioSource hordeSource; // Horda lejana en bucle.
    private AudioSource musicSource; // Musica de Suno en bucle.

    // Se registra como unico AudioManager y crea su reserva de fuentes.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < SourceCount; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            sources.Add(source);
        }

        ApplyVolume();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Al arrancar ya en el menu, la musica empieza sin esperar cambio de escena.
    private void Start()
    {
        RefreshSceneAudio();
    }

    // Al cambiar de escena ajusta musica y ambiente.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshSceneAudio();
    }

    // Musica solo en el menu, ambiente solo en el juego.
    public void RefreshSceneAudio()
    {
        bool inMenu = SceneManager.GetActiveScene().name == "Menu";
        if (inMenu)
        {
            StopLoop(ref ambienceSource);
            StopLoop(ref hordeSource);
            if (musicSource == null) StartMusic();
            else if (!musicSource.isPlaying) musicSource.Play();
        }
        else
        {
            if (musicSource != null) musicSource.Stop();
            if (ambienceSource == null && hordeSource == null) StartAmbience();
        }
    }

    // Detiene y borra una fuente en bucle.
    private void StopLoop(ref AudioSource source)
    {
        if (source != null)
        {
            source.Stop();
            Destroy(source);
            source = null;
        }
    }

    // Ambiente: viento y horda lejana en bucle, bajitos.
    private void StartAmbience()
    {
        ambienceSource = CreateLoopSource("05_World_Apocalypse/wind_empty_city", 0.35f);
        hordeSource = CreateLoopSource("03_Zombies/zombie_horde_far", 0.3f);
    }

    // Musica generada con Suno en Assets/Resources/Audio/musica.mp3.
    // Si el archivo todavia no existe, no suena y no marca error.
    private void StartMusic()
    {
        AudioClip clip = Resources.Load<AudioClip>("Audio/musica");
        if (clip == null)
        {
            return;
        }

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.volume = 0.4f;
        musicSource.spatialBlend = 0f;
        musicSource.Play();
    }

    // Crea una fuente en bucle para ambiente.
    private AudioSource CreateLoopSource(string path, float volume)
    {
        AudioClip clip = LoadClip(path);
        if (clip == null)
        {
            return null;
        }

        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.volume = volume;
        source.spatialBlend = 0f;
        source.Play();
        return source;
    }

    // Aplica el volumen guardado en Ajustes a todo el juego.
    public void ApplyVolume()
    {
        AudioListener.volume = GameSettings.Volume;
    }

    // Reproduce un clip por su ruta dentro de Resources/Audio.
    // pitch aleatorio ligero evita que el mismo sonido se oiga robotico.
    public void Play(string path, float volume = 1f, float pitch = 1f)
    {
        AudioClip clip = LoadClip(path);
        if (clip == null) return;

        AudioSource source = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Count;
        source.pitch = pitch * Random.Range(0.95f, 1.05f);
        source.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    // Carga el clip una sola vez y lo guarda en memoria.
    private AudioClip LoadClip(string path)
    {
        if (clips.TryGetValue(path, out AudioClip cached)) return cached;

        AudioClip clip = Resources.Load<AudioClip>("Audio/" + path);
        if (clip == null)
        {
            Debug.LogWarning("AudioManager: no se encontro Resources/Audio/" + path);
        }

        clips[path] = clip;
        return clip;
    }

    // ---- Armas ----
    public void ShootPistol() { Play("01_Firearms/pistol_shot", 0.9f); }
    public void ShootSmg() { Play("01_Firearms/smg_burst", 0.8f, 1.15f); }
    public void ShootShotgun() { Play("01_Firearms/shotgun_blast", 1f); }
    public void ShootRifle() { Play("01_Firearms/rifle_shot", 0.9f); }
    public void ShootSniper() { Play("01_Firearms/sniper_shot", 1f); }
    public void Reload() { Play("01_Firearms/pistol_reload", 0.8f); }
    public void DryFire() { Play("01_Firearms/dry_fire", 0.7f); }
    public void Explosion() { Play("01_Firearms/grenade_explode", 1f); }

    // ---- Zombies ----
    public void ZombieGroan() { Play("03_Zombies/zombie_groan", 0.55f, Random.Range(0.85f, 1.15f)); }
    public void ZombieGrowl() { Play("03_Zombies/zombie_growl", 0.7f, Random.Range(0.85f, 1.1f)); }
    public void ZombieAttack() { Play("03_Zombies/zombie_attack", 0.8f); }
    public void ZombieHurt() { Play("03_Zombies/zombie_hurt", 0.6f); }
    public void ZombieDeath() { Play("03_Zombies/zombie_death", 0.8f); }
    public void ZombieSpit() { Play("03_Zombies/zombie_spit", 0.8f); }
    public void BossRoar() { Play("03_Zombies/zombie_brute_roar", 1f, 0.8f); }

    // ---- Jugador y mundo ----
    public void PlayerHurt() { Play("04_Survivors/survivor_hurt_m", 0.9f); }
    public void PlayerDeath() { Play("04_Survivors/survivor_death_m", 1f); }
    public void BarricadeHit() { Play("03_Zombies/zombie_door_bang", 0.7f); }
    public void BarricadeBreak() { Play("05_World_Apocalypse/barricade_break", 1f); }
    public void Buy() { Play("06_Items_Loot/ammo_pickup", 0.9f); }
    public void Heal() { Play("04_Survivors/bandage_wrap", 0.9f); }

    // ---- Rondas e interfaz ----
    public void WaveStart() { Play("07_UI_Horror/wave_start", 1f); }
    public void WaveCleared() { Play("07_UI_Horror/wave_cleared", 1f); }
    public void GameOver() { Play("07_UI_Horror/game_over_sting", 1f); }
}
