using UnityEngine;

namespace Wildhaven
{
    /// <summary>
    /// What a blow feels like at the moment it lands: the game stops dead for a few frames
    /// (hit-stop), the view jolts and tips with the blow. A felling blow hits harder. Call
    /// <see cref="Tick"/> every frame, even while paused, so the stop always ends.
    /// </summary>
    public sealed class ImpactFeel
    {
        const float HitStopSeconds=.055f,FellStopSeconds=.1f;
        const float HitShake=.05f,FellShake=.16f,HitKick=1.1f,FellKick=2.4f;
        // A blow on nothing worth gathering (a used-up node, a full bag) is felt only lightly.
        const float LightShake=.025f,LightKick=.5f;

        readonly OrbitCamera view;
        float resumeAt=-1;

        public ImpactFeel(OrbitCamera view){this.view=view;}

        /// <param name="felled">This blow used the node up: a tree comes down, a rock splits.</param>
        public void Hit(bool felled)
        {
            view.Shake(felled?FellShake:HitShake);
            view.Kick(felled?FellKick:HitKick);
            Freeze(felled?FellStopSeconds:HitStopSeconds);
        }

        /// <summary>A blow that gathered nothing.</summary>
        public void Glance()
        {
            view.Shake(LightShake);
            view.Kick(LightKick);
        }

        public void Tick()
        {
            if(resumeAt<0||Time.unscaledTime<resumeAt)return;
            resumeAt=-1;
            Time.timeScale=1;
        }

        void Freeze(float seconds)
        {
            Time.timeScale=0;
            resumeAt=Time.unscaledTime+seconds;
        }
    }
}
