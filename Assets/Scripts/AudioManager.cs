using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace MaleSide
{
    public sealed class AudioManager : MonoBehaviour
    {
        const string BgmKey = "MaleSide.Audio.BGM";
        const string SfxKey = "MaleSide.Audio.SFX";
        const string MasterKey = "MaleSide.Audio.Master";
        public float MasterVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));

        public void SetMasterVolume(float value)
        {
            AudioListener.volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterKey, AudioListener.volume);
        }
        [SerializeField] AudioMixerGroup bgmGroup, sfxGroup;
        [SerializeField] AudioSource menuMusic, officeAmbience, lossSting;
        [SerializeField] AudioClip menuSelect, menuConfirm;
        [UnityEngine.Serialization.FormerlySerializedAs("shiftComplete"), SerializeField] AudioClip sideComplete;
        [SerializeField] AudioClip phoneRaise, phoneLower, cameraSwitch, cctvFeed;
        [SerializeField] AudioClip flashlightOn, flashlightOff, hideUnderDesk, leaveDesk;
        [SerializeField] AudioClip batteryLow, batteryCritical, phoneOffline, powerDenied, ductMotor;
        [SerializeField] AudioClip ventHit;
        [SerializeField] bool showDebug;
        readonly Dictionary<AudioSource, float> mixLevels = new();
        readonly HashSet<AudioSource> active = new();
        AudioSource playingMusic, feedback, menuFeedback, feed, motor;
        bool paused;

        public float BgmVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(BgmKey, .8f));
        public float SfxVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, .9f));

        void Awake()
        {
            AudioListener.volume = MasterVolume;
            feedback = CreateEffect();
            menuFeedback = CreateEffect();
            menuFeedback.ignoreListenerPause = true;
            if (cctvFeed) feed = CreateEffect(cctvFeed, .24f, true);
            if (ductMotor) motor = CreateEffect(ductMotor, .54f);
            foreach (var emitter in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
                if (Local(emitter)) AdjustVolume(emitter);
        }

        AudioSource CreateEffect(AudioClip clip = null, float volume = 1, bool loop = false)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = sfxGroup;
            source.clip = clip;
            source.volume = volume;
            source.loop = loop;
            return source;
        }

        // Menu sounds stay outside the gameplay sources paused by ApplyState.
        public void PlayMenuSelect() => menuFeedback.PlayOneShot(menuSelect, .46f);
        public void PlayMenuConfirm() => menuFeedback.PlayOneShot(menuConfirm, .63f);
        public void PlayCameraSwitch() => Play(cameraSwitch, .55f);
        public void PlayFlashlight(bool on) => Play(on ? flashlightOn : flashlightOff, .62f);
        public void PlayHide(bool hidden) => Play(hidden ? hideUnderDesk : leaveDesk, .55f);
        public void PlayLowBattery() => Play(batteryLow, .57f);
        public void PlayCriticalBattery() => Play(batteryCritical, .62f);
        public void PlayOffline() => Play(phoneOffline, .64f);
        public void PlayPowerDenied() => Play(powerDenied, .55f);
        public void PlayVentHit() => Play(ventHit, 1f);

        public void SetPhoneOpen(bool open)
        {
            Play(open ? phoneRaise : phoneLower, .56f);
            if (open) StartEffect(feed);
            else StopFeed();
        }

        public void StopFeed() => StopEffect(feed);
        public void StartMotor() => StartEffect(motor);
        public void StopMotor() => StopEffect(motor);

        void StartEffect(AudioSource source)
        {
            if (paused || !source) return;
            source.Play();
            active.Add(source);
        }

        void StopEffect(AudioSource source)
        {
            if (source && active.Remove(source)) source.Stop();
        }

        void Play(AudioClip clip, float volume)
        {
            if (paused || !clip || !feedback) return;
            feedback.PlayOneShot(clip, volume);
            active.Add(feedback);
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

        public void ApplyState(SideStatus state)
        {
            if (state == SideStatus.Paused)
            {
                paused = true;
                foreach (var emitter in active)
                    if (emitter && emitter.isPlaying) emitter.Pause();
                return;
            }

            if (state == SideStatus.Working && paused)
            {
                paused = false;
                foreach (var emitter in active)
                    if (emitter) emitter.UnPause();
                return;
            }

            StopAll();
            if (state == SideStatus.Briefing) StartLoop(menuMusic);
            if (state == SideStatus.Working) StartLoop(officeAmbience);
            if (state == SideStatus.Lost) Play(lossSting);
            if (state == SideStatus.Survived) Play(sideComplete, .76f);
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
            SideLog.Info(this, showDebug, nameof(Play), emitter.name);
        }

        public void PlayPursuit(AudioSource emitter)
        {
            if (!Local(emitter) || !emitter.clip) return;
            mixLevels[emitter] = 1;
            emitter.spatialBlend = 0;
            Play(emitter);
        }
    }
}
