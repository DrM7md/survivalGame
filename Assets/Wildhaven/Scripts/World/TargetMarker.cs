using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    /// <summary>
    /// A small gold gem marking the exact spot the next blow will land on. It stays small and is
    /// put away during a swing, so it never hides the tool striking home.
    /// </summary>
    public sealed class TargetMarker : MonoBehaviour
    {
        // Half-size in metres: the gem mesh has a radius of one.
        const float Size=.045f,BobHeight=.03f,BobSpeed=5,SpinDegreesPerSecond=160;
        const string Gold="#FFD75E";

        Transform gem;
        Vector3 anchor;

        public void Initialize(ShapeFactory shapes)
        {
            gem=shapes.Detail(shapes.Gem,transform,Vector3.zero,new Vector3(Size,Size*1.5f,Size),Gold);
            gem.name="Target marker";
            gem.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            Hide();
        }

        public void Show(Vector3 point)
        {
            anchor=point;
            if(enabled)return;
            enabled=true;
            gem.gameObject.SetActive(true);
            Update();
        }

        public void Hide()
        {
            enabled=false;
            gem.gameObject.SetActive(false);
        }

        void Update()
        {
            gem.position=anchor+Vector3.up*(Mathf.Sin(Time.time*BobSpeed)*BobHeight);
            gem.Rotate(Vector3.up,SpinDegreesPerSecond*Time.deltaTime,Space.World);
        }
    }
}
