using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 挂在带 Collider（如 BoxCollider）的物体上：鼠标左键点击后，按 Hierarchy 路径显示场景中已有物体。
/// 路径从场景根的一级物体名写起，用 <c>/</c> 分隔，示例：<c>Canvas/面板/按钮</c>。
/// </summary>
public sealed class ClickColliderSpawnPrefab : MonoBehaviour
{
    [Tooltip("场景 Hierarchy 路径，从根物体名开始，多级用 / 分隔")]
    [SerializeField] string targetHierarchyPath;

    [Tooltip("若父级曾被 SetActive(false)，需逐级打开父物体后才能看到目标")]
    [SerializeField] bool activateParentChain = true;

    void OnMouseDown()
    {
        GameObject target = FindByHierarchyPath(targetHierarchyPath);
        if (target == null)
        {
            Debug.LogWarning(
                $"{nameof(ClickColliderSpawnPrefab)} on {name}: 未找到路径 「{targetHierarchyPath}」。请检查是否与 Hierarchy 完全一致（大小写敏感）。",
                this);
            return;
        }

        if (activateParentChain)
            SetActiveSelfAndAncestors(target);
        else
            target.SetActive(true);
    }

    /// <summary>从当前激活场景中，按 「根名/子名/...」 查找物体（包含未激活节点）。</summary>
    static GameObject FindByHierarchyPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        string[] parts = path.Split(new[] { '/' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return null;

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
            return null;

        GameObject root = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.name == parts[0])
            {
                root = go;
                break;
            }
        }

        if (root == null)
            return null;

        if (parts.Length == 1)
            return root;

        Transform t = root.transform;
        for (int i = 1; i < parts.Length; i++)
        {
            Transform child = FindChildByNameIncludingInactive(t, parts[i]);
            if (child == null)
                return null;
            t = child;
        }

        return t.gameObject;
    }

    static Transform FindChildByNameIncludingInactive(Transform parent, string childName)
    {
        foreach (Transform c in parent)
        {
            if (c.name == childName)
                return c;
        }

        return null;
    }

    static void SetActiveSelfAndAncestors(GameObject leaf)
    {
        var chain = new List<Transform>();
        for (Transform t = leaf.transform; t != null; t = t.parent)
            chain.Add(t);
        chain.Reverse();
        for (int i = 0; i < chain.Count; i++)
        {
            if (!chain[i].gameObject.activeSelf)
                chain[i].gameObject.SetActive(true);
        }
    }
}
