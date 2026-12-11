using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// A harvestable tree, rock or bush. Its id ties it to the hit count in the save. It also
    /// plays its own reactions: a wobble when struck and a fall (or pop) when used up.
    /// </summary>
    public sealed class ResourceNode : MonoBehaviour
    {
        const float WobbleSeconds=.45f,WobbleFrequency=28;
        const float FallSeconds=.9f,FallDegrees=86,PopSeconds=.22f;

        enum Reaction { None, Wobble, Leaving }

        Reaction reaction;
        float elapsed,wobbleDegrees;
        Vector3 tiltAxis,restScale;
        Quaternion restRotation;

        public int Id {get;private set;}
        public NodeDefinition Definition {get;private set;}
        public NodeKind Kind=>Definition.Kind;
        /// <summary>Colour of the chips that fly off when it is struck.</summary>
        public string ChipColor {get;private set;}
        /// <summary>The point the player aims at, roughly the middle of the visible body.</summary>
        public Vector3 AimPoint=>transform.position+Vector3.up*aimHeight;
        /// <summary>Still standing and worth hitting.</summary>
        public bool Available=>gameObject.activeSelf&&reaction!=Reaction.Leaving;

        float aimHeight;

        public void Initialize(int id,NodeKind kind,float aimHeight,float wobbleDegrees,string chipColor)
        {
            Id=id;
            Definition=ResourceCatalog.Get(kind);
            this.aimHeight=aimHeight;
            this.wobbleDegrees=wobbleDegrees;
            ChipColor=chipColor;
            restRotation=transform.rotation;
            restScale=transform.localScale;
            enabled=false;
        }

        /// <summary>
        /// Where a view ray meets this node: the point on its vertical axis nearest to the ray,
        /// kept within the body. Blows land, and chips fly, from here.
        /// </summary>
        public Vector3 PointFacing(Ray view)
        {
            Vector3 offset=view.origin-transform.position;
            float vertical=view.direction.y;
            float steepness=1-vertical*vertical;
            // Looking straight down the axis there is no single nearest point; use the middle.
            float height=steepness<.001f?aimHeight:(offset.y-vertical*Vector3.Dot(view.direction,offset))/steepness;
            return transform.position+Vector3.up*Mathf.Clamp(height,aimHeight*.4f,aimHeight*2);
        }

        /// <summary>Shakes away from where the blow came from.</summary>
        public void PlayHit(Vector3 from)
        {
            if(reaction==Reaction.Leaving)return;
            Begin(Reaction.Wobble,from);
        }

        /// <summary>The last hit: a tree topples away from the striker, smaller things shrink away.</summary>
        public void PlayDepleted(Vector3 from)
        {
            Begin(Reaction.Leaving,from);
            SetSolid(false);
        }

        /// <summary>Stands the node up again once it has grown back.</summary>
        public void Regrow()
        {
            Settle();
            transform.localScale=restScale;
            SetSolid(true);
            gameObject.SetActive(true);
        }

        void SetSolid(bool solid)
        {
            foreach(var body in GetComponents<Collider>())body.enabled=solid;
        }

        void Begin(Reaction next,Vector3 from)
        {
            Vector3 away=transform.position-from;
            away.y=0;
            if(away.sqrMagnitude<.0001f)away=Vector3.forward;
            // Rotating about this axis tips the top of the node away from the striker.
            tiltAxis=Vector3.Cross(Vector3.up,away.normalized);
            reaction=next;
            elapsed=0;
            enabled=true;
        }

        // Only runs while a reaction is playing; the component is disabled otherwise.
        void Update()
        {
            elapsed+=Time.deltaTime;
            if(reaction==Reaction.Wobble)Wobble();
            else if(Definition.Falls)Topple();
            else Pop();
        }

        void Wobble()
        {
            float progress=elapsed/WobbleSeconds;
            if(progress>=1){Settle();return;}
            float tilt=Mathf.Sin(elapsed*WobbleFrequency)*wobbleDegrees*(1-progress);
            transform.rotation=Quaternion.AngleAxis(tilt,tiltAxis)*restRotation;
        }

        void Topple()
        {
            float progress=elapsed/FallSeconds;
            if(progress>=1){Remove();return;}
            // Slow start, fast finish, like a real tree going over.
            transform.rotation=Quaternion.AngleAxis(progress*progress*FallDegrees,tiltAxis)*restRotation;
        }

        void Pop()
        {
            float progress=elapsed/PopSeconds;
            if(progress>=1){Remove();return;}
            transform.localScale=restScale*(1-progress);
        }

        void Settle()
        {
            transform.rotation=restRotation;
            reaction=Reaction.None;
            enabled=false;
        }

        void Remove()
        {
            Settle();
            transform.localScale=restScale;
            gameObject.SetActive(false);
        }
    }
}
