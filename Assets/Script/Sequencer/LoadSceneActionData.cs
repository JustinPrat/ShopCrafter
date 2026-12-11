using System.Collections;
using UnityEngine;

namespace Sequencer.Actions
{
    [CreateAssetMenu(fileName = "LoadSceneActionData", menuName = "Sequencer/LoadSceneActionData")]
    public class LoadSceneActionData : SequenceActionData
    {
        public int SceneToLoad;
        public ManagerRefs ManagerRefs;

        public override SequenceActionBehavior CreateBehavior(GameObject owner)
        {
            LoadSceneActionBehavior behavior = new LoadSceneActionBehavior();
            behavior.Setup(this, owner);
            return behavior;
        }

        public class LoadSceneActionBehavior : SequenceActionBehavior
        {
            private LoadSceneActionData data;

            public void Setup(LoadSceneActionData data, GameObject owner)
            {
		        this.data = data;
		        this.owner = owner;
            }

            public override IEnumerator Execute()
            {
                data.ManagerRefs.SaveManager.LoadScene(data.SceneToLoad);
                yield return null;
            }

            public override void SetExecuteBaseValue()
            {
            }

            public override void Stop()
            {            }
        }
    }
}