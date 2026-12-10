using UnityEngine;
namespace Soul
{
    public enum CombatSound { Clang, Debris, Pull, Dash, Warning, Boom, Swing, MeleeHit, Ignition, PowerUp, ShieldCrack, OrbCue, SawScreech, Turbine, PowerDown, Pierce, ExecutionCharge }

    [RequireComponent(typeof(AudioSource))]
    public sealed class ProceduralAudioManager : MonoBehaviour
    {
        public SynthSettings mix;
        readonly AudioClip[] clips = new AudioClip[(int)CombatSound.SawScreech+1];
        AudioSource speaker;
        AudioClip turbine, powerDown, pierce, executionCharge;
        AudioSource turbineSpeaker;
        const float TurbineSeconds = .8f;
        const int Rate = 44100;

        void Awake()
        {
            speaker = GetComponent<AudioSource>();
            turbine = Render(CombatSound.Turbine, TurbineSeconds);
            turbineSpeaker = gameObject.AddComponent<AudioSource>();
            turbineSpeaker.playOnAwake = false;
            turbineSpeaker.outputAudioMixerGroup = speaker.outputAudioMixerGroup;
            turbineSpeaker.volume = speaker.volume;
            turbineSpeaker.spatialBlend = speaker.spatialBlend;
            PrepareFlaskChime();
            executionCharge = Render(CombatSound.ExecutionCharge, .45f);
            pierce = Render(CombatSound.Pierce,.18f);
            powerDown = Render(CombatSound.PowerDown, .92f);
            float[] lengths = { .55f, .39f, .34f, .21f, .78f, 1.08f, .18f, .23f, .47f, 3f, .42f, .10f, .43f };
            for (int i = 0; i < clips.Length; i++)
                clips[i] = Render((CombatSound)i, lengths[i]);
        }

        static AudioClip Render(CombatSound sound, float length)
        {
            float[] samples = new float[Mathf.CeilToInt(length * Rate)];
            var rng = new System.Random(417 + (int)sound);
            float lowNoise = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate, u = t / length;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                lowNoise = Mathf.Lerp(lowNoise, noise, .09f);
                float Tone(float cycles) => Mathf.Sin(2f * Mathf.PI * cycles);
                float v;
                switch (sound)
                {
                    case CombatSound.SawScreech:
                        float scrape = 1280f*t - 475f*t*u;
                        v = (.34f*Tone(scrape)+.24f*Tone(1.43f*scrape)
                            +.55f*(noise-lowNoise)*(.65f+.35f*Tone(47f*t)))*Mathf.Exp(-4f*t);
                        break;
                    case CombatSound.ExecutionCharge:
                        float rise = 41f*t + 62f*t*t;
                        v = (.57f*Tone(rise)+.21f*Tone(2f*rise)+.15f*Tone(4.02f*rise))
                            * Mathf.Lerp(.35f,1f,u);
                        break;
                    case CombatSound.Pierce:
                        float edge = 1640*t - 670*t*u;
                        v = (.52f*Tone(edge)+.19f*Tone(2.17f*edge)+.4f*(noise-lowNoise))*Mathf.Exp(-23*t);
                        break;
                    case CombatSound.PowerDown:
                        float winding = 31f*t + 38f*(1f-Mathf.Exp(-6f*t));
                        v = (.55f*Tone(winding) + .22f*Tone(winding*2.04f)
                            + .19f*Tone(winding*4.3f) + .3f*lowNoise)*Mathf.Exp(-2.7f*t)
                            + .32f*noise*Mathf.Exp(-65f*t);
                        break;
                    case CombatSound.Turbine:
                        float rotor = 105f*t + 530f*t*u;
                        v = (.50f*Tone(rotor)+.25f*Tone(rotor*2.73f)+.16f*Tone(rotor*4.11f)
                            +.10f*noise)*Mathf.Lerp(.25f,1f,u);
                        break;
                    case CombatSound.OrbCue:
                        v = (.64f*Tone(1120*t+920*t*t)+.24f*Tone(1710*t))*Mathf.Exp(-32*t); break;
                    case CombatSound.Clang:
                        v = (.48f*Tone(913*t)+.32f*Tone(1543*t)+.2f*Tone(2357*t))*Mathf.Exp(-9*t)
                            + .35f*noise*Mathf.Exp(-150*t); break;
                    case CombatSound.Debris:
                        v = .72f*Tone(49*t+1.8f*(1-Mathf.Exp(-32*t)))*Mathf.Exp(-13*t)
                            + noise*Mathf.Pow(Mathf.Abs(Tone(37*t)),6)*Mathf.Exp(-9*t); break;
                    case CombatSound.Pull:
                        v = (.55f*Tone(145*t+265*t*t)+.35f*Tone(220*t+370*t*t)+lowNoise)*Mathf.Sin(Mathf.PI*u); break;
                    case CombatSound.Dash:
                        v = (2f*lowNoise+.3f*Tone(300*t-470*t*t))*Mathf.Exp(-13*t); break;
                    case CombatSound.Warning:
                        v = (.5f*Tone(77*t)+.25f*Tone(115*t)+.17f*Tone(154*t))*(.5f+.5f*Mathf.Cos(13*t))*Mathf.Exp(-1.5f*t); break;
                    case CombatSound.Swing:
                        v = (1.7f*(noise-lowNoise)*.43f + .42f*Tone(1020*t-2350*t*t)) * Mathf.Sin(Mathf.PI*u)*Mathf.Exp(-8*t); break;
                    case CombatSound.MeleeHit:
                        v = .72f*Tone(81*t+1.1f*(1-Mathf.Exp(-55*t)))*Mathf.Exp(-21*t)
                            + .5f*noise*Mathf.Exp(-90*t) + .22f*Tone(1560*t)*Mathf.Exp(-48*t); break;
                    case CombatSound.ShieldCrack:
                        v = .72f*Tone(46*t+1.5f*(1-Mathf.Exp(-28*t)))*Mathf.Exp(-10*t)
                            + .36f*noise*Mathf.Exp(-55*t) + .22f*Tone(870*t-520*t*t)*Mathf.Exp(-24*t); break;
                    case CombatSound.PowerUp:
                        float cycles = 43f*t + 4.7f*t*t;
                        v = (.57f*Tone(cycles)+.24f*Tone(cycles*2.01f)+.14f*Tone(cycles*3f))
                            * Mathf.SmoothStep(.15f,1f,u)*Mathf.Clamp01((1f-u)*12f);
                        break;
                    case CombatSound.Ignition:
                        v = (.42f*Tone(110*t+460*t*t)+.24f*Tone(169*t+690*t*t)+lowNoise)*Mathf.Sin(Mathf.PI*u); break;
                    default:
                        v = (.72f*Tone(38*t+2.6f*(1-Mathf.Exp(-18*t)))+.27f*Tone(77*t))*Mathf.Exp(-3.6f*t)
                            + 1.3f*lowNoise*Mathf.Exp(-11*t); break;
                }
                float fade = Mathf.Clamp01(t/.003f)*Mathf.Clamp01((length-t)/.025f);
                samples[i] = Mathf.Clamp(v,-1,1)*fade;
            }
            var clip = AudioClip.Create(sound.ToString(),samples.Length,1,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        public void Play(CombatSound sound)
        {
            if (sound == CombatSound.ExecutionCharge) { speaker.PlayOneShot(executionCharge, mix.master); return; }
            if (sound == CombatSound.Pierce) { speaker.PlayOneShot(pierce,mix.master*mix.meleeHit); return; }
            if (sound == CombatSound.PowerDown) { speaker.PlayOneShot(powerDown,mix.master*mix.boom); return; }
            if (sound == CombatSound.Turbine) { PlayTurbine(.6f); return; }
            float gain = sound switch {
                CombatSound.OrbCue => mix.warning,
                CombatSound.SawScreech => mix.warning,
                CombatSound.Clang => mix.clang, CombatSound.Debris => mix.debris,
                CombatSound.Pull => mix.pull, CombatSound.Dash => mix.dash,
                CombatSound.Swing => mix.swing, CombatSound.MeleeHit => mix.meleeHit,
                CombatSound.ShieldCrack => mix.shieldCrack, CombatSound.PowerUp => mix.powerUp, CombatSound.Ignition => mix.ignition, CombatSound.Warning => mix.warning, _ => mix.boom
            };
            speaker.PlayOneShot(clips[(int)sound],mix.master*gain);
        }

        public void PlayTurbine(float duration)
        {
            turbineSpeaker.pitch = TurbineSeconds / Mathf.Max(.01f, duration);
            turbineSpeaker.PlayOneShot(turbine, mix.master * mix.warning);
        }

        AudioClip flaskChime;
        void PrepareFlaskChime()
        {
            float[] notes = new float[Rate * 3 / 4];
            for (int i = 0; i < notes.Length; i++)
            {
                float t = (float)i / Rate;
                float angle = 2f * Mathf.PI * 660f * t;
                notes[i] = (.45f*Mathf.Sin(angle) + .30f*Mathf.Sin(angle*1.5f) + .1f*Mathf.Sin(angle*3f))
                    * Mathf.Exp(-7f*t) * Mathf.Clamp01(t*100f) * Mathf.Clamp01((.75f-t)*50f);
            }
            flaskChime = AudioClip.Create("Resonance flask", notes.Length, 1, Rate, false);
            flaskChime.SetData(notes, 0);
        }

        public void PlayFlaskChime()
        {
            speaker.PlayOneShot(flaskChime, mix.master);
        }

        AudioSource wind;
        AudioClip windLoop;

        public void PrepareWind()
        {
            if (wind) return;
            const int rate = 16000, seconds = 8;
            var samples = new float[rate * seconds];
            var random = new System.Random(581);
            float low = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float phase = 2f * Mathf.PI * t;
                low = Mathf.Lerp(low, (float)random.NextDouble()*2f-1f, .026f);
                float gust = .55f - .4f*Mathf.Cos(phase / seconds);
                float seam = Mathf.Clamp01(Mathf.Min(t, seconds-t) * 8f);
                samples[i] = low*gust*seam + .09f*Mathf.Sin(phase*55f) + .04f*Mathf.Sin(phase*82.5f);
            }
            windLoop = AudioClip.Create("Fortress wind", samples.Length, 1, rate, false);
            windLoop.SetData(samples, 0);
            wind = gameObject.AddComponent<AudioSource>();
            wind.playOnAwake = false;
            wind.loop = true;
            wind.clip = windLoop;
            wind.volume = .30f * mix.master;
        }

        public void SetExploring(bool exploring)
        {
            if (!exploring)
            {
                if (wind) wind.Stop();
                return;
            }
            PrepareWind();
            if (!wind.isPlaying) wind.Play();
        }

        void OnDestroy()
        {
            if (flaskChime) Destroy(flaskChime);
            if (windLoop) Destroy(windLoop);
            if (powerDown) Destroy(powerDown);
            if (executionCharge) Destroy(executionCharge);
            if (pierce) Destroy(pierce);
            if (turbine) Destroy(turbine);
            foreach (var clip in clips) if (clip) Destroy(clip);
        }
    }
}
