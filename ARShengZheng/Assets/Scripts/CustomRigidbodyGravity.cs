using UnityEngine;

/// <summary>
/// 挂在带 <see cref="Rigidbody"/> 或 <see cref="Rigidbody2D"/> 的本物体上：
/// 关闭引擎默认重力后，每帧按 <see cref="gravityAcceleration"/>（加速度，单位 m/s²）施加自定义「重力」。
/// 仅 <see cref="Rigidbody2D"/> 时使用 XY 分量，Z 分量忽略。
/// </summary>
public sealed class CustomRigidbodyGravity : MonoBehaviour
{
    [Tooltip("加速度向量（方向 + 大小），单位 m/s²。例：(0,-9.81,0) 接近默认重力。")]
    [SerializeField] Vector3 gravityAcceleration = new Vector3(0f, -9.81f, 0f);

    Rigidbody _rb;
    Rigidbody2D _rb2d;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb2d = GetComponent<Rigidbody2D>();

        if (_rb != null && _rb2d != null)
            Debug.LogWarning($"{nameof(CustomRigidbodyGravity)} on {name}: 同时存在 Rigidbody 与 Rigidbody2D，将只使用 Rigidbody（3D）。", this);

        if (_rb != null)
            _rb.useGravity = false;

        if (_rb2d != null)
            _rb2d.gravityScale = 0f;

        if (_rb == null && _rb2d == null)
            Debug.LogWarning($"{nameof(CustomRigidbodyGravity)} on {name}: 未找到 Rigidbody / Rigidbody2D，本脚本无效。", this);
    }

    void FixedUpdate()
    {
        if (_rb != null)
        {
            _rb.AddForce(gravityAcceleration, ForceMode.Acceleration);
            return;
        }

        if (_rb2d != null)
        {
            Vector2 g = new Vector2(gravityAcceleration.x, gravityAcceleration.y);
            _rb2d.AddForce(g * _rb2d.mass, ForceMode2D.Force);
        }
    }

    /// <summary>运行时修改重力加速度（世界空间向量，含大小）。</summary>
    public void SetGravityAcceleration(Vector3 acceleration)
    {
        gravityAcceleration = acceleration;
    }
}
