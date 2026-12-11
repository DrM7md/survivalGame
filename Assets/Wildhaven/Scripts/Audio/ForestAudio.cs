using UnityEngine;

namespace Wildhaven
{
    /// <summary>What a foot lands on, for the sound it makes.</summary>
    public enum FootSurface { Sand, Grass, Rock, Wood, Water }

    /// <summary>All sound in the game, synthesised at start-up so no audio files are shipped.</summary>
    public sealed class ForestAudio : MonoBehaviour
    {
        const int SampleRate=22050;
        const float EffectsVolume=.32f,AmbienceVolume=.11f,StepVolume=.22f;
        const int WindSeconds=8,WindSeed=95;
        // Each footstep is one of a few takes, at a slightly different pitch, so a walk never repeats.
        const int StepTakes=3;
        const float StepPitchSpread=.08f,QuietStep=.45f;

        AudioSource effects,ambience,steps;
        AudioClip chop,fall,build,eat,success,wind;
        AudioClip stone,rustle,thud,swish;
        AudioClip[][] footsteps;

        public void Initialize()
        {
            effects=AddSource(EffectsVolume,false);
            ambience=AddSource(AmbienceVolume,true);
            steps=AddSource(StepVolume,false);

            chop=Tone("Wood knock",155,.12f,.45f);
            fall=Tone("Timber",82,.5f,.55f);
            build=Tone("Building",340,.22f,.2f);
            eat=Tone("Berries",620,.11f,.08f);
            success=Tone("Journey complete",523,.6f,.03f);
            wind=Wind();
            stone=Tone("Stone crack",880,.09f,.9f);
            thud=Tone("Fist thud",95,.1f,.25f);
            rustle=Burst("Leaves rustle",.28f,.35f,.6f,.02f,1);
            swish=Burst("Swing",.24f,.5f,.75f,.45f,2);
            footsteps=new AudioClip[5][];
            for(int take=0;take<StepTakes;take++)
            {
                Take(FootSurface.Sand,take,Burst("Step in sand",.16f,.12f,.2f,.15f,10+take));
                Take(FootSurface.Grass,take,Burst("Step in grass",.11f,.4f,.55f,.05f,20+take));
                Take(FootSurface.Rock,take,Tone("Step on rock",420+take*60,.05f,1.2f));
                Take(FootSurface.Wood,take,Tone("Step on wood",190+take*25,.09f,.35f));
                Take(FootSurface.Water,take,Burst("Step in water",.24f,.3f,.45f,.1f,30+take));
            }

            ambience.clip=wind;
            ambience.Play();
        }

        public void Chop(){effects.PlayOneShot(chop);}

        /// <summary>A blow landing: wood takes a knock, stone cracks, a bush rustles; a fist thuds.</summary>
        public void Impact(NodeKind kind,bool bareHanded)
        {
            if(kind==NodeKind.BerryBush)effects.PlayOneShot(rustle);
            else if(bareHanded)effects.PlayOneShot(thud);
            else effects.PlayOneShot(kind==NodeKind.Rock?stone:chop);
        }

        /// <summary>The whoosh of a swing through the air; lighter for a fist.</summary>
        public void Swing(bool heavy){effects.PlayOneShot(swish,heavy?1:.55f);}

        /// <summary>A footstep; loudness 0 (a creep) to 1 (a sprint or a landing).</summary>
        public void Step(FootSurface surface,float loudness)
        {
            var takes=footsteps[(int)surface];
            steps.pitch=1+Random.Range(-StepPitchSpread,StepPitchSpread);
            steps.PlayOneShot(takes[Random.Range(0,takes.Length)],Mathf.Lerp(QuietStep,1,loudness));
        }
        /// <summary>A piece being built or taken down.</summary>
        public void Build(){effects.PlayOneShot(build);}
        /// <summary>The heavier thud of a resource being used up.</summary>
        public void Fall(){effects.PlayOneShot(fall);}
        public void Eat(){effects.PlayOneShot(eat);}
        public void Complete(){effects.PlayOneShot(success);}
        public void Mute(bool muted){AudioListener.volume=muted?0:1;}

        void OnDestroy()
        {
            foreach(var clip in new[]{chop,fall,build,eat,success,wind,stone,rustle,thud,swish})
                if(clip!=null)Destroy(clip);
            if(footsteps!=null)
                foreach(var takes in footsteps)
                    foreach(var clip in takes)
                        if(clip!=null)Destroy(clip);
            AudioListener.volume=1;
        }

        AudioSource AddSource(float volume,bool loop)
        {
            var source=gameObject.AddComponent<AudioSource>();
            source.spatialBlend=0;
            source.volume=volume;
            source.loop=loop;
            return source;
        }

        /// <summary>A short decaying sine tone with some noise mixed in, for a percussive feel.</summary>
        static AudioClip Tone(string name,float hertz,float seconds,float noise)
        {
            var samples=new float[(int)(SampleRate*seconds)];
            var random=new System.Random((int)hertz);
            for(int i=0;i<samples.Length;i++)
            {
                float time=(float)i/SampleRate;
                float envelope=Mathf.Pow(1-(float)i/samples.Length,2);
                float wave=Mathf.Sin(2*Mathf.PI*hertz*time)*.45f;
                samples[i]=(wave+WhiteNoise(random)*noise)*envelope;
            }
            return Clip(name,samples);
        }

        void Take(FootSurface surface,int take,AudioClip clip)
        {
            footsteps[(int)surface]??=new AudioClip[StepTakes];
            footsteps[(int)surface][take]=clip;
        }

        /// <summary>
        /// A burst of filtered noise: <paramref name="smoothing"/> keeps the low end (0 dull to 1
        /// bright), <paramref name="brightness"/> how much of the raw hiss stays on top, and
        /// <paramref name="attack"/> the share of the sound spent swelling before it dies away.
        /// </summary>
        static AudioClip Burst(string name,float seconds,float smoothing,float brightness,float attack,int seed)
        {
            var samples=new float[(int)(SampleRate*seconds)];
            var random=new System.Random(seed);
            float low=0,previous=0;
            for(int i=0;i<samples.Length;i++)
            {
                float progress=(float)i/samples.Length;
                float envelope=progress<attack?progress/attack:Mathf.Pow(1-(progress-attack)/(1-attack),2);
                float noise=WhiteNoise(random);
                low+=(noise-low)*smoothing;
                // The difference between neighbours is the hiss; the running average the body.
                float hiss=noise-previous;
                previous=noise;
                samples[i]=(low*1.4f+hiss*brightness*.35f)*envelope;
            }
            return Clip(name,samples);
        }

        /// <summary>Low-pass filtered noise that swells and fades, so the loop has no audible seam.</summary>
        static AudioClip Wind()
        {
            var samples=new float[SampleRate*WindSeconds];
            var random=new System.Random(WindSeed);
            float filtered=0;
            for(int i=0;i<samples.Length;i++)
            {
                filtered=filtered*.985f+WhiteNoise(random)*.015f;
                float envelope=Mathf.Sin(Mathf.PI*i/(samples.Length-1));
                samples[i]=filtered*envelope*.7f;
            }
            return Clip("Wind in the pines",samples);
        }

        static float WhiteNoise(System.Random random){return (float)random.NextDouble()*2-1;}

        static AudioClip Clip(string name,float[] samples)
        {
            var clip=AudioClip.Create(name,samples.Length,1,SampleRate,false);
            clip.SetData(samples,0);
            return clip;
        }
    }
}
