using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;

/// <summary>
/// 主场景 UI 统一管理器（持久化）
/// 极简版宝可梦风格：使用对话框显示战斗日志
/// 修复了提前点击导致日志异常的bug
/// 移除冷却系统，改为魔力消耗系统
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("战斗对话框")]
    [SerializeField] private GameObject battleDialogBox;          // 对话框背景
    [SerializeField] private TextMeshProUGUI dialogText;          // 对话框文本
    [SerializeField] private float typingSpeed = 0.03f;           // 打字速度
    
    [Header("Action Buttons")]
    public Button AttackButton;
    public Button DefendButton;
    public Button SkillButton; // 原有的技能按钮

    [Header("Turn Indicator")]
    public TextMeshProUGUI TurnText;

    [Header("角色状态面板")]
    [SerializeField] private GameObject playerPanel;     // 玩家Panel
    [SerializeField] private GameObject enemyPanel;      // 敌人Panel
    
    [Header("角色UI组件")]
    [SerializeField] private Image playerPortrait;
    [SerializeField] private TextMeshProUGUI playerNameText;
    [SerializeField] private Slider playerHealthSlider;
    [SerializeField] private TextMeshProUGUI playerHealthText;
    
    [SerializeField] private Image enemyPortrait;
    [SerializeField] private TextMeshProUGUI enemyNameText;
    [SerializeField] private Slider enemyHealthSlider;
    [SerializeField] private TextMeshProUGUI enemyHealthText;
    
    [Header("技能UI")]
    [SerializeField] private GameObject skillPanel; // 技能选择面板
    [SerializeField] private Button[] skillSelectionButtons; // 技能选择按钮
    [SerializeField] private TextMeshProUGUI skillDescriptionText; // 技能描述文本
    [SerializeField] private GameObject manaIndicator; // 魔力指示器（替代冷却）

    [Header("魔力UI组件")]
    [SerializeField] private Slider playerManaSlider;    // 玩家魔力条
    [SerializeField] private TextMeshProUGUI playerManaText; // 玩家魔力文本

    // 内部状态
    private bool isTyping = false;
    private bool isWaitingForClick = false;
    private Coroutine typingCoroutine;
    private Queue<string> messageQueue = new Queue<string>();  // 消息队列
    private bool isSkillSelecting = false;

    
    // 新增：用于跟踪当前消息和防止重复点击
    private string currentMessage = "";
    private bool isProcessingClick = false;
    private float lastClickTime = 0f;
    private const float CLICK_COOLDOWN = 0.3f; // 防止连续点击的最小间隔
    
    // 战斗结束相关
    private bool isBattleEnding = false;
    private System.Action onBattleEndCallback;

    // 新增：当前玩家引用，用于更新魔力UI
    private Character currentPlayer;

    // 新增：缓存技能面板状态
    private List<SkillType> currentAvailableSkills = new List<SkillType>();
    

    private void Awake()
    {
        if (Instance != null && Instance != this) 
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this; 
        DontDestroyOnLoad(gameObject);
        
        Debug.Log("UIManager已初始化");
    }

    private void Start()
    {
        // 延迟初始化，确保所有场景加载完成
        StartCoroutine(DelayedInitialize());
    }

    private IEnumerator DelayedInitialize()
    {
        yield return new WaitForSeconds(0.1f);
        
        // 初始化时确保UI组件被找到
        InitializeUIComponents();
        
        // 确保所有UI元素初始化为正确的状态
        if (battleDialogBox != null && battleDialogBox.activeSelf)
        {
            battleDialogBox.SetActive(false);
        }
        
        if (skillPanel != null && skillPanel.activeSelf)
        {
            skillPanel.SetActive(false);
        }
        
        Debug.Log("UIManager延迟初始化完成");
    }

    private void Update()
    {
        // 检测鼠标左键点击，添加冷却时间防止连续点击
        if (Input.GetMouseButtonDown(0) && isWaitingForClick && !isProcessingClick)
        {
            float currentTime = Time.time;
            if (currentTime - lastClickTime > CLICK_COOLDOWN)
            {
                lastClickTime = currentTime;
                OnDialogClicked();
            }
        }
    }

    /// <summary>
    /// 初始化UI组件
    /// </summary>
    private void InitializeUIComponents()
    {
        Debug.Log("开始初始化UI组件");
        
        // 如果组件引用为空，尝试查找
        if (TurnText == null)
        {
            TurnText = GameObject.Find("TurnText")?.GetComponent<TextMeshProUGUI>();
        }
        
        // 查找对话框组件
        if (battleDialogBox == null)
        {
            battleDialogBox = GameObject.Find("BattleDialogBox");
        }
        
        if (dialogText == null && battleDialogBox != null)
        {
            dialogText = battleDialogBox.transform.Find("DialogText")?.GetComponent<TextMeshProUGUI>();
        }
        
        if (AttackButton == null)
        {
            GameObject attackBtn = GameObject.Find("AttackButton");
            if (attackBtn != null) AttackButton = attackBtn.GetComponent<Button>();
        }
        
        if (DefendButton == null)
        {
            GameObject defendBtn = GameObject.Find("DefendButton");
            if (defendBtn != null) DefendButton = defendBtn.GetComponent<Button>();
        }
        
        if (SkillButton == null)
        {
            GameObject skillBtn = GameObject.Find("SkillButton");
            if (skillBtn != null) SkillButton = skillBtn.GetComponent<Button>();
        }
        
        // 初始化角色面板
        InitializeCharacterPanels();
        
        // 初始化魔力UI组件
        InitializeManaUI();
        
        // 初始化技能面板
        InitializeSkillPanel();
        
        Debug.Log("UI组件初始化完成");
    }

    /// <summary>
    /// 初始化角色面板
    /// </summary>
    private void InitializeCharacterPanels()
    {
        Debug.Log("初始化角色面板");
        
        // 查找玩家面板
        if (playerPanel == null)
        {
            playerPanel = GameObject.Find("PlayerPanel");
        }
        
        // 查找敌人面板
        if (enemyPanel == null)
        {
            enemyPanel = GameObject.Find("EnemyPanel");
        }
        
        if (playerPanel != null)
        {
            Debug.Log($"找到玩家面板: {playerPanel.name}");
            
            // 查找所有子组件
            Image[] images = playerPanel.GetComponentsInChildren<Image>(true);
            TextMeshProUGUI[] texts = playerPanel.GetComponentsInChildren<TextMeshProUGUI>(true);
            
            foreach (var img in images)
            {
                if (img.name == "Portrait" || img.name.Contains("Portrait"))
                {
                    playerPortrait = img;
                    Debug.Log($"找到玩家肖像: {img.name}");
                }
            }
            
            foreach (var text in texts)
            {
                if (text.name == "NameText" || text.name.Contains("Name"))
                {
                    playerNameText = text;
                    Debug.Log($"找到玩家名称文本: {text.name}");
                }
                else if (text.name == "HealthText" || text.name.Contains("HP"))
                {
                    playerHealthText = text;
                    Debug.Log($"找到玩家生命文本: {text.name}");
                }
            }
            
            // 查找Slider组件
            Slider healthSlider = playerPanel.GetComponentInChildren<Slider>();
            if (healthSlider != null)
            {
                playerHealthSlider = healthSlider;
                Debug.Log($"找到玩家生命条: {healthSlider.name}");
            }
        }
        else
        {
            Debug.LogWarning("未找到玩家面板");
        }
        
        if (enemyPanel != null)
        {
            Debug.Log($"找到敌人面板: {enemyPanel.name}");
            
            // 查找所有子组件
            Image[] images = enemyPanel.GetComponentsInChildren<Image>(true);
            TextMeshProUGUI[] texts = enemyPanel.GetComponentsInChildren<TextMeshProUGUI>(true);
            
            foreach (var img in images)
            {
                if (img.name == "Portrait" || img.name.Contains("Portrait"))
                {
                    enemyPortrait = img;
                    Debug.Log($"找到敌人肖像: {img.name}");
                }
            }
            
            foreach (var text in texts)
            {
                if (text.name == "NameText" || text.name.Contains("Name"))
                {
                    enemyNameText = text;
                    Debug.Log($"找到敌人名称文本: {text.name}");
                }
                else if (text.name == "HealthText" || text.name.Contains("HP"))
                {
                    enemyHealthText = text;
                    Debug.Log($"找到敌人生命文本: {text.name}");
                }
            }
            
            // 查找Slider组件
            Slider healthSlider = enemyPanel.GetComponentInChildren<Slider>();
            if (healthSlider != null)
            {
                enemyHealthSlider = healthSlider;
                Debug.Log($"找到敌人生命条: {healthSlider.name}");
            }
        }
        else
        {
            Debug.LogWarning("未找到敌人面板");
        }
    }
    
    /// <summary>
    /// 初始化魔力UI组件
    /// </summary>
    private void InitializeManaUI()
    {
        Debug.Log("初始化魔力UI组件");
        
        // 如果魔力条未找到，尝试在场景中查找
        if (playerManaSlider == null)
        {
            // 查找所有Slider
            Slider[] sliders = FindObjectsOfType<Slider>(true);
            foreach (var slider in sliders)
            {
                if (slider.name == "ManaBar" || slider.name.Contains("Mana") || slider.name.Contains("MP"))
                {
                    playerManaSlider = slider;
                    Debug.Log($"找到魔力条: {slider.name}");
                    break;
                }
            }
        }
        
        // 如果魔力文本未找到，尝试在场景中查找
        if (playerManaText == null)
        {
            // 查找所有TextMeshProUGUI
            TextMeshProUGUI[] texts = FindObjectsOfType<TextMeshProUGUI>(true);
            foreach (var text in texts)
            {
                if (text.name == "ManaText" || text.name.Contains("Mana") || text.name.Contains("MP"))
                {
                    playerManaText = text;
                    Debug.Log($"找到魔力文本: {text.name}");
                    break;
                }
            }
        }
        
        // 如果仍然没有找到魔力文本，尝试从魔力条的子对象中查找
        if (playerManaSlider != null && playerManaText == null)
        {
            TextMeshProUGUI[] texts = playerManaSlider.GetComponentsInChildren<TextMeshProUGUI>(true);
            if (texts.Length > 0)
            {
                playerManaText = texts[0];
                Debug.Log($"从魔力条子对象中找到魔力文本: {playerManaText.name}");
            }
        }
        
        // 如果还是没有找到，创建一个临时的魔力文本
        if (playerManaSlider != null && playerManaText == null)
        {
            Debug.LogWarning("未找到魔力文本，创建临时文本");
            
            // 创建一个新的TextMeshProUGUI作为临时魔力文本
            GameObject tempTextObj = new GameObject("TempManaText");
            tempTextObj.transform.SetParent(playerManaSlider.transform);
            tempTextObj.transform.localPosition = Vector3.zero;
            tempTextObj.transform.localScale = Vector3.one;
            
            playerManaText = tempTextObj.AddComponent<TextMeshProUGUI>();
            playerManaText.text = "0/0";
            playerManaText.fontSize = 14;
            playerManaText.alignment = TextAlignmentOptions.Center;
            
            Debug.Log("已创建临时魔力文本");
        }
    }
    
    /// <summary>
    /// 初始化技能面板
    /// </summary>
    private void InitializeSkillPanel()
    {
        Debug.Log("初始化技能面板");
        
        if (skillPanel == null)
        {
            skillPanel = GameObject.Find("SkillPanel");
            if (skillPanel != null)
            {
                Debug.Log($"找到技能面板: {skillPanel.name}");
            }
        }
        
        if (skillPanel != null && skillDescriptionText == null)
        {
            // 查找技能描述文本
            TextMeshProUGUI[] texts = skillPanel.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var text in texts)
            {
                if (text.name == "SkillDescription" || text.name.Contains("Description"))
                {
                    skillDescriptionText = text;
                    Debug.Log($"找到技能描述文本: {text.name}");
                    break;
                }
            }
        }
        
        if (skillPanel != null && (skillSelectionButtons == null || skillSelectionButtons.Length == 0))
        {
            // 查找技能选择按钮
            List<Button> buttons = new List<Button>();
            Button[] allButtons = skillPanel.GetComponentsInChildren<Button>(true);
            
            foreach (var button in allButtons)
            {
                if (button.name.Contains("Skill") || button.name.Contains("技能"))
                {
                    buttons.Add(button);
                    Debug.Log($"找到技能按钮: {button.name}");
                }
            }
            
            skillSelectionButtons = buttons.ToArray();
            Debug.Log($"找到 {skillSelectionButtons.Length} 个技能按钮");
        }
    }

    /// <summary>
    /// 显示对话框文字（宝可梦风格逐字显示）
    /// </summary>
    public void Log(string message)
    {
        // 将消息加入队列
        messageQueue.Enqueue(message);
        
        // 如果当前没有在打字，开始显示下一条消息
        if (!isTyping && !isWaitingForClick)
        {
            ShowNextMessage();
        }
    }

    /// <summary>
    /// 显示下一条消息
    /// </summary>
    private void ShowNextMessage()
    {
        if (messageQueue.Count == 0)
        {
            // 队列为空，检查是否需要执行战斗结束回调
            if (isBattleEnding && onBattleEndCallback != null)
            {
                onBattleEndCallback.Invoke();
                isBattleEnding = false;
                onBattleEndCallback = null;
            }
            
            return;
        }
        
        string message = messageQueue.Dequeue();
        
        // 开始打字效果
        typingCoroutine = StartCoroutine(TypeTextCoroutine(message));
    }

    /// <summary>
    /// 打字效果协程
    /// </summary>
    private IEnumerator TypeTextCoroutine(string message)
    {
        isTyping = true;
        isWaitingForClick = false;
        currentMessage = message; // 记录当前消息
        
        // 确保对话框激活
        if (battleDialogBox != null && !battleDialogBox.activeSelf)
        {
            battleDialogBox.SetActive(true);
        }
        
        // 清空文本
        if (dialogText != null)
        {
            dialogText.text = "";
        }
        else
        {
            Debug.LogWarning("对话框文本为空");
        }
        
        // 逐字显示
        for (int i = 0; i < message.Length; i++)
        {
            if (dialogText != null)
            {
                dialogText.text += message[i];
            }
            
            yield return new WaitForSeconds(typingSpeed);
        }
        
        isTyping = false;
        currentMessage = ""; // 清空当前消息
        
        // 打字完成，等待点击
        isWaitingForClick = true;
    }

    /// <summary>
    /// 点击对话框继续
    /// </summary>
    public void OnDialogClicked()
    {
        // 防止重复处理点击
        if (isProcessingClick) return;
        
        isProcessingClick = true;
        
        try
        {
            // 如果正在打字，立即完成当前消息
            if (isTyping && typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                isTyping = false;
                
                // 立即显示完整消息
                if (dialogText != null && !string.IsNullOrEmpty(currentMessage))
                {
                    dialogText.text = currentMessage;
                }
                
                currentMessage = ""; // 清空当前消息
                
                // 设置为等待点击状态
                isWaitingForClick = true;
            }
            else if (isWaitingForClick)
            {
                isWaitingForClick = false;
                
                // 显示下一条消息
                ShowNextMessage();
            }
        }
        finally
        {
            isProcessingClick = false;
        }
    }

    /// <summary>
    /// 立即显示消息（跳过打字效果）
    /// </summary>
    public void LogImmediate(string message)
    {
        // 清空队列中的当前显示
        if (isTyping && typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            isTyping = false;
            currentMessage = "";
        }
        
        isWaitingForClick = false;
        
        if (dialogText != null)
        {
            dialogText.text = message;
        }
        
        // 等待点击继续
        isWaitingForClick = true;
    }

    /// <summary>
    /// 显示战斗结果
    /// </summary>
    public void ShowBattleResult(bool playerWin, System.Action onComplete = null)
    {
        string result = playerWin ? "胜利！" : "失败……";
        Log($"战斗结束：{result}");
        
        // 注册完成回调
        if (onComplete != null)
        {
            onBattleEndCallback = onComplete;
            isBattleEnding = true;
        }
    }

    /// <summary>
    /// 清空对话框
    /// </summary>
    public void ClearDialog()
    {
        if (dialogText != null)
        {
            dialogText.text = "";
        }
        
        // 清空消息队列
        messageQueue.Clear();
        
        // 停止协程
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            isTyping = false;
        }
        
        // 重置所有状态
        isWaitingForClick = false;
        isBattleEnding = false;
        currentMessage = "";
        isProcessingClick = false;
    }

    public void EnableBattlePanel(bool enable)
    {
        Debug.Log($"启用战斗面板: {enable}");
        
        if (AttackButton != null) 
        {
            AttackButton.gameObject.SetActive(enable);
            Debug.Log($"攻击按钮: {AttackButton.gameObject.activeSelf}");
        }
        
        if (DefendButton != null) 
        {
            DefendButton.gameObject.SetActive(enable);
            Debug.Log($"防御按钮: {DefendButton.gameObject.activeSelf}");
        }
        
        if (SkillButton != null) 
        {
            SkillButton.gameObject.SetActive(enable);
            Debug.Log($"技能按钮: {SkillButton.gameObject.activeSelf}");
        }
        
        if (TurnText != null) 
        {
            TurnText.gameObject.SetActive(enable);
            Debug.Log($"回合文本: {TurnText.gameObject.activeSelf}");
        }
        
        // 控制角色面板
        if (playerPanel != null) 
        {
            playerPanel.SetActive(enable);
            Debug.Log($"玩家面板: {playerPanel.activeSelf}");
        }
        
        if (enemyPanel != null) 
        {
            enemyPanel.SetActive(enable);
            Debug.Log($"敌人面板: {enemyPanel.activeSelf}");
        }
        
        // 控制对话框
        if (battleDialogBox != null) 
        {
            battleDialogBox.SetActive(enable);
            Debug.Log($"对话框: {battleDialogBox.activeSelf}");
        }
        
        if (skillPanel != null) 
        {
            skillPanel.SetActive(false);
            Debug.Log($"技能面板: {skillPanel.activeSelf}");
        }
        
        // 控制魔力UI
        if (playerManaSlider != null) 
        {
            playerManaSlider.gameObject.SetActive(enable);
            Debug.Log($"魔力条: {playerManaSlider.gameObject.activeSelf}");
        }
        
        if (playerManaText != null) 
        {
            playerManaText.gameObject.SetActive(enable);
            Debug.Log($"魔力文本: {playerManaText.gameObject.activeSelf}");
        }
        
        // 如果启用，清空对话框
        if (enable)
        {
            ClearDialog();
            // 显示初始消息
            Log("战斗开始！");
        }
    }

    public void UpdateTurnIndicator(Character current)
    {
        if (TurnText != null && current != null) 
        {
            TurnText.text = $"{current.name} 的回合";
            Debug.Log($"更新回合指示器: {TurnText.text}");
        }
        
        // 更新当前玩家引用
        currentPlayer = current;
        
        // 更新魔力UI
        if (currentPlayer != null)
        {
            UpdateManaUI(currentPlayer);
        }
    }

    public void UpdatePlayerPanel(Character character)
    {
        if (character == null) 
        {
            Debug.LogWarning("UpdatePlayerPanel: 角色为空");
            return;
        }
        
        Debug.Log($"更新玩家面板: {character.name}");
        
        // 更新名称
        if (playerNameText != null)
        {
            playerNameText.text = character.name;
            Debug.Log($"玩家名称: {playerNameText.text}");
        }
        
        // 更新生命条
        if (playerHealthSlider != null) 
        {
            playerHealthSlider.maxValue = character.MaxHealth;
            playerHealthSlider.value = character.CurrentHealth;
            Debug.Log($"玩家生命: {character.CurrentHealth}/{character.MaxHealth}");
        }
        
        // 更新生命文本
        if (playerHealthText != null) 
        {
            playerHealthText.text = $"{character.CurrentHealth}/{character.MaxHealth}";
        }
            
        // 更新魔力UI
        UpdateManaUI(character);
        
        // 更新肖像
        if (playerPortrait != null && character.PortraitImage != null)
        {
            playerPortrait.sprite = character.PortraitImage.sprite;
        }
    }
    
    /// <summary>
    /// 更新魔力UI
    /// </summary>
    public void UpdateManaUI(Character character)
    {
        if (character == null) 
        {
            Debug.LogWarning("UpdateManaUI: 角色为空");
            return;
        }
        
        Debug.Log($"更新魔力UI: {character.name} - 当前魔力: {character.CurrentMana}, 最大魔力: {character.MaxMana}");
        
        // 更新魔力条
        if (playerManaSlider != null)
        {
            try
            {
                // 获取角色的魔力属性
                int maxMana = character.MaxMana;
                int currentMana = character.CurrentMana;
                
                playerManaSlider.maxValue = maxMana;
                playerManaSlider.value = currentMana;
                
                // 确保魔力条激活
                if (!playerManaSlider.gameObject.activeSelf)
                {
                    playerManaSlider.gameObject.SetActive(true);
                }
                
                Debug.Log($"魔力条更新: {currentMana}/{maxMana}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"更新魔力条时出错: {e.Message}");
            }
        }
        else
        {
            Debug.LogWarning("playerManaSlider为空");
        }
        
        // 更新魔力文本
        if (playerManaText != null)
        {
            try
            {
                int maxMana = character.MaxMana;
                int currentMana = character.CurrentMana;
                
                playerManaText.text = $"{currentMana}/{maxMana}";
                
                // 确保文本激活
                if (!playerManaText.gameObject.activeSelf)
                {
                    playerManaText.gameObject.SetActive(true);
                }
                
                Debug.Log($"魔力文本更新: {playerManaText.text}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"更新魔力文本时出错: {e.Message}");
            }
        }
        else
        {
            Debug.LogWarning("playerManaText为空，无法显示魔力数值");
        }
    }
    
    public void UpdateEnemyPanel(Character character)
    {
        if (character == null) return;
        
        Debug.Log($"更新敌人面板: {character.name}");
        
        if (enemyNameText != null) 
        {
            enemyNameText.text = character.name;
        }
        
        if (enemyHealthSlider != null) 
        {
            enemyHealthSlider.maxValue = character.MaxHealth;
            enemyHealthSlider.value = character.CurrentHealth;
        }
        
        if (enemyHealthText != null) 
        {
            enemyHealthText.text = $"{character.CurrentHealth}/{character.MaxHealth}";
        }
        
        // 更新肖像
        if (enemyPortrait != null && character.PortraitImage != null)
        {
            enemyPortrait.sprite = character.PortraitImage.sprite;
        }
    }
    
    public GameObject GetPlayerPanel()
    {
        return playerPanel;
    }
    
    public GameObject GetEnemyPanel()
    {
        return enemyPanel;
    }
    
    public void ShowSkillSelection(List<SkillType> availableSkills)
    {
        if (skillPanel == null)
        {
            Debug.LogWarning("技能面板未设置");
            return;
        }
    
        // 检查是否已经在选择技能
        if (isSkillSelecting)
        {
            Debug.LogWarning("正在选择技能中，请等待...");
            return;
        }
    
        Debug.Log($"显示技能选择面板，可用技能数: {availableSkills.Count}");
    
        // 重置技能选择状态
        isSkillSelecting = false;
    
        // 缓存可用技能
        currentAvailableSkills = availableSkills;
    
        // 显示面板
        skillPanel.SetActive(true);
    
        // 确保技能描述文本激活
        if (skillDescriptionText != null)
        {
            skillDescriptionText.gameObject.SetActive(true);
        }
    
        // 初始化技能按钮
        InitializeSkillSelectionButtons(availableSkills);
    
        // 显示默认技能描述
        if (skillDescriptionText != null && availableSkills.Count > 0)
        {
            // 获取当前玩家角色
            Character currentPlayer = BattleManager.Instance?.GetCurrentPlayer();
            if (currentPlayer != null)
            {
                string description = SkillSystem.GetSkillDescription(availableSkills[0], currentPlayer);
                skillDescriptionText.text = description;
            }
            else
            {
                string description = SkillSystem.GetSkillDescription(availableSkills[0]);
                skillDescriptionText.text = description;
            }
        }
    
        Debug.Log("技能选择面板已显示");
    }
    
    /// <summary>
    /// 查找技能描述文本组件
    /// </summary>
    private void FindSkillDescriptionText()
    {
        if (skillPanel == null) return;
    
        // 在技能面板下查找所有TextMeshProUGUI组件
        TextMeshProUGUI[] texts = skillPanel.GetComponentsInChildren<TextMeshProUGUI>(true);
        Debug.Log($"在技能面板下找到 {texts.Length} 个文本组件");
    
        foreach (var text in texts)
        {
            Debug.Log($"找到文本组件: {text.name}");
            if (text.name == "SkillDescription" || text.name.Contains("Description") || 
                text.name.Contains("Desc") || text.name.Contains("技能描述"))
            {
                skillDescriptionText = text;
                Debug.Log($"找到技能描述文本: {text.name}");
                break;
            }
        }
    
        // 如果没有找到特定的技能描述文本，使用第一个找到的文本
        if (skillDescriptionText == null && texts.Length > 0)
        {
            skillDescriptionText = texts[0];
            Debug.Log($"使用第一个找到的文本作为技能描述: {skillDescriptionText.name}");
        }
    }

    public void HideSkillSelection()
    {
        if (skillPanel != null)
        {
            skillPanel.SetActive(false);
            Debug.Log("隐藏技能选择面板");
        
            // 重置技能描述文本
            if (skillDescriptionText != null)
            {
                skillDescriptionText.text = "";
            }
        
            // 清空当前可用技能列表
            currentAvailableSkills.Clear();
        
            // 确保所有按钮事件被清理
            if (skillSelectionButtons != null)
            {
                foreach (var button in skillSelectionButtons)
                {
                    if (button != null && button.gameObject.activeSelf)
                    {
                        // 移除所有点击事件监听器
                        button.onClick.RemoveAllListeners();
                    
                        // 禁用按钮，防止点击
                        button.interactable = false;
                    
                        // 移除EventTrigger组件
                        EventTrigger trigger = button.GetComponent<EventTrigger>();
                        if (trigger != null)
                        {
                            Destroy(trigger);
                        }
                    
                        // 隐藏按钮
                        button.gameObject.SetActive(false);
                    }
                }
            }
        
            // 重置技能选择状态
            isSkillSelecting = false;
        }
    }
    
  private void InitializeSkillSelectionButtons(List<SkillType> availableSkills)
{
    if (skillSelectionButtons == null) 
    {
        Debug.LogWarning("技能选择按钮数组为空");
        return;
    }
    
    Debug.Log($"初始化技能按钮，按钮数量: {skillSelectionButtons.Length}，可用技能数: {availableSkills.Count}");
    
    // 隐藏所有按钮
    foreach (var button in skillSelectionButtons)
    {
        if (button != null)
        {
            button.gameObject.SetActive(false);
        }
    }
    
    // 获取当前玩家角色
    Character currentPlayer = BattleManager.Instance?.GetCurrentPlayer();
    
    // 设置可用技能的按钮
    for (int i = 0; i < Mathf.Min(availableSkills.Count, skillSelectionButtons.Length); i++)
    {
        SkillType skill = availableSkills[i];
        Button button = skillSelectionButtons[i];
        
        if (button == null)
        {
            Debug.LogWarning($"技能按钮{i}为空");
            continue;
        }
        
        // 激活按钮
        button.gameObject.SetActive(true);
        
        // 设置按钮交互状态为可用
        button.interactable = true;
        
        // 查找或创建按钮文本
        Text buttonText = button.GetComponentInChildren<Text>();
        
        // 设置按钮文本
        if (buttonText != null)
        {
            string skillName = SkillSystem.GetSkillName(skill);
            if (currentPlayer != null)
            {
                int manaCost = AttributeCheck.CalculateManaCost(currentPlayer, skill);
                buttonText.text = $"{skillName} ({manaCost}MP)";
                
                // 检查魔力是否足够
                bool hasEnoughMana = AttributeCheck.HasEnoughMana(currentPlayer, skill);
                
                // 设置按钮交互状态（魔力不足时禁用）
                button.interactable = hasEnoughMana;
                
                // 魔力不足时变灰
                if (!hasEnoughMana)
                {
                    buttonText.color = Color.gray;
                }
                else
                {
                    buttonText.color = Color.black;
                }
                
                Debug.Log($"技能按钮{i}: {buttonText.text} (魔力足够: {hasEnoughMana})");
            }
            else
            {
                buttonText.text = skillName;
                buttonText.color = Color.black;
                Debug.Log($"技能按钮{i}: {buttonText.text}");
            }
        }
        
        // 移除旧的监听器（重要！）
        button.onClick.RemoveAllListeners();
        
        // 添加新的监听器（只绑定一次）
        button.onClick.AddListener(() => 
        {
            Debug.Log($"技能按钮点击: {SkillSystem.GetSkillName(skill)}");
            OnSkillSelected(skill);
        });
        
        // 添加鼠标悬停事件
        AddSkillButtonHoverEvents(button, skill);
    }
}

/// <summary>
/// 添加技能按钮悬停事件
/// </summary>
private void AddSkillButtonHoverEvents(Button button, SkillType skill)
{
    if (button == null)
    {
        Debug.LogWarning("按钮为空，无法添加悬停事件");
        return;
    }
    
    // 移除旧的EventTrigger组件（避免重复）
    EventTrigger oldTrigger = button.gameObject.GetComponent<EventTrigger>();
    if (oldTrigger != null)
    {
        Destroy(oldTrigger);
    }
    
    // 添加新的EventTrigger组件
    EventTrigger trigger = button.gameObject.AddComponent<EventTrigger>();
    
    // 创建鼠标进入事件
    EventTrigger.Entry entryEnter = new EventTrigger.Entry();
    entryEnter.eventID = EventTriggerType.PointerEnter;
    entryEnter.callback.AddListener((data) => 
    {
        Debug.Log($"鼠标进入按钮: {button.name}");
        OnSkillButtonHoverEnter(skill);
    });
    trigger.triggers.Add(entryEnter);
    
    // 创建鼠标离开事件
    EventTrigger.Entry entryExit = new EventTrigger.Entry();
    entryExit.eventID = EventTriggerType.PointerExit;
    entryExit.callback.AddListener((data) => 
    {
        Debug.Log($"鼠标离开按钮: {button.name}");
        OnSkillButtonHoverExit();
    });
    trigger.triggers.Add(entryExit);
    
    // 创建鼠标点击事件
    EventTrigger.Entry entryClick = new EventTrigger.Entry();
    entryClick.eventID = EventTriggerType.PointerClick;
    entryClick.callback.AddListener((data) => 
    {
        Debug.Log($"鼠标点击按钮: {button.name}");
        OnSkillSelected(skill);
    });
    trigger.triggers.Add(entryClick);
    
    Debug.Log($"为技能按钮添加悬停事件: {SkillSystem.GetSkillName(skill)}");
}

/// <summary>
/// 技能按钮悬停进入
/// </summary>
private void OnSkillButtonHoverEnter(SkillType skill)
{
    Debug.Log($"鼠标悬停在技能按钮上: {SkillSystem.GetSkillName(skill)}");
    
    if (skillDescriptionText != null)
    {
        // 确保技能描述文本组件可用
        if (!skillDescriptionText.gameObject.activeSelf)
        {
            skillDescriptionText.gameObject.SetActive(true);
        }
        
        // 获取当前玩家角色
        Character currentPlayer = BattleManager.Instance?.GetCurrentPlayer();
        if (currentPlayer != null)
        {
            string description = SkillSystem.GetSkillDescription(skill, currentPlayer);
            skillDescriptionText.text = description;
            Debug.Log($"显示技能描述: {description}");
        }
        else
        {
            string description = SkillSystem.GetSkillDescription(skill);
            skillDescriptionText.text = description;
        }
    }
    else
    {
        Debug.LogWarning("技能描述文本为空，无法显示悬停描述");
    }
}

/// <summary>
/// 技能按钮悬停离开
/// </summary>
private void OnSkillButtonHoverExit()
{
    Debug.Log("鼠标离开技能按钮");

    if (skillDescriptionText != null)
    {
        // 显示默认提示
        skillDescriptionText.text = "鼠标悬停在技能按钮上查看详细信息";
        Debug.Log("已恢复默认技能描述");
    }
}



/// <summary>
/// 技能被选择
/// </summary>
private void OnSkillSelected(SkillType skill)
{
    Debug.Log($"玩家选择了技能: {SkillSystem.GetSkillName(skill)}");
    
    // 防止重复点击
    if (isSkillSelecting)
    {
        Debug.LogWarning("技能正在选择中，请勿重复点击");
        return;
    }
    
    // 标记为正在选择技能
    isSkillSelecting = true;
    
    try
    {
        // 立即隐藏技能面板
        HideSkillSelection();
        
        // 通知BattleManager
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.ProcessPlayerSkill(skill);
        }
        else
        {
            Debug.LogError("BattleManager.Instance为空");
        }
    }
    finally
    {
        // 延迟重置选择状态，确保不会重复触发
        StartCoroutine(ResetSkillSelectionState());
    }
}

    /// <summary>
    /// 显示技能解锁提示
    /// </summary>
    public void ShowSkillUnlockNotification(string skillName)
    {
        Log($"🎉 学会了新技能: {skillName}！");
    }
    
    /// <summary>
    /// 显示魔力恢复提示
    /// </summary>
    public void ShowManaRestoreNotification(string characterName, int restoreAmount, int currentMana)
    {
        Log($"{characterName} 恢复了 {restoreAmount} 点魔力，当前魔力: {currentMana}");
    }
    
    /// <summary>
    /// 设置当前玩家（用于更新魔力UI）
    /// </summary>
    public void SetCurrentPlayer(Character player)
    {
        currentPlayer = player;
        if (player != null)
        {
            UpdateManaUI(player);
        }
    }
    
    /// <summary>
    /// 获取技能面板状态
    /// </summary>
    public bool IsSkillPanelActive()
    {
        return skillPanel != null && skillPanel.activeSelf;
    }
   
    /// <summary>
    /// 重置技能选择状态
    /// </summary>
    private IEnumerator ResetSkillSelectionState()
    {
        // 等待一帧，确保技能已经被处理
        yield return null;
        isSkillSelecting = false;
        Debug.Log("技能选择状态已重置");
    }
    
    /// <summary>
    /// 强制关闭技能面板
    /// </summary>
    public void ForceCloseSkillPanel()
    {
        if (skillPanel != null && skillPanel.activeSelf)
        {
            HideSkillSelection();
            Debug.Log("强制关闭技能面板");
        }
    }
}