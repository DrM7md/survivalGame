using UnityEngine;
using UnityEngine.Rendering;

namespace Wildhaven
{
    /// <summary>
    /// Owns the sun, the moon and the sky, and drives all of the world's light from the game
    /// clock: direct light, the ambient colours the shaders read, the sky gradient and the fog.
    /// The time of day places the sun; the day of the journey places the moon behind it
    /// (see <see cref="MoonCycle"/>), which gives the moon its phases.
    /// </summary>
    public sealed class DayNightLighting
    {
        const string SkyShaderName="WildhavenSky";
        const float SunriseHour=6,SunYaw=-32;
        const float NoonIntensity=1.25f,MoonIntensity=.3f,FogDensity=.0034f;
        // Clouds: share of the sky they cover, height of the layer and size of the pattern in metres, drift in metres a second.
        const float CloudCover=.5f,CloudHeight=650,CloudPatternSize=1700,CloudDrift=9;
        // The sun counts as low, and the light turns golden, within this height of the horizon.
        const float GoldenBand=.32f;

        static readonly Color DaySun=new Color(1,.95f,.84f),GoldenSun=new Color(1,.62f,.34f),Moon=new Color(.55f,.68f,.95f);
        static readonly Color DayZenith=new Color(.24f,.52f,.86f),NightZenith=new Color(.02f,.04f,.10f);
        static readonly Color DayHorizon=new Color(.72f,.86f,.92f),NightHorizon=new Color(.06f,.10f,.17f),GoldenHorizon=new Color(.98f,.66f,.42f);
        static readonly Color DayAmbientSky=new Color(.50f,.60f,.70f),NightAmbientSky=new Color(.14f,.19f,.31f);
        static readonly Color DayAmbientGround=new Color(.34f,.36f,.28f),NightAmbientGround=new Color(.07f,.09f,.13f);

        static readonly int AmbientSky=Shader.PropertyToID("_WildAmbientSky"),AmbientGround=Shader.PropertyToID("_WildAmbientGround");
        static readonly int SkyZenith=Shader.PropertyToID("_WildSkyZenith"),SkyHorizon=Shader.PropertyToID("_WildSkyHorizon");
        static readonly int SunColor=Shader.PropertyToID("_WildSunColor"),SunDirection=Shader.PropertyToID("_WildSunDirection");
        static readonly int MoonDirection=Shader.PropertyToID("_WildMoonDirection"),SkyAxis=Shader.PropertyToID("_WildSkyAxis"),CloudLayer=Shader.PropertyToID("_WildClouds");

        readonly Light light;
        readonly Material sky;

        public DayNightLighting()
        {
            light=new GameObject("Sun and moon").AddComponent<Light>();
            light.type=LightType.Directional;
            light.shadows=LightShadows.Soft;
            light.shadowStrength=.8f;

            var shader=Resources.Load<Shader>(SkyShaderName);
            if(shader==null)throw new System.InvalidOperationException(SkyShaderName+" shader is missing from Resources.");
            sky=new Material(shader);
            RenderSettings.skybox=sky;
            RenderSettings.sun=light;
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=FogDensity;
            RenderSettings.ambientMode=AmbientMode.Flat;
            // The sun and moon both turn about this one axis.
            Shader.SetGlobalVector(SkyAxis,Quaternion.Euler(0,SunYaw,0)*Vector3.right);
            Shader.SetGlobalVector(CloudLayer,new Vector4(CloudCover,CloudHeight,1/CloudPatternSize,CloudDrift));
        }

        public void Dispose(){Object.Destroy(sky);}

        /// <param name="minutes">Game minutes since the journey began.</param>
        public void Apply(float minutes)
        {
            float sunAngle=(minutes%Balance.MinutesPerDay/60-SunriseHour)/24*360;
            float phase=MoonCycle.Phase(minutes),moonLit=MoonCycle.LitShare(phase);
            // The moon trails the sun by a full turn over its cycle: beside it when new, opposite when full.
            Vector3 towardsSun=Towards(sunAngle),towardsMoon=Towards(sunAngle-phase*360);
            float height=towardsSun.y;
            // 0 at night, 1 in full daylight, and how close the sun is to the horizon.
            float day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.12f,.22f,height));
            float golden=Mathf.Clamp01(1-Mathf.Abs(height-.04f)/GoldenBand);

            ApplyDirectLight(towardsSun,towardsMoon,moonLit,golden);

            Color horizon=Color.Lerp(Color.Lerp(NightHorizon,DayHorizon,day),GoldenHorizon,golden*.7f);
            Color zenith=Color.Lerp(NightZenith,DayZenith,day);
            Color ambientSky=Color.Lerp(Color.Lerp(NightAmbientSky,DayAmbientSky,day),GoldenHorizon,golden*.18f);
            Color ambientGround=Color.Lerp(NightAmbientGround,DayAmbientGround,day);
            Color sunDisc=Color.Lerp(DaySun,GoldenSun,golden)*Mathf.Clamp01(height*6+.6f)*2;

            Shader.SetGlobalVector(AmbientSky,ambientSky.linear);
            Shader.SetGlobalVector(AmbientGround,ambientGround.linear);
            Shader.SetGlobalVector(SkyHorizon,horizon.linear);
            Color zenithLinear=zenith.linear;
            // The spare channel tells the sky shader how much night there is, for the stars.
            Shader.SetGlobalVector(SkyZenith,new Vector4(zenithLinear.r,zenithLinear.g,zenithLinear.b,1-day));
            Shader.SetGlobalVector(SunColor,sunDisc.linear);
            Shader.SetGlobalVector(SunDirection,towardsSun);
            // The spare channel tells the sky how much of the moon's face is lit, for its halo.
            Shader.SetGlobalVector(MoonDirection,new Vector4(towardsMoon.x,towardsMoon.y,towardsMoon.z,moonLit));
            RenderSettings.fogColor=horizon;
            RenderSettings.ambientLight=ambientSky;
        }

        // The direction towards a body that has turned this many degrees about the sky's axis since rising.
        static Vector3 Towards(float degrees){return -(Quaternion.Euler(degrees,SunYaw,0)*Vector3.forward);}

        // One light does both jobs: it is the sun while the sun is up and the moon otherwise.
        // It fades to nothing at the changeover, so the swap is never seen. Moonlight is as
        // strong as the moon is full and high; with no moon in the sky the night has only its
        // ambient light.
        void ApplyDirectLight(Vector3 towardsSun,Vector3 towardsMoon,float moonLit,float golden)
        {
            bool sunUp=towardsSun.y>0;
            float strength=HeightStrength(Mathf.Abs(towardsSun.y));
            if(!sunUp)strength*=HeightStrength(towardsMoon.y)*moonLit;
            light.intensity=strength*(sunUp?NoonIntensity:MoonIntensity);
            light.color=sunUp?Color.Lerp(DaySun,GoldenSun,golden):Moon;
            // A light that gives nothing keeps its last aim rather than turning to shine up from below.
            if(strength>0)light.transform.rotation=Quaternion.LookRotation(sunUp?-towardsSun:-towardsMoon);
        }

        // How much of its light a body gives at a height above the horizon: none while it is on it.
        static float HeightStrength(float height){return Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.3f,height));}
    }
}
