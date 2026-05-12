using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 挂在与 <see cref="Button"/> 同一物体上：点击该 Button 时将<strong>本物体</strong>隐藏（SetActive(false)）。
/// 适用于关闭面板、收起带按钮的整个 UI 节点等。
/// </summary>
public sealed class HideSelfOnButtonClick : MonoBehaviour
{
    [Tooltip("勾选后在本物体的 Button 上自动注册点击")]
    [SerializeField] bool hookButtonOnSameObject = true;

    Button _cachedButton;

    void Awake()
    {
        _cachedButton = GetComponent<Button>();
    }

    void OnEnable()
    {
        if (!hookButtonOnSameObject)
            return;
        if (_cachedButton == null)
            _cachedButton = GetComponent<Button>();
        if (_cachedButton == null)
            return;
        _cachedButton.onClick.AddListener(HideSelf);
    }

    void OnDisable()
    {
        if (_cachedButton == null)
            return;
        _cachedButton.onClick.RemoveListener(HideSelf);
    }

    /// <summary>将本脚本所在物体设为隐藏。</summary>
    public void HideSelf()
    {
        gameObject.SetActive(false);
    }
}
