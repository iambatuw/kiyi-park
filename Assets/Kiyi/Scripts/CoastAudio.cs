using System.Collections.Generic;
using UnityEngine;

namespace Kiyi
{
    [DisallowMultipleComponent]
    public sealed class CoastAudio : MonoBehaviour
    {
        const float Idle = 850f;
        const string Folder = "KiyiAudio/";
        const int EffectSampleRate = 48000;

        sealed class Sound
        {
            public AudioClip clip;
            public float level, interval, next;
        }

        readonly Dictionary<string, Sound> sounds = new Dictionary<string, Sound>(8);
        GameObject speakers;
        AudioSource theme, shore, exhaust, intake, road, slide, events, taps, bumps, relay;
        AudioClip relayClick, scrape, impact;
        float musicGain = .65f, effectsGain = .8f;
        float speed, throttle, rpm = Idle, load, speedMix, slip, drivingMix, fade, duck, shift;
        bool driving, skidding;
        int engineModel;
        float targetRpm=Idle;

        void Awake()
        {
            speakers = new GameObject("Ses");
            speakers.transform.SetParent(transform, false);
            theme = Source("Meltem");
            shore = Source("Shore");
            exhaust = Source("Exhaust");
            intake = Source("Intake");
            road = Source("Road");
            slide = Source("Slide");
            events = Source();
            taps = Source();
            bumps = Source();
            relay = Source();
            relayClick = Effect("Sinyal rölesi",RelaySamples());
            scrape = Effect("Gövde sürtünmesi",ScrapeSamples());
            impact = Resources.Load<AudioClip>(Folder+"Hit");

            Register("tap", "Tap", .42f, .045f);
            Register("start", "Start", .57f, .35f);
            Register("gate", "Gate", .46f, .15f);
            Register("win", "Win", .64f, 1f);
            Register("fail", "Fail", .57f, .65f);
            Register("beep", "Beep", .26f, .095f);
            Register("horn", "Horn", .55f, .39f);
            Register("unlock", "Unlock", .55f, .6f);
            Mix(musicGain, effectsGain);
        }

        AudioSource Source(string loop = null)
        {
            var source = speakers.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.ignoreListenerPause = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            if (loop != null)
            {
                source.clip = Resources.Load<AudioClip>(Folder + loop);
                source.loop = true;
            }
            return source;
        }

        void Register(string key, string file, float volume, float interval)
        {
            sounds.Add(key, new Sound
            {
                clip = Resources.Load<AudioClip>(Folder + file),
                level = volume,
                interval = interval
            });
        }

        public void Mix(float music, float effects)
        {
            musicGain = Mathf.Clamp01(music);
            effectsGain = Mathf.Clamp01(effects);
            events.volume = taps.volume = bumps.volume = relay.volume = effectsGain;
            if (isActiveAndEnabled) ApplyLevels();
        }

        static float[] RelaySamples()
        {
            const float duration=.036f;
            var samples=new float[Mathf.RoundToInt(EffectSampleRate*duration)];
            var random=new System.Random(1711);
            float lastNoise=0;
            for(int i=0;i<samples.Length;i++)
            {
                float time=i/(float)EffectSampleRate;
                float noise=(float)random.NextDouble()*2-1;
                float contact=.36f*(noise-lastNoise*.52f)*Mathf.Exp(-time*228);
                float casing=.24f*Mathf.Sin(2*Mathf.PI*1170*time)*Mathf.Exp(-time*163);
                float window=Mathf.Clamp01(time*4200)*Mathf.Clamp01((duration-time)*1600);
                samples[i]=(contact+casing)*window;
                lastNoise=noise;
            }
            return samples;
        }

        static AudioClip Effect(string label,float[] samples)
        {
            var clip=AudioClip.Create(label,samples.Length,1,EffectSampleRate,false);
            clip.SetData(samples,0);
            return clip;
        }

        static float[] ScrapeSamples()
        {
            const float duration=.18f;
            var samples=new float[Mathf.RoundToInt(EffectSampleRate*duration)];
            var random=new System.Random(1927);
            float previous=0, smoothed=0;
            for(int i=0;i<samples.Length;i++)
            {
                float time=i/(float)EffectSampleRate;
                float noise=(float)random.NextDouble()*2-1;
                smoothed+=.35f*(noise-smoothed);
                float grit=(smoothed-.68f*previous)*(.68f+.27f*Mathf.Sin(2*Mathf.PI*47*time));
                float panel=.35f*Mathf.Sin(2*Mathf.PI*(178-105*time)*time)*Mathf.Exp(-time*36);
                float window=Mathf.Clamp01(time*890)*Mathf.Exp(-time*17)*Mathf.Clamp01((duration-time)*80);
                samples[i]=(grit+panel)*window;
                previous=smoothed;
            }
            return samples;
        }

        public void Impact(float speed,bool dents)
        {
            if(!isActiveAndEnabled||effectsGain<=0)return;
            var clip=dents&&impact?impact:scrape;
            if(!clip)return;
            float force=Mathf.Clamp01(speed/9);
            bumps.pitch=dents?Mathf.Lerp(1.02f,.83f,force):Mathf.Lerp(1.18f,.95f,force);
            bumps.PlayOneShot(clip,dents?Mathf.Lerp(.47f,.72f,force):Mathf.Lerp(.19f,.46f,force));
        }

        public void IndicatorTick(bool lit)
        {
            if(!isActiveAndEnabled||effectsGain<=0||!relayClick)return;
            relay.pitch=lit?1f:.87f;
            relay.PlayOneShot(relayClick,.22f);
        }

        public void Drive(Driving.Vehicle car, float throttle, bool driving, bool skidding)
        {
            speed = car.Speed*3.6f;
            targetRpm=car.Rpm;
            shift=car.Shift;
            this.throttle = Mathf.Clamp(throttle, -1f, 1f);
            this.driving = driving;
            this.skidding = skidding;
        }

        public void UseEngine(int model)=>engineModel=model;

        public void Cue(string name)
        {
            if (!isActiveAndEnabled || effectsGain <= 0f || string.IsNullOrEmpty(name) ||
                !sounds.TryGetValue(name, out var sound) || !sound.clip) return;

            float now = Time.unscaledTime;
            if (now < sound.next) return;
            sound.next = now + sound.interval;
            var source = name == "tap" ? taps : events;
            if (source == taps) source.pitch = 1f + .055f * Mathf.Sin(now * 49f);
            if (name == "win" || name == "fail" || name == "unlock") duck = 1f;
            source.PlayOneShot(sound.clip, sound.level);
        }

        void LateUpdate()
        {
            // Keep menu transitions and sound controls responsive with timeScale at zero.
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            fade = Mathf.MoveTowards(fade, 1f, dt * 2.8f);
            duck = Mathf.MoveTowards(duck, 0f, dt * .75f);
            drivingMix = Mathf.MoveTowards(drivingMix, driving ? 1f : 0f, dt * 5f);
            if (driving) UpdateMotor(dt);
            else if (drivingMix <= 0f)
            {
                rpm = Idle;
                speedMix = load = slip = shift = 0f;
            }
            ApplyLevels();
        }

        void UpdateMotor(float dt)
        {
            float kmh = Mathf.Abs(speed);

            float drive = throttle * speed < 0f ? 0f : Mathf.Abs(throttle);
            load = Mathf.Lerp(load, drive * (1f - shift), 1f - Mathf.Exp(-11f * dt));
            speedMix = Mathf.MoveTowards(speedMix, Mathf.Clamp01(kmh / 55f), dt * 2f);
            slip = Mathf.MoveTowards(slip, skidding ? 1f : 0f, (skidding ? 15f : 6f) * dt);
            rpm = Mathf.Lerp(rpm, targetRpm, 1f - Mathf.Exp(-12f * dt));
        }

        void ApplyLevels()
        {
            float rev = Mathf.InverseLerp(Idle, 5400f, rpm);
            float car = effectsGain * drivingMix;
            Level(theme, musicGain * fade * (.58f - .17f * drivingMix) * (1f - .48f * duck));
            Level(shore, effectsGain * fade * (.17f - .07f * drivingMix));
            // Each engine layer was synthesized at a different crankshaft speed.
            bool sedan=engineModel==SportsCar.SahinModel,wagon=engineModel==SportsCar.TorosModel;
            float exhaustLevel=wagon?.155f+.119f*load+.055f*rev:sedan?.172f+.107f*load+.055f*rev:.145f+.13f*load+.074f*rev;
            float intakeLevel=.07f*rev+load*(.065f+.19f*rev);
            Level(exhaust,car*exhaustLevel,rpm/(wagon?2270f:sedan?2360f:2160f));
            Level(intake,car*intakeLevel*(wagon?.65f:sedan?.49f:1),rpm/(wagon?3550f:sedan?3440f:3240f));
            Level(road, car * .23f * speedMix, .65f + .67f * speedMix);
            Level(slide, car * slip * (.24f + .16f * speedMix), .82f + .32f * speedMix);
        }

        static void Level(AudioSource source, float volume, float pitch = 1f)
        {
            if (volume < .0005f)
            {
                if (source.volume > 0f)
                {
                    source.volume = 0f;
                    source.Stop();
                }
                return;
            }
            source.pitch = pitch;
            source.volume = volume;
            if (!source.isPlaying && source.clip) source.Play();
        }

        void OnDisable()
        {
            if (!speakers) return;
            foreach (var source in speakers.GetComponents<AudioSource>()) source.Stop();
        }

        void OnDestroy()
        {
            if(relayClick)Destroy(relayClick);
            if(scrape)Destroy(scrape);
            if (speakers) Destroy(speakers);
        }
    }
}
