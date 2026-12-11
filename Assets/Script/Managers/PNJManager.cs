using Alchemy.Inspector;
using OdinSerializer;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PNJManager : MonoBehaviour, IInitializableManager
{
    [SerializeField]
    private ManagerRefs managerRefs;

    [SerializeField] 
    private Transform pnjSpawnOutside;

    [SerializeField]
    private Transform pnjShopStop;

    [SerializeField]
    private float dayDuration;

    [SerializeField] 
    private int dayStartTime;

    [SerializeField] 
    private int dayEndTime;

    [SerializeField] 
    private float nearDayEndTime;

    [SerializeField]
    private int targetNumberPnj;

    [SerializeField]
    private float waitBeforeSpawnPNJ;
    
    [SerializeField]
    private List<PNJPoolElement> pnjPoolList;

    [SerializeField]
    private TextMeshProUGUI dayPeriodText;

    [SerializeField]
    private TextMeshProUGUI dayTimeText;

    [SerializeField]
    private TextMeshProUGUI dayDateText;

    [SerializeField]
    private int maxSpecialPerDay = 1;

    private List<PNJBrain> pnjList;
    private List<PNJBrain> needRespawnPNJList = new List<PNJBrain>();
    private int currentPoolIndex;
    private float waitPNJCounter;

    private List<PNJInfoData> PNJDataPoolList;
    private List<PNJInfoData> PNJDataUsedList = new List<PNJInfoData>();

    private List<PNJInfoData> SpecialPNJDataPoolList;
    private List<PNJInfoData> SpecialPNJDataUsedList = new List<PNJInfoData>();

    private float currentDayTime;
    private int dayIndex;
    private bool isNearDayEndEventTriggered;
    private DateTime currentHourDayTime;
    private DayTime dayPeriod;
    private int numberSpecialSpawnedToday;
    private float nearEndDayDuration => (nearDayEndTime / dayEndTime) * dayDuration;
    private Dictionary<IdentityData, IdentityFactory> identityFactories = new Dictionary<IdentityData, IdentityFactory>();
    private bool hasSaved;
    private bool hasLoaded;

    [Serializable]
    public enum DayTime
    {
        Morning,
        Afternoon,
        Evening,
        Night
    }

    public Vector3 PnjSpawnOutside => pnjSpawnOutside.position;
    public Vector3 PnjShopStop => pnjShopStop.position;
    public DayTime CurrentDayPeriod => dayPeriod;

    public bool HasEnoughtPNJ => pnjList.Count >= targetNumberPnj;

    [Serializable]
    private struct PNJPoolElement
    {
        public int MilestoneIndex;
        [InlineEditor]
        public PNJPool Pool;
    }

    private int PoolListCompare (PNJPoolElement a, PNJPoolElement b)
    {
        if (a.MilestoneIndex < b.MilestoneIndex)
        {
            return -1;
        }
        else if (a.MilestoneIndex == b.MilestoneIndex)
        {
            return 0;
        }
        else
        {
            return 1;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        pnjPoolList.Sort(PoolListCompare);
    }

    [Button]
    private void SkipToEndDay()
    {
        NearDayEnd();
    }
#endif

    private void UpdateDataPools(List<PNJInfoData> basicPnjPool, List<PNJInfoData> specialPnjPool)
    {
        PNJDataUsedList.Clear();
        SpecialPNJDataUsedList.Clear();
        PNJDataPoolList = new List<PNJInfoData>(basicPnjPool);
        SpecialPNJDataPoolList = new List<PNJInfoData>(specialPnjPool);
    }

    #region SAVE
    private class PNJSave
    {
        [OdinSerialize]
        public float CurrentDayTime;

        [OdinSerialize]
        public int DayIndex;

        [OdinSerialize]
        public bool IsNearDayEndEventTriggered;

        [OdinSerialize]
        public int NumberSpecialSpawnedToday;

        [OdinSerialize]
        public DayTime DayPeriod;
    }

    private void OnApplicationQuit()
    {
        SavePNJ();
    }

    private void SavePNJ()
    {
        if (hasSaved)
            return;

        hasSaved = true;
        PNJSave save = new PNJSave();
        save.CurrentDayTime = currentDayTime;
        save.DayIndex = dayIndex;
        save.IsNearDayEndEventTriggered = isNearDayEndEventTriggered;
        save.NumberSpecialSpawnedToday = numberSpecialSpawnedToday;
        save.DayPeriod = dayPeriod;

        managerRefs.SaveManager.Save<PNJSave>("pnj", save);
    }

    private void LoadPNJ()
    {
        PNJSave save = managerRefs.SaveManager.Load<PNJSave>("pnj");
        if (save != null)
        {
            hasLoaded = true;
            currentDayTime = save.CurrentDayTime;
            dayIndex = save.DayIndex;
            isNearDayEndEventTriggered = save.IsNearDayEndEventTriggered;
            numberSpecialSpawnedToday = save.NumberSpecialSpawnedToday;
            dayPeriod = save.DayPeriod;

            currentHourDayTime = new DateTime(2, 6, dayIndex + 12, dayStartTime, 0, 0);
            currentHourDayTime = currentHourDayTime.AddHours((currentDayTime / dayDuration) * (dayEndTime - dayStartTime));
            UpdateDayDateTime(true, true, true);
        }
    }

    #endregion

    private void Start()
    {
        if (!hasLoaded)
            StartDay();

        managerRefs.GameEventsManager.milestoneEvents.OnMilestoneReached += OnMilestoneReached;
    }

    public void Register(ManagerRefs refs)
    {
        managerRefs.PNJManager = this;
        pnjList = new List<PNJBrain>();
    }

    public void Init(ManagerRefs refs)
    {
        UpdateDataPools(pnjPoolList[currentPoolIndex].Pool.PNJPoolList, pnjPoolList[currentPoolIndex].Pool.SpecialPNJPool);
        LoadPNJ();
    }

    private void OnMilestoneReached(int index)
    {
        if (currentPoolIndex >= pnjPoolList.Count)
            return;

        currentPoolIndex += 1;
        UpdateDataPools(pnjPoolList[currentPoolIndex].Pool.PNJPoolList, pnjPoolList[currentPoolIndex].Pool.SpecialPNJPool);
    }

    private void Update()
    {
        bool hasPNJToSpawn = PNJDataPoolList.Count > 0 || needRespawnPNJList.Count > 0 || SpecialPNJDataPoolList.Count > 0;
        if (dayPeriod == DayTime.Afternoon && !HasEnoughtPNJ && hasPNJToSpawn)
        {
            waitPNJCounter += Time.deltaTime;

            if (waitPNJCounter >= waitBeforeSpawnPNJ)
            {
                waitPNJCounter = 0;
                SpawnPNJ();
            }
        }
       
        if (dayPeriod == DayTime.Afternoon)
        {
            currentDayTime += Time.deltaTime;
            if (currentDayTime >= nearEndDayDuration && !isNearDayEndEventTriggered)
            {
                NearDayEnd();
            }

            currentHourDayTime = currentHourDayTime.AddSeconds((Time.deltaTime / dayDuration) * ((dayEndTime - dayStartTime) * 3600f));
            UpdateDayDateTime(false, true, false);
        }

        if (dayPeriod == DayTime.Evening)
        {
            if (pnjList.Count <= 0 && managerRefs.GameMetaDataManager.PlayerInsideTrain)
            {
                currentDayTime = dayEndTime;
                EndDay();
            }
        }
    }

    private void UpdateDayDateTime(bool period, bool time, bool date)
    {
        if (period)
            dayPeriodText.text = dayPeriod.ToString();

        if (time)
            dayTimeText.text = currentHourDayTime.Hour + ":00";

        if (date)
            dayDateText.text = currentHourDayTime.Day.ToString("D2") + "/" + currentHourDayTime.Month.ToString("D2") + "/" + currentHourDayTime.Year;
    }

    public void StartDay ()
    {
        dayPeriod = DayTime.Morning;
        currentDayTime = 0;
        dayIndex++;
        isNearDayEndEventTriggered = false;
        numberSpecialSpawnedToday = 0;
        waitPNJCounter = 0;

        currentHourDayTime = new DateTime(2, 6, dayIndex + 12, dayStartTime, 0, 0);
        UpdateDayDateTime(true, true, true);

        managerRefs.GameEventsManager.dayEvents.StartDay();
    }

    public void StartAfternoon()
    {
        dayPeriod = DayTime.Afternoon;
        UpdateDayDateTime(true, false, false);
        managerRefs.GameEventsManager.dayEvents.StartAfternoon();
    }

    private void EndDay ()
    {
        dayPeriod = DayTime.Night;
        UpdateDayDateTime(true, false, false);
        managerRefs.GameEventsManager.dayEvents.EndDay();
    }

    private void NearDayEnd()
    {
        dayPeriod = DayTime.Evening;
        UpdateDayDateTime(true, false, false);
        isNearDayEndEventTriggered = true;
        managerRefs.GameEventsManager.dayEvents.NearEndDay();
    }

    private void SpawnPNJ ()
    {
        PNJBrain PNJ = null;
        if (needRespawnPNJList.Count > 0)
        {
            PNJ = needRespawnPNJList[0];
            if (PNJ.Data.IsSpecial)
            {
                numberSpecialSpawnedToday++;
            }

            PNJ.ChangeState(State.RoamingAround);
            PNJ.gameObject.SetActive(true);

            PNJ.NavMeshAgent.isStopped = false;
            PNJ.NavMeshAgent.Warp(PnjSpawnOutside);

            PNJ.Agent.Restart();

            needRespawnPNJList.Remove(PNJ);
        }
        else
        {
            bool spawnSpecial = numberSpecialSpawnedToday < maxSpecialPerDay && SpecialPNJDataPoolList.Count > 0;

            List<PNJInfoData> PNJList = PNJDataPoolList;
            List<PNJInfoData> PNJUsedList = PNJDataUsedList;

            if (spawnSpecial)
            {
                PNJList = SpecialPNJDataPoolList;
                PNJUsedList = SpecialPNJDataUsedList;
            }

            PNJInfoData PNJData = PNJList.GetRandomElement();
            PNJList.Remove(PNJData);
            PNJUsedList.Add(PNJData);

            PNJ = Instantiate(PNJData.PnjPrefab).GetComponent<PNJBrain>();
            PNJ.Setup(PNJData);

            if (PNJList.Count <= 0 && !spawnSpecial)
            {
                PNJList.AddRange(PNJUsedList);
                PNJUsedList.Clear();
            }

            PNJ.NavMeshAgent.Warp(PnjSpawnOutside);
        }
        
        if (PNJ == null)
            return;

        pnjList.Add(PNJ);
    }

    public Identity DrawIdentity(IdentityData identityData)
    {
        if (!identityFactories.TryGetValue(identityData, out IdentityFactory factory))
        {
            factory = identityData.GetFactory();
            identityFactories.Add(identityData, factory);
        }

        return factory.PickElement();
    }

    public void ResetIdentityFactories()
    {
        identityFactories.Clear();
    }

    public void RemovePnj (PNJBrain pnj)
    {
        pnjList.Remove(pnj);

        if (pnj.ShouldReturn && !needRespawnPNJList.Contains(pnj))
        {
            needRespawnPNJList.Add(pnj);
            pnj.Agent.End();
            pnj.gameObject.SetActive(false);
        }
        else
        {
            Destroy(pnj.gameObject);
        }
    }

    private void OnDestroy()
    {
        if (managerRefs.GameEventsManager != null)
        {
            managerRefs.GameEventsManager.milestoneEvents.OnMilestoneReached -= OnMilestoneReached;
        }
    }
}
