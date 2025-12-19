using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }
    
    [Header("保存设置")]
    [SerializeField] private string saveFolderName = "Saves";
    
    [Header("事件")]
    public VoidEventSO onGameSaved;
    public VoidEventSO onGameLoaded;
    
    // 当前保存数据
    private SaveData currentSaveData;
    private string saveDirectoryPath;
    
    // 只保存一个文件，每次覆盖
    private const string SAVE_FILE_NAME = "game_save.json";
    
    // 防止递归的标志
    private bool isCurrentlyLoading = false;
    private bool isCurrentlySaving = false;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        // 初始化保存目录
        InitializeSaveDirectory();
        
        Debug.Log("SaveManager 初始化完成");
    }
    
    private void InitializeSaveDirectory()
    {
        // 使用Application.persistentDataPath跨平台
        saveDirectoryPath = Path.Combine(Application.persistentDataPath, saveFolderName);
        
        if (!Directory.Exists(saveDirectoryPath))
        {
            Directory.CreateDirectory(saveDirectoryPath);
            Debug.Log($"创建保存目录: {saveDirectoryPath}");
        }
    }
    
    /// <summary>
    /// 保存游戏 - 在场景加载完成后调用
    /// </summary>
    public bool SaveGame(string sceneName = null)
    {
        // 防止重复保存
        if (isCurrentlySaving)
        {
            Debug.Log("正在保存中，跳过");
            return false;
        }
        
        try
        {
            isCurrentlySaving = true;
            
            // 收集完整的游戏数据
            var gameData = CollectGameData(sceneName);
            if (gameData == null)
            {
                Debug.LogWarning("无法收集游戏数据，保存失败");
                isCurrentlySaving = false;
                return false;
            }
            
            // 创建保存数据
            currentSaveData = new SaveData
            {
                saveName = "游戏存档",
                saveTime = DateTime.Now,
                currentSceneName = gameData.currentSceneName,
                playerPosition = gameData.playerPosition,
                playerRotation = gameData.playerRotation,
                gameState = gameData.gameState,
                characterData = gameData.characterData,
                totalPlayTime = gameData.totalPlayTime,
                completedQuests = gameData.completedQuests,
                unlockedAreas = gameData.unlockedAreas,
                inventoryItems = gameData.inventoryItems,
                unlockedSkills = gameData.unlockedSkills
            };
            
            // 序列化为JSON
            string jsonData = JsonUtility.ToJson(currentSaveData, true);
            
            // 生成文件名
            string filePath = Path.Combine(saveDirectoryPath, SAVE_FILE_NAME);
            
            // 写入文件（覆盖之前的）
            File.WriteAllText(filePath, jsonData);
            
            Debug.Log($"游戏已保存: {filePath}");
            Debug.Log($"保存的场景: {currentSaveData.currentSceneName}");
            Debug.Log($"角色生命值: {currentSaveData.characterData?.currentHealth ?? 0}");
            Debug.Log($"角色等级: {currentSaveData.characterData?.level ?? 0}");
            
            // 触发保存事件
            onGameSaved?.RaiseEvent();
            
            isCurrentlySaving = false;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"保存游戏失败: {e.Message}");
            isCurrentlySaving = false;
            return false;
        }
    }
    
    /// <summary>
    /// 加载游戏（不触发事件）
    /// </summary>
    public bool LoadGame(bool triggerEvent = false)
    {
        // 防止递归
        if (isCurrentlyLoading)
        {
            Debug.LogWarning("已经在加载中，防止递归");
            return false;
        }
        
        try
        {
            isCurrentlyLoading = true;
            
            string filePath = Path.Combine(saveDirectoryPath, SAVE_FILE_NAME);
            
            if (!File.Exists(filePath))
            {
                Debug.LogWarning($"保存文件不存在: {filePath}");
                isCurrentlyLoading = false;
                return false;
            }
            
            // 读取文件
            string jsonData = File.ReadAllText(filePath);
            
            // 反序列化
            currentSaveData = JsonUtility.FromJson<SaveData>(jsonData);
            
            if (currentSaveData == null || !currentSaveData.HasValidData())
            {
                Debug.LogWarning("保存数据无效");
                isCurrentlyLoading = false;
                return false;
            }
            
            Debug.Log($"游戏已加载: {currentSaveData.saveName} - {currentSaveData.saveTime}");
            Debug.Log($"加载的场景: {currentSaveData.currentSceneName}");
            Debug.Log($"角色生命值: {currentSaveData.characterData?.currentHealth ?? 0}");
            
            // 可选：触发加载事件（默认不触发）
            if (triggerEvent)
            {
                onGameLoaded?.RaiseEvent();
            }
            
            isCurrentlyLoading = false;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"加载游戏失败: {e.Message}");
            isCurrentlyLoading = false;
            return false;
        }
    }
    
    /// <summary>
    /// 只加载数据但不触发任何事件
    /// </summary>
    public bool LoadGameWithoutEvent()
    {
        return LoadGame(false);
    }
    
    /// <summary>
    /// 收集完整的游戏数据
    /// </summary>
    private SaveData CollectGameData(string sceneName = null)
    {
        try
        {
            var playerController = FindObjectOfType<PlayerController>();
            var gameController = GameController.Instance;
            
            Vector3 playerPosition = Vector3.zero;
            Quaternion playerRotation = Quaternion.identity;
            
            if (playerController != null)
            {
                playerPosition = playerController.transform.position;
                playerRotation = playerController.transform.rotation;
            }
            
            // 收集角色数据
            CharacterSaveData characterData = null;
            var character = FindObjectOfType<Character>();
            if (character != null)
            {
                characterData = CharacterSaveData.FromCharacter(character);
            }
            
            // 收集解锁的技能
            List<SkillType> unlockedSkills = new List<SkillType>();
            if (character != null)
            {
                unlockedSkills = character.GetUnlockedSkills();
            }
            
            // 收集其他游戏状态
            int totalPlayTime = 0;
            List<string> completedQuests = new List<string>();
            List<string> unlockedAreas = new List<string>();
            Dictionary<string, int> inventoryItems = new Dictionary<string, int>();
            
            // 这里可以根据你的游戏逻辑添加更多状态收集
            
            // 确定场景名称
            string currentScene = sceneName;
            if (string.IsNullOrEmpty(currentScene))
            {
                currentScene = SceneManager.GetActiveScene().name;
            }
            
            return new SaveData
            {
                currentSceneName = currentScene,
                playerPosition = playerPosition,
                playerRotation = playerRotation,
                gameState = gameController?.GetCurrentState() ?? GameState.free,
                characterData = characterData,
                totalPlayTime = totalPlayTime,
                completedQuests = completedQuests,
                unlockedAreas = unlockedAreas,
                inventoryItems = inventoryItems,
                unlockedSkills = unlockedSkills
            };
        }
        catch (Exception e)
        {
            Debug.LogError($"收集游戏数据失败: {e.Message}");
            return null;
        }
    }
    
    /// <summary>
    /// 获取当前保存数据
    /// </summary>
    public SaveData GetCurrentSaveData()
    {
        return currentSaveData;
    }
}