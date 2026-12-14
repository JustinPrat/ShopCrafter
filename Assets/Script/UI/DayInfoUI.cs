using TMPro;
using UnityEngine;

public class DayInfoUI : MonoBehaviour
{
    [SerializeField]
    private ManagerRefs managerRef;

    [SerializeField]
    private TextMeshProUGUI dayPeriodText;

    [SerializeField]
    private TextMeshProUGUI dayTimeText;

    [SerializeField]
    private TextMeshProUGUI dayDateText;

    public void UpdateDayDateTime(bool period, bool time, bool date)
    {
        if (period)
            dayPeriodText.text = managerRef.PNJManager.CurrentDayPeriod.ToString();

        if (time)
            dayTimeText.text = managerRef.PNJManager.CurrentHourDayTime.Hour + ":00";

        if (date)
            dayDateText.text = managerRef.PNJManager.CurrentHourDayTime.Day.ToString("D2") + "/" + managerRef.PNJManager.CurrentHourDayTime.Month.ToString("D2") + "/" + managerRef.PNJManager.CurrentHourDayTime.Year;
    }
}
