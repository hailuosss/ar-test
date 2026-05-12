using UnityEngine;

/// <summary>
/// 挂在带 Collider 的物体上：点击后在<strong>当前物体 Transform 下</strong>实例化预制体，
/// 经过 <see cref="destroyAfterSeconds"/> 秒后自动销毁（<see cref="Destroy"/>）。
/// 需要主摄像机能看见本物体；本物体需有 Collider。
/// </summary>
public sealed class ClickColliderSpawnTemporary : MonoBehaviour
{
    [Tooltip("实例化在当前物体下方（子层级）")]
    [SerializeField] GameObject prefabToSpawn;

    [Tooltip("生成多少秒后销毁该实例")]
    [SerializeField, Min(0.01f)] float destroyAfterSeconds = 5f;

    [Tooltip("相对于本物体的本地坐标偏移")]
    [SerializeField] Vector3 localSpawnOffset;

    [Tooltip("相对于本物体的本地旋转；不勾选则用预制体默认本地旋转")]
    [SerializeField] bool overrideLocalRotation;

    [SerializeField] Vector3 localSpawnEulerAngles;

    void OnMouseDown()
    {
        if (prefabToSpawn == null)
        {
            Debug.LogWarning($"{nameof(ClickColliderSpawnTemporary)} on {name}: 未指定 {nameof(prefabToSpawn)}。", this);
            return;
        }

        GameObject instance = Instantiate(prefabToSpawn, transform);
        Transform t = instance.transform;
        t.localPosition = localSpawnOffset;
        if (overrideLocalRotation)
            t.localRotation = Quaternion.Euler(localSpawnEulerAngles);

        Destroy(instance, destroyAfterSeconds);
    }
}
