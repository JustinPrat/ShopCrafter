using System;

public class SaveEvents
{
    public event Action OnResetSave;
    public void ResetSave()
    {
        if (OnResetSave != null)
            OnResetSave.Invoke();
    }
}
