using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;


public class SaveGame : MonoBehaviour
{
    public string saveLocation;
    private InventoryController inventoryController;
    private HotbarController hotbarController;
    private EscMenuController escMenuController;
    private Chest[] chests;
    private ChestWithInventory[] chestsWithInventory;


    [System.Obsolete]
    void Start()
    {
        InitializeComponents();
        Load();
        LoadPlacedObjects();
        //Save();
    }

    [System.Obsolete]
    private void InitializeComponents()
    {
        saveLocation = Path.Combine(Application.persistentDataPath, "saveData.json");
        inventoryController = FindObjectOfType<InventoryController>(); /*FindObjectOfType*/
        hotbarController = FindObjectOfType<HotbarController>(); /*FindObjectOfType*/
        escMenuController = FindObjectOfType<EscMenuController>(); /*FindObjectOfType*/
        chests = FindObjectsOfType<Chest>();
        chestsWithInventory = FindObjectsOfType<ChestWithInventory>();

    }

    public void Save()
    {
        SavedBase saveData = new SavedBase
        {
            playerPosition = GameObject.FindGameObjectWithTag("Player").transform.position,
            inventorySaveData = inventoryController.GetInventoryItems(),
            hotbarSaveData = hotbarController.GetHotbarItems(),
            chestSaveData = GetChestsState(),
            chestInventorySaveData = GetChestInventoryData(),
            placedObjectsData = GetPlacedObjectsData(),
            questProgressData = QuestController.Instance.activeQuests,
            handinQuestIDs = QuestController.Instance.handinQuestIDs
        };
        TileManager tileManager = FindFirstObjectByType<TileManager>();
        if (tileManager != null)
        {
            tileManager.SavePlowedTiles();
            tileManager.SaveWallTiles(); // To save wall tiles
        }
        File.WriteAllText(saveLocation, JsonUtility.ToJson(saveData, true));

        if (escMenuController != null && escMenuController.GameSavedPanelUI != null)
        {
            StartCoroutine(ShowGameSavedPanel());
        }
    }
    private List<PlacedObjectData> GetPlacedObjectsData()
    {
        List<PlacedObjectData> placedObjects = new List<PlacedObjectData>();
        GameObject[] allPlacedObjects = GameObject.FindGameObjectsWithTag("PlacedObject");

        foreach (GameObject obj in allPlacedObjects)
        {
            placedObjects.Add(new PlacedObjectData
            {
                prefabName = obj.name.Replace("(Clone)", "").Trim(),
                position = obj.transform.position,
                rotation = obj.transform.rotation
            });
        }

        return placedObjects;
    }
    private List<ChestInventorySaveData> GetChestInventoryData()
    {
        List<ChestInventorySaveData> chestInventoryData = new List<ChestInventorySaveData>();
        GameObject[] placedChests = GameObject.FindGameObjectsWithTag("PlacedObject");

        foreach (GameObject chest in placedChests)
        {
            ChestWithInventory chestInventory = chest.GetComponent<ChestWithInventory>();
            if (chestInventory != null)
            {
                chestInventoryData.Add(new ChestInventorySaveData
                {
                    chestID = chestInventory.ChestID,
                    position = chest.transform.position,
                    slotData = chestInventory.GetInventoryData()
                });
            }
        }
        return chestInventoryData;
    }
    private List<ChestSaveData> GetChestsState()
    {
        List<ChestSaveData> chestStates = new List<ChestSaveData>();

        foreach (Chest chest in chests)
        {
            ChestSaveData chestSaveData = new ChestSaveData()
            {
                chestID = chest.ChestID,
                isOpened = chest.IsOpened
            };
            chestStates.Add(chestSaveData);
        }

        return chestStates;
    }
    private IEnumerator ShowGameSavedPanel()
    {
        escMenuController.GameSavedPanelUI.SetActive(true);
        yield return new WaitForSeconds(2f);
        escMenuController.GameSavedPanelUI.SetActive(false);

    }

    public void Load()
    {
        if (File.Exists(saveLocation))
        {
            SavedBase saveData = JsonUtility.FromJson<SavedBase>(File.ReadAllText(saveLocation));
            GameObject.FindGameObjectWithTag("Player").transform.position = saveData.playerPosition;

            inventoryController.SetInventoryItems(saveData.inventorySaveData);
            hotbarController.SetHotbarItems(saveData.hotbarSaveData);

            LoadChestStates(saveData.chestSaveData);
            LoadChestInventoryData(saveData.chestInventorySaveData);

            QuestController.Instance.LoadQuestProgress(saveData.questProgressData);
            QuestController.Instance.handinQuestIDs = saveData.handinQuestIDs;

            TileManager tileManager = FindFirstObjectByType<TileManager>();
            if (tileManager != null)
            {
                tileManager.LoadPlowedTiles();
                tileManager.LoadWallTiles(); // To load wall tiles
            }
        }
        else
        {
            Save();

            inventoryController.SetInventoryItems(new List<InventorySaveData>());
            hotbarController.SetHotbarItems(new List<InventorySaveData>());
        }
    }

    private void LoadChestStates(List<ChestSaveData> chestStates)
    {
        foreach (Chest chest in chests)
        {
            ChestSaveData chestSaveData = chestStates.FirstOrDefault(c => c.chestID == chest.ChestID);

            if (chestSaveData != null)
            {
                chest.SetOpened(chestSaveData.isOpened);
            }
        }
    }
    private void LoadChestInventoryData(List<ChestInventorySaveData> chestInventoryData)
    {
        if (chestInventoryData == null || chestsWithInventory == null) return;
        // Create a lookup dictionary for faster access
        Dictionary<string, ChestInventorySaveData> savedDataMap = new Dictionary<string, ChestInventorySaveData>();
        foreach (var data in chestInventoryData)
        {
            if (!string.IsNullOrEmpty(data.chestID))
            {
                savedDataMap[data.chestID] = data;
            }
        }
        foreach (ChestWithInventory chest in chestsWithInventory)
        {
            if (chest == null) continue;
            // Try to find saved data for this chest
            if (savedDataMap.TryGetValue(chest.ChestID, out ChestInventorySaveData savedData))
            {
                // Update chest position and inventory data
                chest.transform.position = savedData.position;
                if (savedData.slotData != null && savedData.slotData.Count > 0)
                {
                    chest.LoadInventoryData(savedData.slotData);
                }
            }
        }
    }
    private void LoadPlacedObjects()
    {
        if (!File.Exists(saveLocation)) return;
        string jsonData = File.ReadAllText(saveLocation);
        SavedBase saveData = JsonUtility.FromJson<SavedBase>(jsonData);
        if (saveData.placedObjectsData != null)
        {
            foreach (var objData in saveData.placedObjectsData)
            {
                GameObject prefab = Resources.Load<GameObject>("PlacedObjects/" + objData.prefabName);
                if (prefab != null)
                {
                    GameObject placedObj = Instantiate(prefab, objData.position, objData.rotation);
                    placedObj.tag = "PlacedObject";

                    // Check if this is a chest and load its inventory
                    ChestWithInventory chestInventory = placedObj.GetComponent<ChestWithInventory>();
                    if (chestInventory != null)
                    {
                        var savedChestData = saveData.chestInventorySaveData?
                            .FirstOrDefault(c => Vector3.Distance(c.position, objData.position) < 0.1f);
                        if (savedChestData != null)
                        {
                            chestInventory.LoadInventoryData(savedChestData.slotData);
                        }
                    }
                }
            }
        }
    }
}
