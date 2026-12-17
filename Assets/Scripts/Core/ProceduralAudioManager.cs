using UnityEngine;
namespace Soul
{
    public enum CombatSound { Clang, Debris, Pull, Dash, Warning, Boom, Swing, MeleeHit, Ignition, PowerUp, ShieldCrack, OrbCue, SawScreech, Turbine, PowerDown, Pierce, ExecutionCharge, Boss2Swing, Boss2Windup, Boss2Slam, Boss2SwordThrow }

    [RequireComponent(typeof(AudioSource))]
    public sealed class ProceduralAudioManager : MonoBehaviour
    {
        public SynthSettings mix;

        [Header("Boss2 Clips (optional — leave empty to use the procedural synth)")]
        public AudioClip boss2SwingClip;
        public AudioClip boss2WindupClip;
        public AudioClip boss2SlamClip;
        public AudioClip boss2SwordThrowClip;

        readonly AudioClip[] clips = new AudioClip[(int)CombatSound.SawScreech+1];
        AudioSource speaker;
        AudioClip turbine, powerDown, pierce, executionCharge;
        AudioClip boss2Swing, boss2Windup, boss2Slam, boss2SwordThrow;
        AudioSource turbineSpeaker, boss2Speaker;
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
            boss2Speaker = gameObject.AddComponent<AudioSource>();
            boss2Speaker.playOnAwake = false;
            boss2Speaker.outputAudioMixerGroup = speaker.outputAudioMixerGroup;
            boss2Speaker.volume = speaker.volume;
            boss2Speaker.spatialBlend = speaker.spatialBlend;
            PrepareFlaskChime();
            executionCharge = Render(CombatSound.ExecutionCharge, .45f);
            pierce = Render(CombatSound.Pierce,.18f);
            powerDown = Render(CombatSound.PowerDown, .92f);
            boss2Swing = Render(CombatSound.Boss2Swing, mix.boss2SwingSeconds);
            boss2Windup = Render(CombatSound.Boss2Windup, mix.boss2WindupSeconds);
            boss2Slam = Render(CombatSound.Boss2Slam, mix.boss2SlamSeconds);
            boss2SwordThrow = Render(CombatSound.Boss2SwordThrow, mix.boss2SwordThrowSeconds);
            float[] lengths = { .55f, .39f, .34f, .21f, .78f, 1.08f, .18f, .23f, .47f, 3f, .42f, .10f, .43f };
            for (int i = 0; i < clips.Length; i++)
                clips[i] = Render((CombatSound)i, lengths[i]);
        }

        AudioClip Render(CombatSound sound, float length)
        {
            float[] samples = new float[Mathf.CeilToInt(length * Rate)];
            var rng = new System.Random(417 + (int)sound);
            float lowNoise = 0f, midNoise = 0f, rumble = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Rate, u = t / length;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                lowNoise = Mathf.Lerp(lowNoise, noise, .09f);
                midNoise = Mathf.Lerp(midNoise, noise, .28f);
                rumble = Mathf.Lerp(rumble, noise, .012f);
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
                    case CombatSound.Boss2Swing:
                    {
                        // Heavy greatsword: low sweeping wind with a falling air edge.
                        float f = mix.boss2SwingHz;
                        float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, .68f)), 1.35f);
                        float body = f * t + f * .62f * t * t;
                        float swingEdge = 7.5f * f * t - 4.2f * f * t * t;
                        v = (1.035f * (midNoise * .55f + lowNoise * .75f + rumble * .55f)
                            + .234f * Tone(body) + .063f * Tone(swingEdge)) * env;
                        break;
                    }
                    case CombatSound.Boss2Windup:
                    {
                        // Rising resonant charge with a slow throb and a low onset hit.
                        float f = mix.boss2WindupHz;
                        float chargeRise = f * t + f * 1.15f * t * t;
                        float env = Mathf.SmoothStep(.05f, 1f, Mathf.Pow(u, .7f))
                            * Mathf.Clamp01((1f - u) * 18f);
                        float throb = .62f + .38f * Mathf.Cos(2f * Mathf.PI * (7f * t + 2.5f * t * t));
                        v = (.50f * Tone(chargeRise) + .25f * Tone(chargeRise * 1.5f) + .14f * Tone(chargeRise * 2.01f)) * throb * env
                            + .84f * rumble * Mathf.Lerp(.35f, 1f, u) * env
                            + .08f * midNoise * Mathf.SmoothStep(.55f, 1f, u) * env
                            + .23f * Tone(f * 2f * t) * Mathf.Exp(-16f * t);
                        break;
                    }
                    case CombatSound.Boss2Slam:
                    {
                        // Inharmonic metal crack over a sub-bass drop and crumbling debris tail.
                        float f = mix.boss2SlamHz;
                        float sub = f * t + (.1f * f) * (1f - Mathf.Exp(-30f * t));
                        float ring = 5.2f * f * t + (f * .55f) * (1f - Mathf.Exp(-16f * t));
                        v = .444f * Tone(sub) * Mathf.Exp(-4.2f * t)
                            + .18f * Tone(ring) * Mathf.Exp(-7.5f * t)
                            + .09f * Tone(ring * 2.37f) * Mathf.Exp(-13f * t)
                            + .072f * Tone(ring * 3.91f) * Mathf.Exp(-18f * t)
                            + .33f * (noise - lowNoise) * Mathf.Exp(-58f * t)
                            + (.33f * midNoise + .51f * lowNoise + .54f * rumble) * Mathf.Exp(-5.5f * t);
                        break;
                    }
                    case CombatSound.Boss2SwordThrow:
                    {
                        // Short ethereal shing with an airy release for each flying sword.
                        float f = mix.boss2SwordThrowHz;
                        float env = Mathf.Sin(Mathf.PI * Mathf.Pow(u, .5f));
                        float shing = f * t - (f * .42f) * t * t;
                        v = (.62f * midNoise + .38f * (noise - lowNoise)) * env * .75f
                            + .27f * Tone(shing) * Mathf.Exp(-12f * t)
                            + .10f * Tone(shing * 2.04f) * Mathf.Exp(-20f * t);
                        break;
                    }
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
            switch (sound)
            {
                case CombatSound.Boss2Swing:
                    PlayBoss2(boss2SwingClip ? boss2SwingClip : boss2Swing, mix.boss2Swing); return;
                case CombatSound.Boss2Windup:
                    PlayBoss2(boss2WindupClip ? boss2WindupClip : boss2Windup, mix.boss2Windup); return;
                case CombatSound.Boss2Slam:
                    PlayBoss2(boss2SlamClip ? boss2SlamClip : boss2Slam, mix.boss2Slam); return;
                case CombatSound.Boss2SwordThrow:
                    PlayBoss2(boss2SwordThrowClip ? boss2SwordThrowClip : boss2SwordThrow, mix.boss2SwordThrow); return;
            }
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

        void PlayBoss2(AudioClip clip, float gain)
        {
            if (!clip || !boss2Speaker) return;
            float jitter = Mathf.Max(0f, mix.boss2PitchJitter);
            boss2Speaker.pitch = jitter > 0f ? 1f + Random.Range(-jitter, jitter) : 1f;
            boss2Speaker.PlayOneShot(clip, mix.master * gain);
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
            if (boss2Swing) Destroy(boss2Swing);
            if (boss2Windup) Destroy(boss2Windup);
            if (boss2Slam) Destroy(boss2Slam);
            if (boss2SwordThrow) Destroy(boss2SwordThrow);
            if (turbine) Destroy(turbine);
            foreach (var clip in clips) if (clip) Destroy(clip);
        }
    }
}
