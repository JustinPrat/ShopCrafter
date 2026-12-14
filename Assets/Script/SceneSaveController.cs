using OdinSerializer;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SaveSystem
{
    [Serializable]
    public class SceneSaveData
    {
        [OdinSerialize]
        public int SaveVersion = 1;

        [OdinSerialize]
        public Dictionary<string, CraftedObjectData> ReceiverItems = new Dictionary<string, CraftedObjectData>();

        [OdinSerialize]
        public List<string> UnOpenedPickRewardables = new List<string>();

        [OdinSerialize]
        public List<SavedDroppedReward> SavedDroppedRewards = new List<SavedDroppedReward>();

        [OdinSerialize]
        public Dictionary<string, bool> UnlockableStates = new Dictionary<string, bool>();

        [OdinSerialize]
        public Dictionary<string, bool> ToggleStates = new Dictionary<string, bool>();
    }

    public class SceneSaveController : MonoBehaviour
    {
        private const DataFormat DATA_FORMAT = DataFormat.JSON;
        private const string saveKey = "train_scene";

        [Header("Scene Dependencies")]
        [SerializeField] private IdentifiableSODatabase soDatabase;
        [SerializeField] private ManagerRefs managerRefs;
        [SerializeField] private CraftedObject craftedObjectPrefab;

        [Header("Scene Elements")]
        [SerializeField] private List<CraftedItemReceiver> sceneReceivers = new List<CraftedItemReceiver>();
        [SerializeField] private List<PickRewardable> pickRewardables = new List<PickRewardable>();
        [SerializeField] private List<Unlockable> unlockables = new List<Unlockable>();
        [SerializeField] private List<ToggleActivation> toggles = new List<ToggleActivation>();

        private SerializationContext serializationContext;
        private DeserializationContext deserializationContext;
        private bool hasSaved;
        private List<SpawnedReward> spawnedRewards = new List<SpawnedReward>();

        private void Awake()
        {
            managerRefs.GameEventsManager.OnRequestSceneLoad += OnRequestSceneLoad;
            managerRefs.GameEventsManager.OnRewardSpawned += OnRewardSpawned;
            managerRefs.GameEventsManager.OnRewardDestroyed += OnRewardDestroyed;
        }

        private void Start()
        {
            IdentifiableSOReferenceResolver resolver = new IdentifiableSOReferenceResolver(soDatabase);

            serializationContext = new SerializationContext
            {
                StringReferenceResolver = resolver
            };

            deserializationContext = new DeserializationContext
            {
                StringReferenceResolver = resolver
            };

            LoadSceneState();
            managerRefs.UIManager.ToggleGlobalInfoView(true);
        }

        private void OnRewardDestroyed(SpawnedReward reward)
        {
            spawnedRewards.Remove(reward);
        }

        private void OnRewardSpawned(SpawnedReward reward)
        {
            spawnedRewards.Add(reward);
        }

        private void OnDestroy()
        {
            managerRefs.GameEventsManager.OnRequestSceneLoad -= OnRequestSceneLoad;
            managerRefs.GameEventsManager.OnRewardSpawned -= OnRewardSpawned;
            managerRefs.GameEventsManager.OnRewardDestroyed -= OnRewardDestroyed;
        }

        private void OnRequestSceneLoad()
        {
            TrySaveOnce();
        }

        private void OnApplicationQuit()
        {
            TrySaveOnce();
        }

        private void TrySaveOnce()
        {
            if (hasSaved)
                return;

            hasSaved = true;
            SaveSceneState();
        }

        public void SaveSceneState()
        {
            SceneSaveData saveData = new SceneSaveData();

            foreach (CraftedItemReceiver receiver in sceneReceivers)
            {
                if (receiver != null && receiver.HasHeldItem && !string.IsNullOrEmpty(receiver.ReceiverId))
                {
                    saveData.ReceiverItems[receiver.ReceiverId] = receiver.HeldObject.CraftedData;
                }
            }

            foreach (PickRewardable pickRewardable in pickRewardables)
            {
                if (pickRewardable != null && !pickRewardable.HasOpened && !string.IsNullOrEmpty(pickRewardable.ID))
                {
                    saveData.UnOpenedPickRewardables.Add(pickRewardable.ID);
                }
            }

            foreach (SpawnedReward spawnedReward in spawnedRewards)
            {
                SavedDroppedReward savedDroppedReward = spawnedReward.CreateSaveData();
                saveData.SavedDroppedRewards.Add(savedDroppedReward);
            }

            foreach (Unlockable unlockable in unlockables)
            {
                if (unlockable != null && !string.IsNullOrEmpty(unlockable.ID))
                {
                    saveData.UnlockableStates[unlockable.ID] = unlockable.HasBeenUnlocked;
                }
            }

            foreach (ToggleActivation toggle in toggles)
            {
                if (toggle != null && !string.IsNullOrEmpty(toggle.ID))
                {
                    saveData.ToggleStates[toggle.ID] = toggle.ActiveState;
                }
            }

            byte[] bytes = SerializationUtility.SerializeValue(saveData, DATA_FORMAT, serializationContext);
            string stringData = Encoding.ASCII.GetString(bytes);
            managerRefs.SaveManager.Save(saveKey, stringData);
        }

        public void LoadSceneState()
        {
            string data = managerRefs.SaveManager.Load(saveKey);
            if (data == null)
                return;

            byte[] bytes = Encoding.ASCII.GetBytes(data);
            SceneSaveData loadedData = SerializationUtility.DeserializeValue<SceneSaveData>(bytes, DATA_FORMAT, deserializationContext);

            if (loadedData == null || loadedData.ReceiverItems == null)
                return;

            foreach (CraftedItemReceiver receiver in sceneReceivers)
            {
                if (receiver == null || string.IsNullOrEmpty(receiver.ReceiverId))
                    continue;

                if (loadedData.ReceiverItems.TryGetValue(receiver.ReceiverId, out CraftedObjectData itemData) && itemData != null)
                {
                    itemData.InjectManagerRefs(managerRefs);
                    CraftedObject instance = Instantiate(craftedObjectPrefab);
                    instance.Init(itemData);
                    receiver.SetItem(instance);
                }
            }

            foreach (PickRewardable pickRewardable in pickRewardables)
            {
                if (pickRewardable != null)
                {
                    if (string.IsNullOrEmpty(pickRewardable.ID) || loadedData.UnOpenedPickRewardables.Contains(pickRewardable.ID))
                    {
                        //Keep same unopened
                    }
                    else
                    {
                        if (pickRewardable.ShouldDestroy)
                            Destroy(pickRewardable.gameObject);
                    }
                }
            }

            foreach (SavedDroppedReward droppedReward in loadedData.SavedDroppedRewards)
            {
                droppedReward.Restore();
            }

            foreach (Unlockable unlockable in unlockables)
            {
                if (unlockable != null && !string.IsNullOrEmpty(unlockable.ID) && loadedData.UnlockableStates[unlockable.ID])
                {
                    unlockable.LoadUnlock();
                }
            }

            foreach (ToggleActivation toggle in toggles)
            {
                if (toggle != null && !string.IsNullOrEmpty(toggle.ID) && loadedData.ToggleStates.ContainsKey(toggle.ID))
                {
                    toggle.SetState(loadedData.ToggleStates[toggle.ID]);
                }
            }
        }
    }
}