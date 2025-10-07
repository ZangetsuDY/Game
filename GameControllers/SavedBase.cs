using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class SavedBase
{
    public Vector3 playerPosition;
    public List<InventorySaveData> inventorySaveData;
    public List<InventorySaveData> hotbarSaveData;
    public List<ChestSaveData> chestSaveData;
    public List<ChestInventorySaveData> chestInventorySaveData;
    public List<PlacedObjectData> placedObjectsData;
    public List<QuestProgress> questProgressData;
    public List<string> handinQuestIDs;
}
[System.Serializable]
public class PlacedObjectData
{
    public string prefabName;
    public Vector3 position;
    public Quaternion rotation;
}

[System.Serializable]
public class ChestInventorySaveData
{
    public string chestID;
    public Vector3 position;
    public List<InventorySaveData> slotData;
}

[System.Serializable]
public class ChestSaveData
{
    public string chestID;
    public bool isOpened;
}