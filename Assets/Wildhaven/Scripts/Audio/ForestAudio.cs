using UnityEngine;

namespace Wildhaven
{
    /// <summary>All sound in the game, synthesised at start-up so no audio files are shipped.</summary>
    public sealed class ForestAudio : MonoBehaviour
    {
        const int SampleRate=22050;
        const float EffectsVolume=.32f,AmbienceVolume=.11f;
        const int WindSeconds=8,WindSeed=95;

        AudioSource effects,ambience;
        AudioClip chop,fall,build,eat,success,wind;

        public void Initialize()
        {
            effects=AddSource(EffectsVolume,false);
            ambience=AddSource(AmbienceVolume,true);

            chop=Tone("Wood knock",155,.12f,.45f);
            fall=Tone("Timber",82,.5f,.55f);
            build=Tone("Building",340,.22f,.2f);
            eat=Tone("Berries",620,.11f,.08f);
            success=Tone("Journey complete",523,.6f,.03f);
            wind=Wind();

            ambience.clip=wind;
            ambience.Play();
        }

        public void Chop(){effects.PlayOneShot(chop);}
        /// <summary>A piece being built or taken down.</summary>
        public void Build(){effects.PlayOneShot(build);}
        /// <summary>The heavier thud of a resource being used up.</summary>
        public void Fall(){effects.PlayOneShot(fall);}
        public void Eat(){effects.PlayOneShot(eat);}
        public void Complete(){effects.PlayOneShot(success);}
        public void Mute(bool muted){AudioListener.volume=muted?0:1;}

        void OnDestroy()
        {
            foreach(var clip in new[]{chop,fall,build,eat,success,wind})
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
