using UnityEngine;

namespace Yaku.UI
{
    [RequireComponent(typeof(GameMenu))]
    public sealed class GameAudio : MonoBehaviour
    {
        public enum Cue { None, Interact, Collect, Deliver, Complete, Click, Error, Exit }
        public enum Channel { Master, Music, Effects }

        [Header("Música Principal")]
        [Tooltip("Asigna aquí: audioambiente")]
        [SerializeField] private AudioClip menuMusic;
        [Tooltip("Asigna aquí: CommunityRiver")]
        [SerializeField] private AudioClip communityMusic;
        [Range(0f, 1f)]
        [SerializeField] private float communityMusicMultiplier = 0.22f;

        [Header("Ambiente de Selva (Fondo continuo al jugar)")]
        [Tooltip("Asigna aquí: amazon-florest o nature")]
        [SerializeField] private AudioClip jungleAmbience;
        [Range(0f, 1f)]
        [SerializeField] private float jungleAmbienceMultiplier = 0.18f;

        [Header("Efectos de Juego y UI")]
        [SerializeField] private AudioClip interact;
        [SerializeField] private AudioClip collect;
        [SerializeField] private AudioClip deliver;
        [SerializeField] private AudioClip complete;
        [SerializeField] private AudioClip click;
        [SerializeField] private AudioClip error;
        [SerializeField] private AudioClip exit;

        private static readonly string[] VolumeKeys = { "Yaku.Audio.Master", "Yaku.Audio.Music", "Yaku.Audio.Effects" };
        private readonly float[] volumes = new float[VolumeKeys.Length];
        private GameMenu menu;
        private AudioSource menuTrack;
        private AudioSource communityTrack;
        private AudioSource jungleTrack;
        private AudioSource effects;
        private float blend;
        private Cue pending;

        private void Awake()
        {
            menu = GetComponent<GameMenu>();
            for (int i = 0; i < volumes.Length; i++)
                volumes[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKeys[i], i == 1 ? 0.5f : 1f));

            menuTrack = CreateSource(menuMusic, true);
            communityTrack = CreateSource(communityMusic, true);
            jungleTrack = CreateSource(jungleAmbience, true);
            effects = CreateSource(null, false);
        }

        public float GetVolume(Channel channel) => volumes[(int)channel];

        public void SetVolume(Channel channel, float normalized)
        {
            int index = (int)channel;
            volumes[index] = Mathf.Clamp01(normalized);
            PlayerPrefs.SetFloat(VolumeKeys[index], volumes[index]);
            UpdateGains();
        }

        public void Queue(Cue cue)
        {
            if (cue > pending) pending = cue;
        }

        private void LateUpdate()
        {
            blend = Mathf.MoveTowards(blend, menu.IsPlaying ? 1f : 0f, Time.unscaledDeltaTime / 1.4f);
            UpdateGains();

            SetPlaying(menuTrack, blend < 1f);
            SetPlaying(communityTrack, blend > 0f);
            SetPlaying(jungleTrack, blend > 0f);

            var clip = pending switch
            {
                Cue.Interact => interact,
                Cue.Collect => collect,
                Cue.Deliver => deliver,
                Cue.Complete => complete,
                Cue.Click => click,
                Cue.Error => error,
                Cue.Exit => exit,
                _ => null
            };

            if (clip != null)
            {
                effects.pitch = Random.Range(0.96f, 1.04f);
                effects.PlayOneShot(clip);
            }
            pending = Cue.None;
        }

        private AudioSource CreateSource(AudioClip clip, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = loop;
            source.clip = clip;
            source.volume = 0f;
            return source;
        }

        private static void SetPlaying(AudioSource source, bool active)
        {
            if (source == null) return;
            if (active && !source.isPlaying && source.clip != null)
                source.Play();
            else if (!active && source.isPlaying)
                source.Stop();
        }

        private void UpdateGains()
        {
            float master = GetVolume(Channel.Master);
            float music = master * GetVolume(Channel.Music);
            float gameplayFade = Mathf.Sqrt(blend);

            menuTrack.volume = music * Mathf.Sqrt(1f - blend);
            communityTrack.volume = music * gameplayFade * communityMusicMultiplier;
            jungleTrack.volume = music * gameplayFade * jungleAmbienceMultiplier;
            effects.volume = master * GetVolume(Channel.Effects);
        }

        private void OnDestroy() => PlayerPrefs.Save();
    }
}