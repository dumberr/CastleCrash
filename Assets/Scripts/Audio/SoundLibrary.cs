using System;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Sound Effects (Sprint 3) — toate sunetele jocului intr-un singur asset.
/// AudioManager il incarca automat din Resources/Audio/SoundLibrary.
/// Pentru a schimba un sunet, inlocuiti clipul aici (nu e nevoie de cod).
/// </summary>
[CreateAssetMenu(menuName = "CastleCrash/Sound Library", fileName = "SoundLibrary")]
public class SoundLibrary : ScriptableObject
{
    [Serializable]
    public class Sound
    {
        [Tooltip("Daca sunt mai multe clipuri, se alege unul la intamplare.")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Pitch aleator intre x si y, ca sunetele repetate sa nu fie identice.")]
        public Vector2 pitchRange = new Vector2(0.95f, 1.05f);

        public bool HasClips => clips != null && clips.Length > 0;

        public AudioClip Pick()
        {
            if (!HasClips) return null;
            return clips[UnityEngine.Random.Range(0, clips.Length)];
        }

        public float PickPitch() => UnityEngine.Random.Range(pitchRange.x, pitchRange.y);
    }

    [Serializable]
    public class MaterialSounds
    {
        public Sound impact = new Sound();
        public Sound breakSound = new Sound();
    }

    [Header("Audio Mixer (volumul din meniul de pauza)")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [Tooltip("Parametrii expusi in mixer (volumul grupurilor, in dB).")]
    [SerializeField] private string musicVolumeParameter = "MusicVolume";
    [SerializeField] private string sfxVolumeParameter = "SfxVolume";

    [Header("Muzica")]
    [SerializeField] private AudioClip music;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.55f;

    [Header("Catapulta si proiectile")]
    [SerializeField] private Sound launch = new Sound();
    [SerializeField] private Sound explosion = new Sound();

    [Header("Impact si spargere, pe material")]
    [SerializeField] private MaterialSounds wood = new MaterialSounds();
    [SerializeField] private MaterialSounds stone = new MaterialSounds();
    [SerializeField] private MaterialSounds glass = new MaterialSounds();
    [Tooltip("Cavalerii si regele (armura) si blocurile de metal.")]
    [SerializeField] private MaterialSounds metal = new MaterialSounds();
    [Tooltip("Soldatii fara armura.")]
    [SerializeField] private MaterialSounds flesh = new MaterialSounds();

    [Header("Final de nivel")]
    [SerializeField] private Sound victory = new Sound();
    [SerializeField] private Sound defeat = new Sound();

    public AudioMixer Mixer => mixer;
    public AudioMixerGroup MusicGroup => musicGroup;
    public AudioMixerGroup SfxGroup => sfxGroup;
    public string MusicVolumeParameter => musicVolumeParameter;
    public string SfxVolumeParameter => sfxVolumeParameter;
    public AudioClip Music => music;
    public float MusicVolume => musicVolume;
    public Sound Launch => launch;
    public Sound Explosion => explosion;
    public Sound Victory => victory;
    public Sound Defeat => defeat;

    public MaterialSounds For(SurfaceMaterial material)
    {
        switch (material)
        {
            case SurfaceMaterial.Wood: return wood;
            case SurfaceMaterial.Glass: return glass;
            case SurfaceMaterial.Metal: return metal;
            case SurfaceMaterial.Flesh: return flesh;
            default: return stone;
        }
    }
}
