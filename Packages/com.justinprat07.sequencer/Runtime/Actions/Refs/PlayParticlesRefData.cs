using System;
using System.Collections;
using UnityEngine;

namespace Sequencer.Actions
{
    [Serializable]
    public class PlayParticlesRefData : SequenceRefActionData
    {
        [SerializeField]
        private bool play = true;

        [SerializeField] 
        private ParticleSystem particleSystem;

        public override IEnumerator Execute()
        {
            if (play)
                particleSystem.Play();
            else
                particleSystem.Stop();

            yield return null;
        }

        public override void SetExecuteBaseValue()
        {
        }

        public override void Stop()
        {
        }
    }
}
