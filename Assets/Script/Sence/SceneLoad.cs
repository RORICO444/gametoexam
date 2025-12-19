using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

public class SceneLoad : MonoBehaviour
{
    [Header("玩家设置")] public Transform playerTrans;

    [Header("事件监听")] public SceneLoadEventSO loadEventSO;
    public VoidEventSO newGameEventSO;
    public VoidEventSO continueGameEventSO;

    [Header("广播")] public VoidEventSO afterSceneLoadedEvent;
    public FadeEventSO fadeEvent;

    [Header("加载设置")] [SerializeField] private float fadeDuration = 1f;

    [Header("对话设置")] [SerializeField] private LargeDialogManager dialogManager;
    [SerializeField] public bool autoPlaySceneDialog = true;
    [SerializeField] private float dialogStartDelay = 2f;

    [Header("场景")] public GameSceneSO firstLoadScene;
    public GameSceneSO menuScene;
    public Vector3 firstPosition;
    public Vector3 menuPosition;
    
    [Header("所有场景")]
    public List<GameSceneSO> allScenes;
    
    // 保存设置
    [Header("保存设置")]
    [SerializeField] private bool enableSaveOnSceneLoad = true;
    [SerializeField] private float saveDelayAfterSceneLoad = 0.5f;
    
    public static SceneLoad Instance { get; set; }

    public GameSceneSO currentLoadScene;
    private GameSceneSO sceneToLoad;
    private Vector3 positionToGo;
    private bool fadeScreen;
    private bool isLoading;
    private bool isFirstScene = true;
    private string currentSceneName;
    private SceneInstance currentSceneInstance;
    private PlayerController playerController;
    private Character character;

    // 防止在继续游戏时保存
    private bool isContinueGame = false;

    private void Awake()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            character = playerObj.GetComponent<Character>();
            if (character != null)
            {
                Debug.Log($"通过标签找到玩家角色: {character.name}");
            }
        }
        playerController = FindObjectOfType<PlayerController>();

        if (Instance != null)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        if (dialogManager == null)
        {
            dialogManager = FindObjectOfType<LargeDialogManager>();
        }

        if (dialogManager != null)
        {
            dialogManager.OnDialogEnd += OnSceneDialogEnd;
        }
    }

    private void Start()
    {
        // 进入主菜单
        OnLoadRequestEvent(menuScene, menuPosition, true);
    }

    private void OnEnable()
    {
        if (loadEventSO != null)
        {
            loadEventSO.LoadRequestEvent += OnLoadRequestEvent;
        }
    
        if (newGameEventSO != null)
        {
            newGameEventSO.OnEventRaised += NewGame;
        }
        
        if (continueGameEventSO != null)
        {
            continueGameEventSO.OnEventRaised += ContinueGame;
        }
    }

    private void OnDisable()
    {
        if (loadEventSO != null)
        {
            loadEventSO.LoadRequestEvent -= OnLoadRequestEvent;
        }
    
        if (newGameEventSO != null)
        {
            newGameEventSO.OnEventRaised -= NewGame;
        }
        
        if (continueGameEventSO != null)
        {
            continueGameEventSO.OnEventRaised -= ContinueGame;
        }

        if (dialogManager != null)
        {
            dialogManager.OnDialogEnd -= OnSceneDialogEnd;
        }
    }

    public void NewGame()
    {
        Debug.Log("开始新游戏");
        if (firstLoadScene == null)
        {
            return;
        }
        isFirstScene = true;
        isContinueGame = false;
        sceneToLoad = firstLoadScene;
        OnLoadRequestEvent(sceneToLoad, firstPosition, true);
    }

    public void OnLoadRequestEvent(GameSceneSO locationToLoad, Vector3 posToGo, bool fadeScreen)
    {
        if (isLoading)
        {
            return;
        }

        if (locationToLoad == null)
        {
            return;
        }

        if (locationToLoad.sceneReference == null)
        {
            return;
        }

        isLoading = true;
        sceneToLoad = locationToLoad;
        positionToGo = posToGo;
        this.fadeScreen = fadeScreen;

        // 不再在切换场景前保存

        if (currentLoadScene != null)
        {
            StartCoroutine(UnloadPreviousScene());
        }
        else
        {
            LoadNewScene();
        }
    }

    private IEnumerator UnloadPreviousScene()
    {
        if (fadeScreen && fadeEvent != null)
        {
            fadeEvent.FadeIn(fadeDuration);
        }

        yield return new WaitForSeconds(fadeDuration);

        if (currentLoadScene != null && currentLoadScene.sceneReference != null)
        {
            currentLoadScene.sceneReference.UnLoadScene();
        }

        if (playerTrans != null)
        {
            playerTrans.gameObject.SetActive(false);
        }

        LoadNewScene();
    }

    private void LoadNewScene()
    {
        if (sceneToLoad == null || sceneToLoad.sceneReference == null)
        {
            isLoading = false;
            return;
        }

        try
        {
            var loadingOption = sceneToLoad.sceneReference.LoadSceneAsync(
                LoadSceneMode.Additive,
                true,
                0
            );

            loadingOption.Completed += OnLoadComplete;
        }
        catch (Exception e)
        {
            isLoading = false;
        }
    }

    private void OnLoadComplete(AsyncOperationHandle<SceneInstance> obj)
    {
        if (obj.Status == AsyncOperationStatus.Succeeded)
        {
            currentSceneInstance = obj.Result;
            currentSceneName = GetSceneNameFromSceneInstance(currentSceneInstance);

            currentLoadScene = sceneToLoad;

            if (playerTrans != null)
            {
                playerTrans.position = positionToGo;
                playerTrans.gameObject.SetActive(true);
            }

            if (fadeScreen && fadeEvent != null)
            {
                fadeEvent.FadeOut(fadeDuration);
            }

            StartCoroutine(OnSceneLoadCompleteCoroutine());
            if (currentLoadScene.sceneState != GameState.menu)
            {
                playerController?.EnableMovement();
            }
        }
        else
        {
            isLoading = false;
        }
    }

    private IEnumerator OnSceneLoadCompleteCoroutine()
    {
        yield return new WaitForEndOfFrame();
        
        if (currentSceneInstance.Scene.IsValid())
        {
            SceneManager.SetActiveScene(currentSceneInstance.Scene);
        }
        
        isLoading = false;

        if (afterSceneLoadedEvent != null)
        {
            afterSceneLoadedEvent.RaiseEvent();
        }

        // 只在第一次加载场景且允许自动对话时触发对话
        if (isFirstScene && autoPlaySceneDialog)
        {
            yield return StartCoroutine(TriggerSceneDialogCoroutine());
        }

        isFirstScene = false;
        
        // 关键修改：在下一个场景加载完成后再保存
        if (ShouldSaveAfterSceneLoad())
        {
            StartCoroutine(SaveAfterSceneLoad());
        }
    }

    private IEnumerator TriggerSceneDialogCoroutine()
    {
        if (!autoPlaySceneDialog)
        {
            yield break;
        }

        if (dialogManager == null)
        {
            yield break;
        }

        if (dialogManager.IsDialogActive())
        {
            yield break;
        }

        yield return new WaitForSeconds(dialogStartDelay);

        StartSceneDialog();
    }

    private void StartSceneDialog()
    {
        if (!dialogManager)
        {
            return;
        }

        string sceneName = GetCurrentSceneName();
        string storyPath = GetStoryPathForScene(sceneName);

        if (string.IsNullOrEmpty(storyPath))
        {
            return;
        }
 
        dialogManager.StartDialog(storyPath);
    }

    /// <summary>
    /// 获取当前场景名称
    /// </summary>
    private string GetCurrentSceneName()
    {
        if (currentSceneInstance.Scene.IsValid())
        {
            string name = currentSceneInstance.Scene.name;
            if (!string.IsNullOrEmpty(name))
            {
                currentSceneName = name;
                return name;
            }
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid())
        {
            string name = activeScene.name;
            if (!string.IsNullOrEmpty(name))
            {
                currentSceneName = name;
                return name;
            }
        }

        return "UnknownScene";
    }

    private string GetStoryPathForScene(string sceneName)
    {
        try
        {
            string path = GetPathFromConstants(sceneName);
            if (!string.IsNullOrEmpty(path))
            {
                return path;
            }

            return null;
        }
        catch (System.Exception e)
        {
            return null;
        }
    }

    /// <summary>
    /// 从 Constants 类获取路径
    /// </summary>
    private string GetPathFromConstants(string sceneName)
    {
        try
        {
            Type constantsType = Type.GetType("Constants");
            if (constantsType == null)
            {
                return null;
            }

            Type storyPathsType = constantsType.GetNestedType("StoryPaths");
            if (storyPathsType == null)
            {
                return null;
            }

            var method = storyPathsType.GetMethod("GetStoryPathByScene");
            if (method == null)
            {
                return null;
            }

            object result = method.Invoke(null, new object[] { sceneName });

            if (result is string path)
            {
                return path;
            }
            else if (result != null)
            {
                return result.ToString();
            }
            else
            {
                return null;
            }
        }
        catch (System.Exception e)
        {
            return null;
        }
    }

    private void OnSceneDialogEnd()
    {
    }

    /// <summary>
    /// 从 SceneInstance 获取场景名称
    /// </summary>
    private string GetSceneNameFromSceneInstance(SceneInstance sceneInstance)
    {
        if (sceneInstance.Scene.IsValid())
        { 
            return sceneInstance.Scene.name;
        }
        return null;
    }
    
    /// <summary>
    /// 场景加载完成后是否应该保存
    /// </summary>
    private bool ShouldSaveAfterSceneLoad()
    {
        // 继续游戏时不保存（避免循环）
        if (isContinueGame)
        {
            Debug.Log("继续游戏流程，跳过保存");
            return false;
        }
        
        // 如果不启用保存，不保存
        if (!enableSaveOnSceneLoad)
        {
            return false;
        }
        
        // 菜单场景不保存
        if (currentLoadScene == null || currentLoadScene.sceneState == GameState.menu)
        {
            Debug.Log("菜单场景，跳过保存");
            return false;
        }
        
        // 其他情况保存
        return true;
    }
    
    /// <summary>
    /// 场景加载后保存游戏
    /// </summary>
    private IEnumerator SaveAfterSceneLoad()
    {
        // 等待一小段时间，确保场景完全加载
        yield return new WaitForSeconds(saveDelayAfterSceneLoad);
        
        if (SaveManager.Instance == null)
        {
            Debug.LogWarning("SaveManager未找到，无法保存");
            yield break;
        }
        
        string newSceneName = GetCurrentSceneName();
        if (string.IsNullOrEmpty(newSceneName))
        {
            Debug.LogWarning("无法获取新场景名称，跳过保存");
            yield break;
        }
        
        Debug.Log($"新场景加载完成，保存: {newSceneName}");
        
        bool success = SaveManager.Instance.SaveGame(newSceneName);
        
        if (success)
        {
            Debug.Log($"场景保存成功: {newSceneName}");
        }
        else
        {
            Debug.LogWarning($"场景保存失败: {newSceneName}");
        }
    }
    
    /// <summary>
    /// 继续游戏 - 简单直接版本
    /// </summary>
    public void ContinueGame()
    {
        Debug.Log("=== 开始继续游戏 ===");
        
        // 防止递归
        if (isContinueGame)
        {
            Debug.LogWarning("已经在继续游戏流程中，防止递归");
            return;
        }
        
        if (SaveManager.Instance == null)
        {
            Debug.LogWarning("SaveManager未找到");
            NewGame();
            return;
        }
        
        // 设置继续游戏标志
        isContinueGame = true;
        
        try
        {
            // 尝试加载存档（不触发事件）
            if (!SaveManager.Instance.LoadGameWithoutEvent())
            {
                Debug.LogWarning("无法加载存档，开始新游戏");
                NewGame();
                return;
            }
            
            // 获取存档数据
            SaveData saveData = SaveManager.Instance.GetCurrentSaveData();
            if (saveData == null || string.IsNullOrEmpty(saveData.currentSceneName))
            {
                Debug.LogWarning("存档数据无效");
                NewGame();
                return;
            }

            string targetScene = saveData.currentSceneName;
            Debug.Log($"继续游戏到场景: {targetScene}");

            // 禁用自动对话（继续游戏时不播放开场对话）
            autoPlaySceneDialog = false;
            
            // 查找场景
            GameSceneSO targetSceneSO = FindSceneSO(targetScene);

            if (targetSceneSO == null)
            {
                Debug.LogWarning($"未找到场景: {targetScene}");
                
                // 使用默认场景
                if (firstLoadScene != null)
                {
                    targetSceneSO = firstLoadScene;
                    Debug.Log($"使用默认场景: {firstLoadScene.sceneReference.editorAsset.name}");
                }
                else
                {
                    Debug.LogWarning("没有可用的默认场景");
                    NewGame();
                    return;
                }
            }

            // 使用存档中的位置
            Vector3 savedPosition = saveData.playerPosition;
            Debug.Log($"使用保存的位置: {savedPosition}");

            if (character != null && saveData.characterData != null)
            {
                Debug.Log("应用角色数据...");
                
                // 直接调用角色的加载方法
                character.LoadFromSave();
            }
            else
            {
                Debug.LogWarning($"角色数据为空: character={character}, saveData.characterData={saveData?.characterData}");
            }
            // 加载场景
            OnLoadRequestEvent(targetSceneSO, savedPosition, true);
        }
        catch (Exception e)
        {
            Debug.LogError($"继续游戏过程中发生错误: {e.Message}");
            isContinueGame = false;
            NewGame();
        }
    }
    
    /// <summary>
    /// 查找场景SO
    /// </summary>
    private GameSceneSO FindSceneSO(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
            return null;
    
        Debug.Log($"查找场景SO: {sceneName}");
    
        // 检查 firstLoadScene
        if (firstLoadScene != null && CheckSceneName(firstLoadScene, sceneName))
        {
            return firstLoadScene;
        }
    
        // 检查 menuScene
        if (menuScene != null && CheckSceneName(menuScene, sceneName))
        {
            return menuScene;
        }
    
        // 检查所有场景
        if (allScenes != null && allScenes.Count > 0)
        {
            foreach (var sceneSO in allScenes)
            {
                if (sceneSO != null && CheckSceneName(sceneSO, sceneName))
                {
                    Debug.Log($"在 allScenes 中找到场景: {sceneName}");
                    return sceneSO;
                }
            }
        }
        else
        {
            Debug.LogWarning("allScenes 列表为空或未配置");
        }
    
        Debug.LogWarning($"未找到场景SO: {sceneName}");
        return null;
    }

    private bool CheckSceneName(GameSceneSO sceneSO, string targetSceneName)
    {
        if (sceneSO == null || sceneSO.sceneReference == null || sceneSO.sceneReference.editorAsset == null)
        {
            return false;
        }
    
        string sceneAssetName = sceneSO.sceneReference.editorAsset.name;
        return sceneAssetName == targetSceneName;
    }
}