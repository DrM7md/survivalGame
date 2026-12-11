using UnityEngine;

namespace Wildhaven
{
    /// <summary>How the bits of one kind of burst fly: their size, speed, weight and life.</summary>
    public readonly struct BurstStyle
    {
        public readonly int PoolSize;
        public readonly float Gravity,LifeSeconds,Size,SpinDegreesPerSecond,MinSpeed,MaxSpeed,UpwardBias;

        public BurstStyle(int poolSize,float gravity,float lifeSeconds,float size,float spinDegreesPerSecond,float minSpeed,float maxSpeed,float upwardBias)
        {
            PoolSize=poolSize;
            Gravity=gravity;
            LifeSeconds=lifeSeconds;
            Size=size;
            SpinDegreesPerSecond=spinDegreesPerSecond;
            MinSpeed=minSpeed;
            MaxSpeed=maxSpeed;
            UpwardBias=upwardBias;
        }

        /// <summary>Wood chips and stone splinters knocked off whatever is struck.</summary>
        public static readonly BurstStyle Chips=new BurstStyle(36,14,.7f,.13f,540,1.6f,3.6f,2.2f);
        /// <summary>Sand kicked up by a footstep: small, slow and soon settled.</summary>
        public static readonly BurstStyle Dust=new BurstStyle(40,6,.45f,.05f,200,.35f,.9f,.6f);
    }

    /// <summary>
    /// A small pool of bits that fly off whatever gets struck, or that a foot kicks up. Reuses the
    /// same objects for every burst, so it never allocates.
    /// </summary>
    public sealed class ChipBurst : MonoBehaviour
    {

        struct Chip
        {
            public Transform Body;
            public MeshRenderer Renderer;
            public Vector3 Velocity,SpinAxis;
            public float Age;
        }

        Chip[] chips;
        BurstStyle style;
        ShapeFactory shapes;
        int next,alive;

        public void Initialize(ShapeFactory shapes,BurstStyle style)
        {
            this.shapes=shapes;
            this.style=style;
            chips=new Chip[style.PoolSize];
            for(int i=0;i<chips.Length;i++)
            {
                var body=shapes.Detail(shapes.Gem,transform,Vector3.zero,Vector3.one*style.Size,"#FFFFFF");
                body.name="Chip";
                body.gameObject.SetActive(false);
                chips[i]=new Chip{Body=body,Renderer=body.GetComponent<MeshRenderer>(),Age=style.LifeSeconds};
            }
            enabled=false;
        }

        /// <summary>Throws <paramref name="count"/> chips out from a point, mostly along a direction.</summary>
        public void Emit(Vector3 position,Vector3 direction,string color,int count)
        {
            var material=shapes.Material(color);
            for(int i=0;i<count;i++)
            {
                ref Chip chip=ref chips[next];
                next=(next+1)%chips.Length;
                if(chip.Age>=style.LifeSeconds)alive++;

                Vector3 scatter=Random.insideUnitSphere+direction.normalized*.6f+Vector3.up*.4f;
                chip.Velocity=scatter.normalized*Random.Range(style.MinSpeed,style.MaxSpeed)+Vector3.up*style.UpwardBias;
                chip.SpinAxis=Random.onUnitSphere;
                chip.Age=0;
                chip.Renderer.sharedMaterial=material;
                chip.Body.position=position+Random.insideUnitSphere*style.Size;
                chip.Body.localScale=Vector3.one*style.Size;
                chip.Body.gameObject.SetActive(true);
            }
            enabled=true;
        }

        // Only runs while chips are in the air.
        void Update()
        {
            float deltaTime=Time.deltaTime;
            for(int i=0;i<chips.Length;i++)
            {
                ref Chip chip=ref chips[i];
                if(chip.Age>=style.LifeSeconds)continue;
                chip.Age+=deltaTime;
                if(chip.Age>=style.LifeSeconds)
                {
                    chip.Body.gameObject.SetActive(false);
                    alive--;
                    continue;
                }
                chip.Velocity+=Vector3.down*style.Gravity*deltaTime;
                chip.Body.position+=chip.Velocity*deltaTime;
                chip.Body.Rotate(chip.SpinAxis,style.SpinDegreesPerSecond*deltaTime,Space.World);
                // Shrink over the last half of the flight instead of vanishing abruptly.
                chip.Body.localScale=Vector3.one*style.Size*Mathf.Clamp01(2-2*chip.Age/style.LifeSeconds);
            }
            if(alive<=0)enabled=false;
        }
    }
}
