using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// The physics questions building asks of the scene: what the builder is looking at, and
    /// whether something that is not a built piece (a tree, a rock, the survivor) is in the way.
    /// The rules themselves are in <see cref="BuildRules"/>; this only supplies what they cannot see.
    /// </summary>
    public sealed class BuildProbe
    {
        // The camera may trail well behind the survivor, so the look reaches further than the arm.
        const float LookRange=22,OpenAirDistance=9;
        // The obstruction test uses a slightly smaller box, so touching a neighbour is not being in its way.
        const float BoxShrink=.06f;

        readonly RaycastHit[] hits=new RaycastHit[16];
        readonly Collider[] touching=new Collider[16];
        readonly Transform survivor;

        public BuildProbe(Transform survivor)
        {
            this.survivor=survivor;
        }

        /// <summary>
        /// The first thing the view ray lands on, ignoring the survivor. Looking at open sky, the
        /// spot is the ground a few steps along the look instead.
        /// </summary>
        public Vector3 LookSpot(Ray view,out StructurePiece piece)
        {
            piece=null;
            int count=Physics.RaycastNonAlloc(view,hits,LookRange,~0,QueryTriggerInteraction.Ignore);
            int nearest=-1;
            for(int i=0;i<count;i++)
            {
                if(hits[i].collider.transform==survivor)continue;
                if(nearest<0||hits[i].distance<hits[nearest].distance)nearest=i;
            }
            if(nearest<0)
            {
                Vector3 ahead=view.GetPoint(OpenAirDistance);
                return IslandWorld.OnGround(ahead.x,ahead.z);
            }
            piece=StructurePiece.Of(hits[nearest].collider);
            return hits[nearest].point;
        }

        /// <summary>Whether a tree, a rock or the survivor stands where this piece would go.</summary>
        public bool Obstructed(Placement placement)
        {
            Box bounds=PieceCatalog.Get(placement.Kind).Bounds;
            Quaternion rotation=Structures.Rotation(placement.Yaw);
            Vector3 centre=new Vector3(placement.X,placement.Y,placement.Z)+rotation*new Vector3(bounds.X,bounds.Y,bounds.Z);
            Vector3 half=Vector3.Max(new Vector3(bounds.HalfX,bounds.HalfY,bounds.HalfZ)-Vector3.one*BoxShrink,Vector3.one*.01f);
            int count=Physics.OverlapBoxNonAlloc(centre,half,touching,rotation,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                // The ground is the only mesh collider, and built pieces are judged by the rules.
                if(touching[i] is MeshCollider||StructurePiece.Of(touching[i])!=null)continue;
                return true;
            }
            return false;
        }
    }
}
