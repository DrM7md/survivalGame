using System;
using UnityEngine;

namespace Wildhaven
{
    /// <summary>Writes the game to disk on a timer and whenever something worth keeping happens.</summary>
    public sealed class AutoSaver
    {
        const float IntervalSeconds=20;

        readonly SaveStore store;
        readonly SurvivalRules rules;
        readonly Transform survivor;
        readonly Action onFailed;
        float elapsed;

        public AutoSaver(SaveStore store,SurvivalRules rules,Transform survivor,Action onFailed)
        {
            this.store=store;
            this.rules=rules;
            this.survivor=survivor;
            this.onFailed=onFailed;
        }

        public void Tick(float deltaTime)
        {
            elapsed+=deltaTime;
            if(elapsed<IntervalSeconds)return;
            elapsed=0;
            SaveNow();
        }

        public void SaveNow()
        {
            if(survivor==null)return;
            Vector3 position=survivor.position;
            var data=rules.Capture(position.x,position.z,survivor.eulerAngles.y);
            if(!store.Save(data))onFailed?.Invoke();
        }
    }
}
