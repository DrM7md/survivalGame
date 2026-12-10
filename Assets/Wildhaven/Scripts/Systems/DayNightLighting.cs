using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    /// <summary>Owns the sun and drives sun, ambient light, fog and sky colour from the game clock.</summary>
    public sealed class DayNightLighting
    {
        const float SunriseHour=6,DaylightHours=12,SunYaw=-32;
        const float NightIntensity=.13f,NoonIntensity=1.25f,FogDensity=.012f;
        static readonly Color NightSun=new Color(.45f,.57f,.76f),DaySun=new Color(1,.94f,.79f);
        static readonly Color NightAmbient=new Color(.19f,.25f,.32f),DayAmbient=new Color(.65f,.73f,.61f);
        static readonly Color NightSky=new Color(.08f,.14f,.21f);

        readonly Light sun;
        readonly Camera view;
        readonly Color daySky;

        public DayNightLighting(Camera view,Color daySky)
        {
            this.view=view;
            this.daySky=daySky;

            sun=new GameObject("Sun").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.7f;

            RenderSettings.skybox=null;
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=FogDensity;
            RenderSettings.ambientMode=AmbientMode.Flat;
        }

        public void Apply(float minuteOfDay)
        {
            float hour=minuteOfDay/60;
            // 0 at night, rising to 1 at noon.
            float daylight=Mathf.Clamp01(Mathf.Sin((hour-SunriseHour)/DaylightHours*Mathf.PI));

            sun.transform.rotation=Quaternion.Euler((hour-SunriseHour)/24*360,SunYaw,0);
            sun.intensity=Mathf.Lerp(NightIntensity,NoonIntensity,daylight);
            sun.color=Color.Lerp(NightSun,DaySun,daylight);
            RenderSettings.ambientLight=Color.Lerp(NightAmbient,DayAmbient,daylight);

            Color sky=Color.Lerp(NightSky,daySky,daylight);
            RenderSettings.fogColor=sky;
            view.backgroundColor=sky;
        }
    }
}
