using TriInspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField]
    private AdvancedButton continueGame;

    [SerializeField]
    private AdvancedButton startGame;

    [Scene, SerializeField]
    private string loadedScene;

    [SerializeField]
    private ManagerRefs managerRefs;

    private void Start()
    {
        if (managerRefs.InputManager.IsGamepad)
            EventSystem.current.SetSelectedGameObject(managerRefs.SaveManager.HasSave ? continueGame.gameObject : startGame.gameObject);

        if (!managerRefs.SaveManager.HasSave)
            continueGame.gameObject.SetActive(false);

        managerRefs.InputManager.OnInputDeviceChanged += OnInputDeviceChanged;
    }

    private void OnDestroy()
    {
        managerRefs.InputManager.OnInputDeviceChanged -= OnInputDeviceChanged;
    }

    private void OnInputDeviceChanged()
    {
        if (managerRefs.InputManager.IsGamepad)
            EventSystem.current.SetSelectedGameObject(managerRefs.SaveManager.HasSave ? continueGame.gameObject : startGame.gameObject);
    }

    public void ContinueGame()
    {
        SceneManager.LoadScene(loadedScene);
    }

    public void StartGame()
    {
        managerRefs.SaveManager.DeleteSave();
        ContinueGame();
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
