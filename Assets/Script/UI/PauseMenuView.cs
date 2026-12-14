using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class PauseMenuView : UIView
{
    [SerializeField]
    private AdvancedButton gamepadFirstSelected;

    private float previousTimescale;

    public override void Toggle(bool isOn)
    {
        base.Toggle(isOn);
        
        if (isOn)
        {
            previousTimescale = Time.timeScale;
            Time.timeScale = 0;

            if (managerRefs.InputManager.IsGamepad)
            {
                EventSystem.current.SetSelectedGameObject(gamepadFirstSelected.gameObject);
            }
        }
        else
        {
            Time.timeScale = previousTimescale;
        }
    }

    protected override void OnInputDeviceChanged()
    {
        base.OnInputDeviceChanged();

        if (managerRefs.InputManager.IsGamepad)
        {
            EventSystem.current.SetSelectedGameObject(gamepadFirstSelected.gameObject);
        }
    }

    public void Continue()
    {
        managerRefs.UIManager.TogglePauseMenuView(false);
    }

    public void ReturnToMenu()
    {
        SceneManager.LoadScene(0);
        Continue();
    }
}
