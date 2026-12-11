using System.Collections;
using UnityEngine;

namespace Sequencer.Actions
{
    [CreateAssetMenu(fileName = "CloseViewActionData", menuName = "Sequencer/CloseViewActionData")]
    public class CloseViewActionData : SequenceActionData
    {
        public enum View
        {
            Dialogue
        }

        public ManagerRefs ManagerRefs;
        public View ClosedView;

        public override SequenceActionBehavior CreateBehavior(GameObject owner)
        {
            CloseViewActionBehavior behavior = new CloseViewActionBehavior();
            behavior.Setup(this, owner);
            return behavior;
        }

        public class CloseViewActionBehavior : SequenceActionBehavior
        {
            private CloseViewActionData data;

            public void Setup(CloseViewActionData data, GameObject owner)
            {
		        this.data = data;
		        this.owner = owner;
            }

            public override IEnumerator Execute()
            {
                CloseView();
                yield return null;
            }

            public override void SetExecuteBaseValue()
            {
            }

            public override void Stop()
            {                CloseView();            }

            private void CloseView()
            {
                switch (data.ClosedView)
                {
                    case View.Dialogue:
                        data.ManagerRefs.UIManager.ToggleDialoguePNJView(false);
                        break;
                }
            }
        }
    }
}