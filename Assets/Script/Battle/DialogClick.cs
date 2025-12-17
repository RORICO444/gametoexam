using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 极简对话框点击处理
/// </summary>
public class SimpleDialogClick : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("是否启用点击继续")]
    public bool enableClick = true;
    
    /// <summary>
    /// 处理指针点击事件
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!enableClick) return;
        
        // 通知UIManager继续
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnDialogClicked();
        }
    }
    
    /// <summary>
    /// 启用/禁用点击功能
    /// </summary>
    public void SetClickEnabled(bool enabled)
    {
        enableClick = enabled;
    }
}