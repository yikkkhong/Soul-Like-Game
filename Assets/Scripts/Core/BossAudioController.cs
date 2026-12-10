using UnityEngine;
namespace Soul
{
    public sealed class BossAudioController : MonoBehaviour
    {
        public AudioClip phase1BGM, phase2BGM;
        public AudioSource phase1Source, phase2Source;
        [Range(0,1)] public float volume = .52f;
        [Min(0)] public float fadeSeconds = 1.15f;
        bool started, charging, overdrive, ending;
        float fadeStart, fadeLevel, chargeDuration;

        void Awake()
        {
            if (phase1BGM) phase1BGM.LoadAudioData();
            if (phase2BGM) phase2BGM.LoadAudioData();
        }

        public void StartEncounter()
        {
            if (started) return;
            started = true;
            StartTrack(phase1Source, phase1BGM);
        }

        static void StartTrack(AudioSource channel, AudioClip music)
        {
            if (!music) return;
            channel.clip = music;
            channel.volume = 0;
            channel.Play();
        }

        public void FadeForOverdrive(float seconds)
        {
            charging = true;
            fadeStart = TimeManager.GameTime;
            fadeLevel = phase1Source.volume;
            chargeDuration = Mathf.Max(.01f,seconds);
        }

        public void SwitchToPhaseTwo()
        {
            if (ending || overdrive) return;
            charging = false;
            phase1Source.Stop();
            phase1Source.volume = 0f;
            overdrive = true;
            if (phase2BGM)
            {
                phase2Source.clip = phase2BGM;
                phase2Source.volume = volume;
                phase2Source.Play();
            }
        }

        public void EndEncounter() => ending = true;

        void Update()
        {
            if (TimeManager.GameplaySuspended) return;
            if (!started) return;
            if (charging && !ending)
                phase1Source.volume = fadeLevel*(1f-Mathf.SmoothStep(0,1,(TimeManager.GameTime-fadeStart)/chargeDuration));
            else Fade(phase1Source,!ending && !overdrive);
            Fade(phase2Source,!ending && overdrive);
        }

        void Fade(AudioSource channel, bool wanted)
        {
            if (!channel.clip) return;
            float target = wanted ? volume : 0f;
            channel.volume = fadeSeconds <= 0 || volume <= 0 ? target : Mathf.MoveTowards(channel.volume,target,Time.unscaledDeltaTime*volume/fadeSeconds);
            if (!wanted && channel.volume <= 0 && channel.isPlaying) channel.Stop();
        }
    }
}
