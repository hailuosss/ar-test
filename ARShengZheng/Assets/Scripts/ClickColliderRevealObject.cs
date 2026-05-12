using UnityEngine;

/// <summary>
/// 挂在带 Collider（如 BoxCollider）的物体上：点击后把目标物体显示出来（SetActive(true)）。
/// 需要主摄像机能看见本物体；目标可先在场景里设为隐藏，或勾选「开始时隐藏」由脚本统一关掉。
/// </summary>
public sealed class ClickColliderRevealObject : MonoBehaviour
{
    [Tooltip("点击后要显示的目标物体")]
    [SerializeField] GameObject targetToShow;

    [Tooltip("进入场景时先把目标设为隐藏（与在 Inspector 里关掉等价）")]
    [SerializeField] bool hideTargetOnAwake;

    [Tooltip("勾选则每次点击在显示 / 隐藏之间切换；不勾选则只负责显示一次")]
    [SerializeField] bool toggleEachClick;

    void Awake()
    {
        if (hideTargetOnAwake && targetToShow != null)
            targetToShow.SetActive(false);
    }

    void OnMouseDown()
    {
        if (targetToShow == null)
        {
            Debug.LogWarning($"{nameof(ClickColliderRevealObject)} on {name}: 未指定 {nameof(targetToShow)}。", this);
            return;
        }

        if (toggleEachClick)
            targetToShow.SetActive(!targetToShow.activeSelf);
        else
            targetToShow.SetActive(true);
    }
}
