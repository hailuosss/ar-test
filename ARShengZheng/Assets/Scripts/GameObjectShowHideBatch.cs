using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 批量显示 / 隐藏多个 GameObject（SetActive）。
/// 挂在场景中任意物体上，由其它脚本取得本组件后调用。
/// 若本物体上同时有 <see cref="Button"/>，可按下方选项自动绑定点击。
/// </summary>
public sealed class GameObjectShowHideBatch : MonoBehaviour
{
    public enum ListedClickMode
    {
        ShowListed,
        HideListed,
        ShowAndHideListed,
    }

    [Header("同物体上的 Button")]
    [Tooltip("勾选后在本物体的 Button 上自动注册点击（无需再在 Button 的 On Click 里手动拖事件）")]
    [SerializeField] bool hookButtonOnSameObject = true;

    [Tooltip("点击同物体上 Button 时执行哪一种 Listed 操作")]
    [SerializeField] ListedClickMode onButtonClick = ListedClickMode.ShowAndHideListed;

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
        _cachedButton.onClick.AddListener(OnSameObjectButtonClicked);
    }

    void OnDisable()
    {
        if (_cachedButton == null)
            return;
        _cachedButton.onClick.RemoveListener(OnSameObjectButtonClicked);
    }

    void OnSameObjectButtonClicked()
    {
        switch (onButtonClick)
        {
            case ListedClickMode.ShowListed:
                ShowListed();
                break;
            case ListedClickMode.HideListed:
                HideListed();
                break;
            default:
                ShowAndHideListed();
                break;
        }
    }

    [Header("在下方拖入（可在 Inspector / Button 事件中调用下方“Listed”方法）")]
    [Tooltip("设为显示的一组物体")]
    [SerializeField] GameObject[] listToShow;

    [Tooltip("设为隐藏的一组物体")]
    [SerializeField] GameObject[] listToHide;

    /// <summary>将 <see cref="listToShow"/> 中拖入的物体全部显示。</summary>
    public void ShowListed()
    {
        Show(listToShow);
    }

    /// <summary>将 <see cref="listToHide"/> 中拖入的物体全部隐藏。</summary>
    public void HideListed()
    {
        Hide(listToHide);
    }

    /// <summary>先按 <see cref="listToHide"/> 隐藏，再按 <see cref="listToShow"/> 显示。</summary>
    public void ShowAndHideListed()
    {
        ShowAndHide(listToShow, listToHide);
    }

    /// <summary>将指定 N 个物体设为显示；忽略 null 项。</summary>
    public void Show(params GameObject[] targets)
    {
        SetActiveMany(targets, true);
    }

    /// <summary>将指定 N 个物体设为隐藏；忽略 null 项。</summary>
    public void Hide(params GameObject[] targets)
    {
        SetActiveMany(targets, false);
    }

    /// <summary>先隐藏 toHide，再显示 toShow；同一物体若同时出现在两个数组中，最终为显示。</summary>
    public void ShowAndHide(GameObject[] toShow, GameObject[] toHide)
    {
        SetActiveMany(toHide, false);
        SetActiveMany(toShow, true);
    }

    static void SetActiveMany(GameObject[] targets, bool active)
    {
        if (targets == null)
            return;
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null)
                targets[i].SetActive(active);
        }
    }
}
