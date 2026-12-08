using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace MaleSide
{
    public sealed class AudioManager : MonoBehaviour
    {
        const string BgmKey = "MaleSide.Audio.BGM";
        const string SfxKey = "MaleSide.Audio.SFX";
        [SerializeField] AudioMixerGroup bgmGroup;
        [SerializeField] AudioSource menuMusic, officeAmbience, lossSting;
        [SerializeField] bool showDebug;
        readonly Dictionary<AudioSource, float> mixLevels = new();
        readonly HashSet<AudioSource> active = new();
        AudioSource playingMusic;
        bool paused;

        public float BgmVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(BgmKey, .8f));
        public float SfxVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, .9f));

        void Awake()
        {
            foreach (var emitter in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
                if (Local(emitter)) AdjustVolume(emitter);
        }

        public void SetBgmVolume(float value) => ChangeVolume(BgmKey, value);
        public void SetSfxVolume(float value) => ChangeVolume(SfxKey, value);

        void ChangeVolume(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            foreach (var entry in mixLevels)
                if (entry.Key) ApplyVolume(entry.Key, entry.Value);
        }

        bool Local(AudioSource emitter) => emitter && emitter.gameObject.scene == gameObject.scene;

        void AdjustVolume(AudioSource emitter)
        {
            if (!mixLevels.TryGetValue(emitter, out var original))
                mixLevels.Add(emitter, original = emitter.volume);
            ApplyVolume(emitter, original);
        }

        void ApplyVolume(AudioSource emitter, float original)
        {
            float channel = emitter.outputAudioMixerGroup == bgmGroup ? BgmVolume : SfxVolume;
            emitter.volume = original * channel;
        }

        public void ApplyState(ShiftStatus state)
        {
            if (state == ShiftStatus.Paused)
            {
                paused = true;
                foreach (var emitter in active)
                    if (emitter && emitter.isPlaying) emitter.Pause();
                return;
            }

            if (state == ShiftStatus.Working && paused)
            {
                paused = false;
                foreach (var emitter in active)
                    if (emitter) emitter.UnPause();
                return;
            }

            StopAll();
            if (state == ShiftStatus.Briefing) StartLoop(menuMusic);
            if (state == ShiftStatus.Working) StartLoop(officeAmbience);
            if (state == ShiftStatus.Lost) Play(lossSting);
        }

        public void StopAll()
        {
            paused = false;
            foreach (var emitter in active)
                if (emitter) emitter.Stop();
            active.Clear();
            playingMusic = null;
        }

        void StartLoop(AudioSource source)
        {
            if (!Local(source) || !source.clip || playingMusic == source) return;
            AdjustVolume(source);
            source.Play();
            playingMusic = source;
            active.Add(source);
        }

        public void Play(AudioSource emitter, float pitchMultiplier = 1)
        {
            if (paused || !Local(emitter) || !emitter.clip) return;
            AdjustVolume(emitter);
            var authoredPitch = emitter.pitch;
            emitter.pitch = authoredPitch * pitchMultiplier;
            emitter.PlayOneShot(emitter.clip);
            emitter.pitch = authoredPitch;
            active.Add(emitter);
            ShiftLog.Info(this, showDebug, nameof(Play), emitter.name);
        }
    }
}
