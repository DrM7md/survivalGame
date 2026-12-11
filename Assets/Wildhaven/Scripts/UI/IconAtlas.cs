using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Wildhaven
{
    /// <summary>
    /// The pictures of every building piece and every item, photographed once at start-up from
    /// the real game models by a camera nobody sees, and packed into one texture. The HUD, the
    /// bag and the toasts all take their pictures from here, so an icon always looks like the
    /// thing in the world. Each subject is shot twice, on black and on white: the difference
    /// gives its exact outline, whatever the render pipeline does with alpha.
    /// </summary>
    public sealed class IconAtlas : IDisposable
    {
        const int Cell=128,Supersample=2,Columns=8;
        // A layer no other object uses, so the studio camera sees only the subject.
        const int StudioLayer=31;
        const float FieldOfView=22,Margin=1.08f;
        // The three-quarter view every subject is seen from: looking down a little, from front right.
        static readonly Quaternion View=Quaternion.Euler(24,-34,0);
        // The key light comes over the photographer's left shoulder.
        static readonly Vector3 KeyLight=new Vector3(.55f,-.75f,.45f);
        static readonly Color KeyColor=new Color(1,.96f,.88f);
        const float KeyIntensity=1.2f;
        static readonly int CloudLayer=Shader.PropertyToID("_WildClouds");

        readonly Texture2D atlas;
        readonly Dictionary<PieceKind,Sprite> pieces=new Dictionary<PieceKind,Sprite>();
        readonly Dictionary<Item,Sprite> items=new Dictionary<Item,Sprite>();

        public Sprite Piece(PieceKind kind){return pieces[kind];}
        public Sprite Item(Item item){return items[item];}
        public StyleBackground PieceImage(PieceKind kind){return new StyleBackground(pieces[kind]);}
        public StyleBackground ItemImage(Item item){return new StyleBackground(items[item]);}

        /// <summary>Photographs everything. Call while the world is lit by day; it takes a few milliseconds.</summary>
        /// <param name="pieceMesh">The full-detail mesh of a building piece, with its colours on the vertices.</param>
        public IconAtlas(ShapeFactory shapes,Func<PieceKind,Mesh> pieceMesh)
        {
            int count=PieceCatalog.All.Length+ItemCatalog.All.Length;
            int rows=(count+Columns-1)/Columns;
            atlas=new Texture2D(Columns*Cell,rows*Cell,TextureFormat.RGBA32,false){name="Icon atlas",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var clear=new Color32[atlas.width*atlas.height];
            atlas.SetPixels32(clear);

            using(var studio=new Studio())
            using(var models=new ItemModels(shapes))
            {
                int slot=0;
                foreach(var definition in PieceCatalog.All)
                {
                    var subject=new GameObject("Icon "+definition.Kind);
                    shapes.Show(pieceMesh(definition.Kind),"Piece",subject.transform);
                    pieces.Add(definition.Kind,Shoot(studio,subject,slot++));
                }
                foreach(var definition in ItemCatalog.All)
                {
                    var subject=new GameObject("Icon "+definition.Item);
                    models.Build(definition.Item,subject.transform);
                    items.Add(definition.Item,Shoot(studio,subject,slot++));
                }
            }
            atlas.Apply(false,true);
        }

        public void Dispose()
        {
            foreach(var sprite in pieces.Values)UnityEngine.Object.Destroy(sprite);
            foreach(var sprite in items.Values)UnityEngine.Object.Destroy(sprite);
            UnityEngine.Object.Destroy(atlas);
        }

        Sprite Shoot(Studio studio,GameObject subject,int slot)
        {
            foreach(var part in subject.GetComponentsInChildren<Transform>(true))part.gameObject.layer=StudioLayer;
            subject.transform.position=Studio.Spot;
            int x=slot%Columns*Cell,y=(atlas.height/Cell-1-slot/Columns)*Cell;
            studio.Photograph(subject,atlas,x,y);
            UnityEngine.Object.DestroyImmediate(subject);
            return Sprite.Create(atlas,new Rect(x,y,Cell,Cell),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        }

        /// <summary>The camera, its film and the borrowed sun, set up for one session of photographs and put back afterwards.</summary>
        sealed class Studio : IDisposable
        {
            /// <summary>Far above the island, where nothing else stands.</summary>
            public static readonly Vector3 Spot=new Vector3(0,3000,0);
            const int Size=Cell*Supersample;

            readonly Camera camera;
            readonly RenderTexture film;
            readonly Texture2D readBack;
            readonly Light sun;
            readonly Quaternion sunRotation;
            readonly float sunIntensity;
            readonly Color sunColor;
            readonly bool fog;
            readonly Vector4 clouds;

            public Studio()
            {
                film=new RenderTexture(Size,Size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Icon film"};
                readBack=new Texture2D(Size,Size,TextureFormat.RGBA32,false);
                camera=new GameObject("Icon camera").AddComponent<Camera>();
                camera.enabled=false;
                camera.cullingMask=1<<StudioLayer;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.fieldOfView=FieldOfView;
                camera.allowHDR=false;
                camera.allowMSAA=false;
                camera.targetTexture=film;
                var data=camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing=false;
                data.renderShadows=true;
                data.antialiasing=AntialiasingMode.None;

                // No fog and no passing cloud shadows in the studio; the island's sun, turned to light the subject well.
                fog=RenderSettings.fog;
                RenderSettings.fog=false;
                clouds=Shader.GetGlobalVector(CloudLayer);
                Shader.SetGlobalVector(CloudLayer,new Vector4(0,clouds.y,clouds.z,clouds.w));
                sun=RenderSettings.sun;
                if(sun!=null)
                {
                    sunRotation=sun.transform.rotation;
                    sunIntensity=sun.intensity;
                    sunColor=sun.color;
                    sun.transform.rotation=Quaternion.LookRotation(View*KeyLight.normalized);
                    sun.intensity=KeyIntensity;
                    sun.color=KeyColor;
                }
            }

            public void Dispose()
            {
                RenderSettings.fog=fog;
                Shader.SetGlobalVector(CloudLayer,clouds);
                if(sun!=null)
                {
                    sun.transform.rotation=sunRotation;
                    sun.intensity=sunIntensity;
                    sun.color=sunColor;
                }
                camera.targetTexture=null;
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                UnityEngine.Object.DestroyImmediate(film);
                UnityEngine.Object.DestroyImmediate(readBack);
            }

            /// <summary>Frames the subject, shoots it on black and on white, and writes the cut-out into the atlas at (x, y).</summary>
            public void Photograph(GameObject subject,Texture2D atlas,int x,int y)
            {
                var renderers=subject.GetComponentsInChildren<Renderer>();
                if(renderers.Length==0)return;
                Bounds bounds=renderers[0].bounds;
                foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                float radius=bounds.extents.magnitude;
                float distance=radius/Mathf.Sin(FieldOfView*.5f*Mathf.Deg2Rad)*Margin;
                Vector3 forward=View*Vector3.forward;
                camera.transform.SetPositionAndRotation(bounds.center-forward*distance,View);
                camera.nearClipPlane=Mathf.Max(.01f,distance-radius*2);
                camera.farClipPlane=distance+radius*2;

                Color32[] onBlack=Shoot(Color.black),onWhite=Shoot(Color.white);
                var cut=new Color32[Cell*Cell];
                for(int row=0;row<Cell;row++)
                    for(int column=0;column<Cell;column++)
                    {
                        // Average a square of film pixels, weighting colour by how solid each is.
                        float r=0,g=0,b=0,a=0;
                        for(int sy=0;sy<Supersample;sy++)
                            for(int sx=0;sx<Supersample;sx++)
                            {
                                int index=(row*Supersample+sy)*Size+column*Supersample+sx;
                                Color32 dark=onBlack[index],light=onWhite[index];
                                float alpha=1-((light.r-dark.r)+(light.g-dark.g)+(light.b-dark.b))/(3*255f);
                                alpha=Mathf.Clamp01(alpha);
                                r+=dark.r;g+=dark.g;b+=dark.b;a+=alpha;
                            }
                        int samples=Supersample*Supersample;
                        float solid=a/samples;
                        // On black the colour came out multiplied by its own opacity: divide it back out.
                        float scale=solid>.004f?1/(solid*samples*255f):0;
                        cut[row*Cell+column]=new Color(Mathf.Clamp01(r*scale),Mathf.Clamp01(g*scale),Mathf.Clamp01(b*scale),solid);
                    }
                atlas.SetPixels32(x,y,Cell,Cell,cut);
            }

            Color32[] Shoot(Color background)
            {
                camera.backgroundColor=background;
                var request=new UniversalRenderPipeline.SingleCameraRequest{destination=film};
                if(RenderPipeline.SupportsRenderRequest(camera,request))RenderPipeline.SubmitRenderRequest(camera,request);
                else camera.Render();
                var active=RenderTexture.active;
                RenderTexture.active=film;
                readBack.ReadPixels(new Rect(0,0,Size,Size),0,0,false);
                RenderTexture.active=active;
                return readBack.GetPixels32();
            }
        }
    }
}
