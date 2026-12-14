using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AdditiveStateLoader : MonoBehaviour
{
    [SerializeField]
    private ManagerRefs managerRefs;

    [SerializeField]
    private bool debug;

    [SerializeField, ShowIf(nameof(debug))]
    private int debugIndex;

    private void Start()
    {
        managerRefs.UIManager.ToggleGlobalInfoView(false);
        int index = debug ? debugIndex : managerRefs.MilestoneManager.AlternativeSpaceIndex;
        SceneManager.LoadSceneAsync(index, LoadSceneMode.Additive);
    }
}