using UnityEngine;

public class ProtectedUIManager : MonoBehaviour
{
    public GameObject[] protectedUIElements;
    
    void Awake()
    {
        // 确保这些UI元素不会被意外销毁
        foreach (var uiElement in protectedUIElements)
        {
            if (uiElement != null)
            {
                DontDestroyOnLoad(uiElement);
            }
        }
    }
    
    void Start()
    {
        // 确保UI元素是激活的
        foreach (var uiElement in protectedUIElements)
        {
            if (uiElement != null && !uiElement.activeSelf)
            {
                uiElement.SetActive(true);
                Debug.Log($"重新激活UI元素: {uiElement.name}");
            }
        }
    }
}