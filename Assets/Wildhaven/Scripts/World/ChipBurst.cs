using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// A small pool of chips that fly off whatever gets struck. Reuses the same objects for every
    /// burst, so hitting things never allocates.
    /// </summary>
    public sealed class ChipBurst : MonoBehaviour
    {
        const int PoolSize=36;
        const float Gravity=14,LifeSeconds=.7f,Size=.13f,SpinDegreesPerSecond=540;
        const float MinSpeed=1.6f,MaxSpeed=3.6f,UpwardBias=2.2f;

        struct Chip
        {
            public Transform Body;
            public MeshRenderer Renderer;
            public Vector3 Velocity,SpinAxis;
            public float Age;
        }

        readonly Chip[] chips=new Chip[PoolSize];
        ShapeFactory shapes;
        int next,alive;

        public void Initialize(ShapeFactory shapes)
        {
            this.shapes=shapes;
            for(int i=0;i<PoolSize;i++)
            {
                var body=shapes.Detail(shapes.Gem,transform,Vector3.zero,Vector3.one*Size,"#FFFFFF");
                body.name="Chip";
                body.gameObject.SetActive(false);
                chips[i]=new Chip{Body=body,Renderer=body.GetComponent<MeshRenderer>(),Age=LifeSeconds};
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
                next=(next+1)%PoolSize;
                if(chip.Age>=LifeSeconds)alive++;

                Vector3 scatter=Random.insideUnitSphere+direction.normalized*.6f+Vector3.up*.4f;
                chip.Velocity=scatter.normalized*Random.Range(MinSpeed,MaxSpeed)+Vector3.up*UpwardBias;
                chip.SpinAxis=Random.onUnitSphere;
                chip.Age=0;
                chip.Renderer.sharedMaterial=material;
                chip.Body.position=position+Random.insideUnitSphere*.15f;
                chip.Body.localScale=Vector3.one*Size;
                chip.Body.gameObject.SetActive(true);
            }
            enabled=true;
        }

        // Only runs while chips are in the air.
        void Update()
        {
            float deltaTime=Time.deltaTime;
            for(int i=0;i<PoolSize;i++)
            {
                ref Chip chip=ref chips[i];
                if(chip.Age>=LifeSeconds)continue;
                chip.Age+=deltaTime;
                if(chip.Age>=LifeSeconds)
                {
                    chip.Body.gameObject.SetActive(false);
                    alive--;
                    continue;
                }
                chip.Velocity+=Vector3.down*Gravity*deltaTime;
                chip.Body.position+=chip.Velocity*deltaTime;
                chip.Body.Rotate(chip.SpinAxis,SpinDegreesPerSecond*deltaTime,Space.World);
                // Shrink over the last half of the flight instead of vanishing abruptly.
                chip.Body.localScale=Vector3.one*Size*Mathf.Clamp01(2-2*chip.Age/LifeSeconds);
            }
            if(alive<=0)enabled=false;
        }
    }
}
