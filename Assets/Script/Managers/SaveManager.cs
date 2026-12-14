using OdinSerializer;
using SaveSystem;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour, IInitializableManager
{
    [SerializeField]
    private ManagerRefs managerRefs;

    [SerializeField] 
    private IdentifiableSODatabase soDatabase;

    [Serializable]
    public struct GameSave
    {
        [OdinSerialize]
        public int version;
        [OdinSerialize]
        public Dictionary<string, string> SaveData;
    }

    private Dictionary<string, string> saveData = new Dictionary<string, string>();
    private const DataFormat DATA_FORMAT = DataFormat.JSON;
    private SerializationContext serializationContext;
    private DeserializationContext deserializationContext;

    private string FullPath => Path.Combine(Application.persistentDataPath, "Saves", "save.json");
    public bool HasSave => File.Exists(FullPath);

    public void LoadScene(int index)
    {
        managerRefs.GameEventsManager.OnRequestSceneLoad?.Invoke();
        SceneManager.LoadScene(index);
    }

    public void Register(ManagerRefs refs)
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

        managerRefs.SaveManager = this;
        LoadSave();
    }

    public void Init(ManagerRefs refs)
    {
    }

    public void Save(string key, string value)
    {
        saveData[key] = value;
    }

    public void Save<T>(string key, T value)
    {
        byte[] bytes = SerializationUtility.SerializeValue(value, DATA_FORMAT, serializationContext);
        string stringData = Encoding.ASCII.GetString(bytes);
        managerRefs.SaveManager.Save(key, stringData);
    }

    public string Load(string key)
    {
        if (!saveData.ContainsKey(key))
            return null;

        return saveData[key];
    }

    public T Load<T>(string key)
    {
        if (!saveData.ContainsKey(key))
            return default(T);

        string data = saveData[key];
        byte[] bytes = Encoding.ASCII.GetBytes(data);
        return SerializationUtility.DeserializeValue<T>(bytes, DATA_FORMAT, deserializationContext);
    }

    private void OnDestroy()
    {
        WriteSave();
    }

    private void WriteSave()
    {
        GameSave gameSave = new GameSave()
        {
            version = 0,
            SaveData = saveData
        };

        byte[] bytes = SerializationUtility.SerializeValue(gameSave, OdinSerializer.DataFormat.JSON);

        string directory = Path.GetDirectoryName(FullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = FullPath + ".tmp";
        File.WriteAllBytes(tempPath, bytes);

        if (File.Exists(FullPath))
        {
            File.Replace(tempPath, FullPath, null);
        }
        else
        {
            File.Move(tempPath, FullPath);
        }
    }

    private void LoadSave()
    {
        if (!File.Exists(FullPath))
            return;

        byte[] bytes = File.ReadAllBytes(FullPath);
        GameSave loadedData = SerializationUtility.DeserializeValue<GameSave>(bytes, OdinSerializer.DataFormat.JSON);
        saveData = loadedData.SaveData;
    }

    public void DeleteSave()
    {
        saveData.Clear();
        managerRefs.GameEventsManager.SaveEvents.ResetSave();

        if (!File.Exists(FullPath))
            return;

        File.Delete(FullPath);
    }
}
