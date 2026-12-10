using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wildhaven
{
    /// <summary>
    /// The look of the final image: per-platform quality and the post-processing applied on top
    /// of the rendered scene. Kept in one place so the picture can be tuned without hunting.
    /// </summary>
    public static class RenderSetup
    {
        const float DesktopShadowDistance=130,MobileShadowDistance=45,MobileRenderScale=.8f;

        public static void Apply(Camera view,bool mobile)
        {
            var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pipeline!=null)
            {
                pipeline.shadowDistance=mobile?MobileShadowDistance:DesktopShadowDistance;
                pipeline.renderScale=mobile?MobileRenderScale:1;
            }

            var cameraData=view.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing=true;
            cameraData.renderShadows=true;

            var volume=new GameObject("Post-processing").AddComponent<Volume>();
            volume.isGlobal=true;
            volume.profile=BuildProfile(mobile);
        }

        static VolumeProfile BuildProfile(bool mobile)
        {
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();

            // Neutral tonemapping keeps the hand-picked colours; it only tames the brightest ones.
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);

            var grade=profile.Add<ColorAdjustments>(true);
            grade.contrast.Override(8);
            grade.saturation.Override(10);

            if(mobile)return profile;

            var bloom=profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(.4f);
            bloom.scatter.Override(.65f);

            var vignette=profile.Add<Vignette>(true);
            vignette.intensity.Override(.2f);
            vignette.smoothness.Override(.5f);
            return profile;
        }
    }
}
