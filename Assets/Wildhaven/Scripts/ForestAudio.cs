using UnityEngine;

namespace Wildhaven
{
    public sealed class ForestAudio : MonoBehaviour
    {
        AudioSource effects,ambience;
        AudioClip chop,build,eat,success,wind;
        public void Initialize()
        {
            effects=gameObject.AddComponent<AudioSource>();effects.spatialBlend=0;effects.volume=.32f;
            ambience=gameObject.AddComponent<AudioSource>();ambience.spatialBlend=0;ambience.loop=true;ambience.volume=.11f;
            chop=Tone("Wood knock",155,.12f,.45f);build=Tone("Building",340,.22f,.2f);eat=Tone("Berries",620,.11f,.08f);success=Tone("Journey complete",523,.6f,.03f);
            int rate=22050;var samples=new float[rate*8];var rng=new System.Random(95);float filtered=0;
            for(int i=0;i<samples.Length;i++){filtered=filtered*.985f+((float)rng.NextDouble()*2-1)*.015f;float envelope=Mathf.Sin(Mathf.PI*i/(samples.Length-1));samples[i]=filtered*envelope*.7f;}
            wind=AudioClip.Create("Wind in the pines",samples.Length,1,rate,false);wind.SetData(samples,0);ambience.clip=wind;ambience.Play();
        }
        AudioClip Tone(string name,float hz,float duration,float noise)
        {
            int rate=22050;float[] samples=new float[(int)(rate*duration)];var rng=new System.Random((int)hz);
            for(int i=0;i<samples.Length;i++){float t=(float)i/rate,envelope=Mathf.Pow(1-(float)i/samples.Length,2);samples[i]=(Mathf.Sin(2*Mathf.PI*hz*t)*.45f+((float)rng.NextDouble()*2-1)*noise)*envelope;}
            var clip=AudioClip.Create(name,samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        public void Play(Tool action){effects.PlayOneShot(action==Tool.Axe?chop:build);}
        public void Eat(){effects.PlayOneShot(eat);}
        public void Complete(){effects.PlayOneShot(success);}
        public void Mute(bool muted){AudioListener.volume=muted?0:1;}
        void OnDestroy(){foreach(var clip in new[]{chop,build,eat,success,wind})if(clip!=null)Destroy(clip);AudioListener.volume=1;}
    }
}
