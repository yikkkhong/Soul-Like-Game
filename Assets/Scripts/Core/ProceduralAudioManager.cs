using UnityEngine;
namespace Soul
{
    public enum CombatSound { Clang, Debris, Pull, Dash, Warning, Boom, Swing, MeleeHit, Ignition, PowerUp, ShieldCrack, OrbCue, SawScreech, Turbine, PowerDown, Pierce, ExecutionCharge, Boss2Swing, Boss2Windup, Boss2Slam, Boss2SwordThrow, Boss2Rush, Boss2Hit, Boss2Block }

    [RequireComponent(typeof(AudioSource))]
    public sealed class ProceduralAudioManager : MonoBehaviour
    {
        public SynthSettings mix;

        [Header("Boss2 Clips (optional — leave empty to use the procedural synth)")]
        public AudioClip boss2SwingClip;
        public AudioClip boss2WindupClip;
        public AudioClip boss2SlamClip;
        public AudioClip boss2SwordThrowClip;
        public AudioClip boss2RushClip;
        public AudioClip boss2HitClip;
        public AudioClip boss2BlockClip;

        readonly AudioClip[] clips = new AudioClip[(int)CombatSound.SawScreech+1];
        AudioSource speaker;
        AudioClip turbine, powerDown, pierce, executionCharge;
        AudioClip boss2Swing, boss2Windup, boss2Slam, boss2SwordThrow, boss2Rush, boss2Hit, boss2Block;
        static readonly float[] SlamClatterAt = { .075f, .145f, .23f, .335f, .47f };
        static readonly float[] SlamClatterHz = { 610f, 880f, 505f, 1030f, 415f };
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
            boss2Rush = Render(CombatSound.Boss2Rush, mix.boss2RushSeconds);
            boss2Hit = Render(CombatSound.Boss2Hit, mix.boss2HitSeconds);
            boss2Block = Render(CombatSound.Boss2Block, mix.boss2BlockSeconds);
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
                        // Heavy greatsword: low air mass with a falling steel edge,
                        // plate buzz and a short weight thump as the arm throws it.
                        float f = mix.boss2SwingHz;
                        float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, .58f)), 1.2f);
                        float body = f * t + f * .58f * t * t;
                        float swingEdge = 8.6f * f * t - 5.2f * f * t * t;
                        float buzz = Mathf.Sin(2f * Mathf.PI * (31f * t + 8f * t * t));
                        float air = (lowNoise * .80f + rumble * .65f) * 1.05f + midNoise * .42f + (noise - midNoise) * .10f;
                        float rattle = (midNoise - lowNoise) * (.55f + .45f * buzz)
                            * Mathf.SmoothStep(.05f, .35f, u) * Mathf.Clamp01((1f - u) * 4f);
                        float thump = .34f * Tone(f * .55f * t) * Mathf.Exp(-24f * t);
                        v = (air * 1.05f + .17f * Tone(body) + .07f * Tone(swingEdge) + .55f * rattle) * env + thump;
                        break;
                    }
                    case CombatSound.Boss2Windup:
                    {
                        // Heavy charge: rising armor-shaking hum with an accelerating
                        // throb, a creaking plate scrape, a locking clank on the coil
                        // and an inhale that swells into the release.
                        float f = mix.boss2WindupHz;
                        float chargeRise = f * t + f * 1.05f * t * t;
                        float wob = Mathf.PerlinNoise(t * 7.5f, 4.3f) * 2f - 1f;
                        float creak = (midNoise - lowNoise) * (.5f + .5f * wob);
                        float throb = .55f + .45f * Mathf.Cos(2f * Mathf.PI * (4.6f * t + 2.8f * t * t));
                        float env = Mathf.SmoothStep(.02f, 1f, Mathf.Pow(u, .78f)) * Mathf.Clamp01((1f - u) * 22f);
                        float swell = Mathf.SmoothStep(.55f, 1f, u);
                        float inhale = (noise - midNoise) * swell * swell;
                        float latch = .20f * Tone(f * 2.2f * t) * Mathf.Exp(-24f * t)
                            + .10f * Tone(f * 5.1f * t) * Mathf.Exp(-34f * t);
                        float hum = .42f * Tone(chargeRise) + .22f * Tone(chargeRise * 1.5f)
                            + .13f * Tone(chargeRise * 2.02f) + .10f * Tone(chargeRise * .5f);
                        v = hum * throb * env
                            + .62f * rumble * Mathf.Lerp(.25f, 1f, u) * env
                            + .34f * creak * Mathf.Lerp(.3f, 1f, u) * env
                            + .38f * inhale * env
                            + latch;
                        break;
                    }
                    case CombatSound.Boss2Rush:
                    {
                        // Armored rush charge: accelerating stomp cadence, low growl,
                        // rattling plates and a rising wind right before the lunge.
                        float f = mix.boss2RushHz;
                        float gallop = .5f + .5f * Mathf.Sin(2f * Mathf.PI * (5.4f * t + 1.6f * t * t));
                        float env = Mathf.SmoothStep(.02f, 1f, Mathf.Pow(u, .55f)) * Mathf.Clamp01((1f - u) * 12f);
                        float low = (lowNoise * .95f + rumble * .85f) * 1.1f;
                        float rattle = (midNoise - lowNoise) * (.45f + .55f * Mathf.Sin(2f * Mathf.PI * (33f * t + 6f * t * t)));
                        float growl = (.50f * Tone(f * t + f * .7f * t * t)
                            + .28f * Tone(f * 2.01f * t + f * .8f * t * t)
                            + .16f * Tone(f * 3.02f * t)) * .38f;
                        float wind = (noise - midNoise) * Mathf.SmoothStep(.5f, 1f, u) * .30f;
                        v = (low * (.55f + .45f * gallop) + rattle * .40f + wind) * env
                            + growl * (.6f + .4f * gallop) * env;
                        break;
                    }
                    case CombatSound.Boss2Slam:
                    {
                        // Greatsword bites the floor: sub drop, inharmonic metal crack,
                        // debris burst and a clatter of armor plates settling after.
                        float f = mix.boss2SlamHz;
                        float sub = f * t + (.09f * f) * (1f - Mathf.Exp(-30f * t));
                        float crack = 3.0f * f * t + (f * .9f) * (1f - Mathf.Exp(-26f * t));
                        float ring = 6.4f * f * t;
                        float clatter = 0f;
                        for (int k = 0; k < SlamClatterAt.Length; k++)
                        {
                            float dt = t - SlamClatterAt[k];
                            if (dt > 0f)
                                clatter += Mathf.Sin(2f * Mathf.PI * SlamClatterHz[k] * dt)
                                    * Mathf.Exp(-30f * dt) * .11f;
                        }
                        v = .50f * Tone(sub) * Mathf.Exp(-4.4f * t)
                            + .22f * Tone(crack) * Mathf.Exp(-8.5f * t)
                            + .12f * Tone(crack * 2.76f) * Mathf.Exp(-14f * t)
                            + .075f * Tone(crack * 5.40f) * Mathf.Exp(-20f * t)
                            + .045f * Tone(crack * 8.93f) * Mathf.Exp(-28f * t)
                            + .30f * (noise - midNoise) * Mathf.Exp(-62f * t)
                            + .26f * midNoise * Mathf.Exp(-9f * t)
                            + (.50f * lowNoise + .62f * rumble) * Mathf.Exp(-3.4f * t)
                            + clatter;
                        break;
                    }
                    case CombatSound.Boss2Hit:
                    {
                        // The greatsword lands on the player: armored body thud with
                        // inharmonic steel ringing out of the edge.
                        float f = mix.boss2HitHz;
                        v = .46f * Tone(f * .55f * t) * Mathf.Exp(-16f * t)
                            + .30f * Tone(f * t) * Mathf.Exp(-10f * t)
                            + .14f * Tone(f * 2.76f * t) * Mathf.Exp(-16f * t)
                            + .09f * Tone(f * 5.40f * t) * Mathf.Exp(-24f * t)
                            + .085f * Tone(f * 8.93f * t) * Mathf.Exp(-34f * t)
                            + .42f * (noise - midNoise) * Mathf.Exp(-85f * t)
                            + .40f * midNoise * Mathf.Exp(-13f * t)
                            + .55f * lowNoise * Mathf.Exp(-11f * t);
                        break;
                    }
                    case CombatSound.Boss2Block:
                    {
                        // The greatsword is caught on guard: heavy clang with a low knock.
                        float f = mix.boss2BlockHz;
                        v = .34f * Tone(f * t) * Mathf.Exp(-7f * t)
                            + .24f * Tone(f * 2.32f * t) * Mathf.Exp(-9f * t)
                            + .17f * Tone(f * 4.25f * t) * Mathf.Exp(-13f * t)
                            + .10f * Tone(f * 6.63f * t) * Mathf.Exp(-18f * t)
                            + .32f * (noise - midNoise) * Mathf.Exp(-75f * t)
                            + .45f * lowNoise * Mathf.Exp(-14f * t)
                            + .55f * Tone(f * .34f * t) * Mathf.Exp(-18f * t);
                        break;
                    }
                    case CombatSound.Boss2SwordThrow:
                    {
                        // Short ethereal shing with an airy release for each flying sword.
                        float f = mix.boss2SwordThrowHz;
                        float env = Mathf.Sin(Mathf.PI * Mathf.Pow(u, .5f));
                        float shing = f * t - (f * .40f) * t * t;
                        v = (.52f * midNoise + .42f * (noise - lowNoise)) * env * .72f
                            + .28f * Tone(shing) * Mathf.Exp(-12f * t)
                            + .11f * Tone(shing * 2.04f) * Mathf.Exp(-19f * t)
                            + .06f * Tone(shing * 3.17f) * Mathf.Exp(-26f * t);
                        break;
                    }
                    default:
                        v = (.72f*Tone(38*t+2.6f*(1-Mathf.Exp(-18*t)))+.27f*Tone(77*t))*Mathf.Exp(-3.6f*t)
                            + 1.3f*lowNoise*Mathf.Exp(-11*t); break;
                }
                float fade = Mathf.Clamp01(t/.003f)*Mathf.Clamp01((length-t)/.025f);
                float shaped = v * fade;
                samples[i] = sound >= CombatSound.Boss2Swing ? shaped : Mathf.Clamp(shaped,-1,1);
            }
            if (sound >= CombatSound.Boss2Swing)
            {
                // Layered Boss2 clips are peak-normalised so layers never clip
                // and the Inspector gains stay the single loudness control.
                float peak = 0f;
                for (int i = 0; i < samples.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
                if (peak > .95f)
                {
                    float k = .95f / peak;
                    for (int i = 0; i < samples.Length; i++) samples[i] *= k;
                }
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
                case CombatSound.Boss2Rush:
                    PlayBoss2(boss2RushClip ? boss2RushClip : boss2Rush, mix.boss2Rush); return;
                case CombatSound.Boss2Hit:
                    PlayBoss2(boss2HitClip ? boss2HitClip : boss2Hit, mix.boss2Hit); return;
                case CombatSound.Boss2Block:
                    PlayBoss2(boss2BlockClip ? boss2BlockClip : boss2Block, mix.boss2Block); return;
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
            if (boss2Rush) Destroy(boss2Rush);
            if (boss2Hit) Destroy(boss2Hit);
            if (boss2Block) Destroy(boss2Block);
            if (turbine) Destroy(turbine);
            foreach (var clip in clips) if (clip) Destroy(clip);
        }
    }
}
