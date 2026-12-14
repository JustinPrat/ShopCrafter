using UnityEngine;

public class GlobalInfoView : UIView
{
    [SerializeField]
    private DayInfoUI dayInfoUI;

    public DayInfoUI DayInfoUI => dayInfoUI;
}
