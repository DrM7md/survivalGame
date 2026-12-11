using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Wildhaven
{
    /// <summary>
    /// Plays the survivor's animations through a playable graph built here in code, so there is
    /// no hand-made animator asset. Three things mix:
    /// <list type="bullet">
    /// <item>moving: idle, walk, jog and sprint, weighted by ground speed (<see cref="Gait"/>) and
    /// sharing one cycle so the feet stay in step and on the ground;</item>
    /// <item>the air: the take-off, then the hang while airborne;</item>
    /// <item>one action at a time (a swing, a landing, a gesture): the whole body while standing,
    /// only the upper body while moving, so the legs keep walking under a swing.</item>
    /// </list>
    /// Time is driven from outside (<see cref="Advance"/>), so a hit-stop freezes it.
    /// </summary>
    public sealed class SurvivorAnimator : IDisposable
    {
        // Seconds to blend into and out of the air and actions; how quickly "moving" takes over.
        const float AirFade=.12f,ActionFadeIn=.1f,ActionFadeOut=.2f,MovingRate=8;
        // The take-off clip starts crouched; the leap itself begins this far in, and plays this fast.
        const float TakeOffFrom=.1f,TakeOffSpeed=1.2f,TakeOffToHang=.35f;
        // A gesture gives way once the survivor is moving faster than this (m/s).
        const float GestureCancelSpeed=.8f;
        // Below this share of a moving cycle no footsteps are heard.
        const float StepThreshold=.35f;

        static readonly SurvivorMotion[] Moving={SurvivorMotion.Idle,SurvivorMotion.Walk,SurvivorMotion.Jog,SurvivorMotion.Sprint};
        static readonly SurvivorMotion[] Actions={SurvivorMotion.JumpLand,SurvivorMotion.Slash,SurvivorMotion.PunchCross,SurvivorMotion.PunchJab,SurvivorMotion.PickUp,SurvivorMotion.Interact,SurvivorMotion.Kneel};
        const int Slots=2;

        // One action as it plays: which clip and copy, where in it and how fast.
        struct Act
        {
            public int Clip,Slot;
            public float Time,Speed,End;
            public bool Gesture,Stopping;
        }

        PlayableGraph graph;
        readonly AnimationMixerPlayable body,locomotion,air,fullActions,upperActions;
        readonly AnimationLayerMixerPlayable layers;
        readonly AnimationClipPlayable[] cycles=new AnimationClipPlayable[4],flight=new AnimationClipPlayable[2];
        // Each action clip twice (so it can blend into itself), for the whole body and the upper body.
        readonly AnimationClipPlayable[] full,upper;
        readonly float[] cycleLengths=new float[4];
        Act current,previous;
        float phase,idleTime,airWeight,movingShare,takeOff,hang;
        // How much the action shows over moving, and how far it has taken over from the one before.
        float presence,crossfade;
        bool hasCurrent,hasPrevious,jumping;

        /// <summary>Where the shared walking cycle is, 0..1: the left foot lands at the start.</summary>
        public float Phase=>phase;
        /// <summary>A foot came down: 1 the left, 2 the right.</summary>
        public event Action<int> Footfall;

        public SurvivorAnimator(Animator animator,SurvivorKit kit)
        {
            graph=PlayableGraph.Create("Survivor");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output=AnimationPlayableOutput.Create(graph,"Survivor",animator);

            locomotion=AnimationMixerPlayable.Create(graph,Moving.Length);
            for(int i=0;i<Moving.Length;i++)
            {
                cycles[i]=Clip(kit.Motion(Moving[i]),locomotion,i);
                cycleLengths[i]=kit.Motion(Moving[i]).length;
            }
            air=AnimationMixerPlayable.Create(graph,2);
            flight[0]=Clip(kit.Motion(SurvivorMotion.JumpStart),air,0);
            flight[1]=Clip(kit.Motion(SurvivorMotion.JumpAir),air,1);

            fullActions=AnimationMixerPlayable.Create(graph,Actions.Length*Slots);
            upperActions=AnimationMixerPlayable.Create(graph,Actions.Length*Slots);
            full=new AnimationClipPlayable[Actions.Length*Slots];
            upper=new AnimationClipPlayable[Actions.Length*Slots];
            for(int i=0;i<full.Length;i++)
            {
                var clip=kit.Motion(Actions[i/Slots]);
                full[i]=Clip(clip,fullActions,i);
                upper[i]=Clip(clip,upperActions,i);
            }

            body=AnimationMixerPlayable.Create(graph,3);
            graph.Connect(locomotion,0,body,0);
            graph.Connect(air,0,body,1);
            graph.Connect(fullActions,0,body,2);
            layers=AnimationLayerMixerPlayable.Create(graph,2);
            graph.Connect(body,0,layers,0);
            graph.Connect(upperActions,0,layers,1);
            layers.SetInputWeight(0,1);
            layers.SetLayerMaskFromAvatarMask(1,UpperBody());
            output.SetSourcePlayable(layers);
            graph.Play();
        }

        /// <summary>Starts a swing of the given kind; it blends over whatever was playing.</summary>
        public void Swing(StrikeStyle style)
        {
            Play(SwingMotion(style),Strikes.Profile(style).Speed,0,false);
        }

        /// <summary>A gesture (using something, building, kneeling to craft); moving cancels it.</summary>
        public void Gesture(SurvivorMotion motion,float speed)
        {
            Play(motion,speed,0,true);
        }

        public void Jump()
        {
            jumping=true;
            takeOff=0;
        }

        /// <summary>A heavy landing: a short crouch, skipped when landing on the run.</summary>
        public void Land(float speed)
        {
            jumping=false;
            if(speed<GestureCancelSpeed)Play(SurvivorMotion.JumpLand,1.6f,.05f,true);
        }

        /// <summary>Moves the animation on by a frame.</summary>
        /// <param name="speed">Ground speed actually moved, m/s.</param>
        /// <param name="airborne">Off the ground for more than a moment.</param>
        public void Advance(float speed,bool airborne,float deltaTime)
        {
            GaitMix gait=Gait.Mix(speed);
            float before=phase;
            phase=Mathf.Repeat(phase+gait.CycleRate*deltaTime,1);
            idleTime+=deltaTime;
            if(!airborne&&gait.Moving>StepThreshold&&airWeight<.5f)
            {
                int foot=Gait.Footfall(before,phase);
                if(foot!=0)Footfall?.Invoke(foot);
            }

            locomotion.SetInputWeight(0,gait.Idle);
            locomotion.SetInputWeight(1,gait.Walk);
            locomotion.SetInputWeight(2,gait.Jog);
            locomotion.SetInputWeight(3,gait.Sprint);
            cycles[0].SetTime(Mathf.Repeat(idleTime,cycleLengths[0]));
            for(int i=1;i<cycles.Length;i++)cycles[i].SetTime(phase*cycleLengths[i]);

            airWeight=Mathf.MoveTowards(airWeight,airborne?1:0,deltaTime/AirFade);
            if(airborne)hang+=deltaTime;else hang=0;
            takeOff+=deltaTime;
            float leaping=jumping?1-Mathf.Clamp01((takeOff-TakeOffToHang)/AirFade):0;
            air.SetInputWeight(0,leaping);
            air.SetInputWeight(1,1-leaping);
            flight[0].SetTime(TakeOffFrom+takeOff*TakeOffSpeed);
            flight[1].SetTime(hang);

            movingShare=Mathf.MoveTowards(movingShare,airborne?1:Mathf.Clamp01(gait.Moving*1.5f),deltaTime*MovingRate);
            if(hasCurrent&&current.Gesture&&speed>GestureCancelSpeed)current.Stopping=true;
            AdvanceActions(deltaTime);

            float action=hasCurrent?presence:0;
            float wholeBody=action*(1-movingShare);
            body.SetInputWeight(0,(1-airWeight)*(1-wholeBody));
            body.SetInputWeight(1,airWeight*(1-wholeBody));
            body.SetInputWeight(2,wholeBody);
            layers.SetInputWeight(1,action*movingShare);
            graph.Evaluate(0);
        }

        public void Dispose()
        {
            if(graph.IsValid())graph.Destroy();
        }

        void Play(SurvivorMotion motion,float speed,float from,bool gesture)
        {
            int clip=Array.IndexOf(Actions,motion);
            hasPrevious=hasCurrent&&presence>0;
            if(hasPrevious)previous=current;
            crossfade=hasPrevious?0:1;
            // The same clip may still be fading out: use its other copy.
            int slot=hasPrevious&&previous.Clip==clip?1-previous.Slot:0;
            float length=(float)full[clip*Slots].GetAnimationClip().length;
            current=new Act{Clip=clip,Slot=slot,Time=from*length,Speed=speed,End=length,Gesture=gesture};
            hasCurrent=true;
        }

        void AdvanceActions(float deltaTime)
        {
            for(int i=0;i<full.Length;i++)
            {
                fullActions.SetInputWeight(i,0);
                upperActions.SetInputWeight(i,0);
            }
            if(!hasCurrent)
            {
                presence=0;
                return;
            }

            current.Time+=deltaTime*current.Speed;
            previous.Time+=deltaTime*previous.Speed;
            crossfade=Mathf.MoveTowards(crossfade,1,deltaTime/ActionFadeIn);
            if(crossfade>=1)hasPrevious=false;
            bool ending=current.Stopping||current.Time>=current.End-ActionFadeOut*current.Speed;
            presence=Mathf.MoveTowards(presence,ending?0:1,deltaTime/(ending?ActionFadeOut:ActionFadeIn));
            if(ending&&presence<=0)
            {
                hasCurrent=hasPrevious=false;
                return;
            }
            Show(current,hasPrevious?crossfade:1);
            if(hasPrevious)Show(previous,1-crossfade);
        }

        void Show(Act act,float weight)
        {
            int input=act.Clip*Slots+act.Slot;
            float time=Mathf.Min(act.Time,act.End);
            full[input].SetTime(time);
            upper[input].SetTime(time);
            fullActions.SetInputWeight(input,weight);
            upperActions.SetInputWeight(input,weight);
        }

        AnimationClipPlayable Clip(AnimationClip clip,AnimationMixerPlayable mixer,int input)
        {
            var playable=AnimationClipPlayable.Create(graph,clip);
            playable.SetApplyFootIK(true);
            graph.Connect(playable,0,mixer,input);
            return playable;
        }

        static SurvivorMotion SwingMotion(StrikeStyle style)
        {
            switch(style)
            {
                case StrikeStyle.Chop:
                case StrikeStyle.Hew: return SurvivorMotion.Slash;
                case StrikeStyle.Cross: return SurvivorMotion.PunchCross;
                case StrikeStyle.Jab: return SurvivorMotion.PunchJab;
                default: return SurvivorMotion.PickUp;
            }
        }

        // The spine, head and arms: what a swing moves while the legs keep walking.
        static AvatarMask UpperBody()
        {
            var mask=new AvatarMask();
            for(var part=AvatarMaskBodyPart.Root;part<AvatarMaskBodyPart.LastBodyPart;part++)
                mask.SetHumanoidBodyPartActive(part,false);
            foreach(var part in new[]{AvatarMaskBodyPart.Body,AvatarMaskBodyPart.Head,AvatarMaskBodyPart.LeftArm,AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.LeftFingers,AvatarMaskBodyPart.RightFingers,AvatarMaskBodyPart.LeftHandIK,AvatarMaskBodyPart.RightHandIK})
                mask.SetHumanoidBodyPartActive(part,true);
            return mask;
        }
    }
}
