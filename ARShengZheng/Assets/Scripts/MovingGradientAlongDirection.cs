using UnityEngine;

/// <summary>
/// 物体沿指定世界方向移动（可选固定速度或每段<strong>区间内随机速度</strong>）；路径上渐变材质颜色，
/// 沿该方向飞出指定路程后瞬移回起始点并循环。颜色使用 MaterialPropertyBlock。
/// </summary>
public sealed class MovingGradientAlongDirection : MonoBehaviour
{
    [Tooltip("朝向（世界空间）；会在运行时归一化，可不写单位向量")]
    [SerializeField] Vector3 movementDirection = Vector3.up;

    [Tooltip("沿上面方向前进的<strong>路程长度</strong>，到点后回到起始位置")]
    [SerializeField, Min(0.01f)] float travelDistance = 5f;

    [Tooltip("未勾选「随机速度」时使用；沿方向线速度（单位/秒）")]
    [SerializeField, Min(0f)] float moveSpeed = 2f;

    [Tooltip("勾选后每完成一段路程（回到原点）在下方区间内重新随机一次速度")]
    [SerializeField] bool useRandomMoveSpeed;

    [Tooltip("随机速度下限（单位/秒）")]
    [SerializeField, Min(0f)] float randomSpeedMin = 1f;

    [Tooltip("随机速度上限（单位/秒）")]
    [SerializeField, Min(0f)] float randomSpeedMax = 3.5f;

    [Header("颜色")]
    [Tooltip("勾选则用随机起点/终点色；仍为沿路程 lerp。")]
    [SerializeField] bool useRandomGradientColors;

    [Tooltip("随机模式下，起点/终点色的 Alpha（透明度）取值范围")]
    [SerializeField, Range(0f, 1f)] float randomAlphaMin = 0.35f;

    [SerializeField, Range(0f, 1f)] float randomAlphaMax = 1f;

    [SerializeField] Color colorStart = Color.white;
    [SerializeField] Color colorEnd = new Color(0.2f, 0.85f, 1f);

    [Tooltip("不写则从自身取 Renderer")]
    [SerializeField] Renderer targetRenderer;

    /// <summary>Urp / 自定义着色器：<c>_BaseColor</c>、<c>_Color</c>、<c>_Tint</c> 等按材质改</summary>
    [SerializeField] string colorPropertyName = "_BaseColor";

    Vector3 _origin;
    Vector3 _dirNormalized;
    int _colorId;

    MaterialPropertyBlock _mpb;

    /// <summary>随机模式下本段路程的两端颜色（含透明度）</summary>
    Color _segFromRandom;

    Color _segToRandom;

    /// <summary>随机速度启用时，本段路程使用的线速度</summary>
    float _segmentMoveSpeed;

    void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();

        _origin = transform.position;
        _mpb = new MaterialPropertyBlock();
        _colorId = Shader.PropertyToID(colorPropertyName);

        NormalizeDirection();
        ClampAlphaRangeSerialized();
        ClampSpeedRangeSerialized();
        if (useRandomGradientColors)
            RollRandomGradientEndpoints();

        ApplyMoveSpeedForCurrentSegment();
    }

    void OnValidate()
    {
        NormalizeDirection();
        _colorId = Shader.PropertyToID(colorPropertyName);
        ClampAlphaRangeSerialized();
        ClampSpeedRangeSerialized();

        if (Application.isPlaying && useRandomGradientColors)
            RollRandomGradientEndpoints();

        if (Application.isPlaying)
            ApplyMoveSpeedForCurrentSegment();
    }

    void NormalizeDirection()
    {
        _dirNormalized = movementDirection.sqrMagnitude > 1e-10f ? movementDirection.normalized : Vector3.up;
    }

    void LateUpdate()
    {
        NormalizeDirection();

        transform.position += _dirNormalized * (EffectiveMoveSpeed() * Time.deltaTime);

        Vector3 travelled = transform.position - _origin;

        float along = Vector3.Dot(travelled, _dirNormalized);

        float tVisual = Mathf.Clamp01(along / travelDistance);

        PushColor(Color.Lerp(GradientStart(), GradientEnd(), tVisual));

        if (along >= travelDistance)
            WrapToOrigin();
    }

    void WrapToOrigin()
    {
        transform.position = _origin;

        if (useRandomGradientColors)
            RollRandomGradientEndpoints();

        ApplyMoveSpeedForCurrentSegment();
    }

    float EffectiveMoveSpeed()
    {
        return useRandomMoveSpeed ? _segmentMoveSpeed : moveSpeed;
    }

    void ClampSpeedRangeSerialized()
    {
        if (randomSpeedMin > randomSpeedMax)
            randomSpeedMin = randomSpeedMax;
    }

    /// <summary>随机：在区间内骰一次；固定：使用 moveSpeed</summary>
    void ApplyMoveSpeedForCurrentSegment()
    {
        ClampSpeedRangeSerialized();

        if (!useRandomMoveSpeed)
        {
            _segmentMoveSpeed = moveSpeed;
            return;
        }

        float lo = Mathf.Min(randomSpeedMin, randomSpeedMax);
        float hi = Mathf.Max(randomSpeedMin, randomSpeedMax);
        _segmentMoveSpeed = Random.Range(lo, hi);
    }

    /// <summary>随机速度模式下立即重骰（不必等回到原点）</summary>
    public void RefreshMoveSpeedNow()
    {
        ClampSpeedRangeSerialized();
        if (!useRandomMoveSpeed)
            return;

        ApplyMoveSpeedForCurrentSegment();
    }

    Color GradientStart()
    {
        return useRandomGradientColors ? _segFromRandom : colorStart;
    }

    Color GradientEnd()
    {
        return useRandomGradientColors ? _segToRandom : colorEnd;
    }

    void ClampAlphaRangeSerialized()
    {
        if (randomAlphaMin > randomAlphaMax)
            randomAlphaMin = randomAlphaMax;
    }

    void RollRandomGradientEndpoints()
    {
        float aLow = Mathf.Min(randomAlphaMin, randomAlphaMax);
        float aHigh = Mathf.Max(randomAlphaMin, randomAlphaMax);
        _segFromRandom = MakeRandomBrightColorAlpha(aLow, aHigh);
        _segToRandom = MakeRandomBrightColorAlpha(aLow, aHigh);
    }

    /// <summary>色相随机、偏鲜艳；透明度在 [amin, amax] 内随机</summary>
    static Color MakeRandomBrightColorAlpha(float amin, float amax)
    {
        Color c = Color.HSVToRGB(Random.value, Random.Range(0.55f, 1f), Random.Range(0.82f, 1f));
        c.a = Random.Range(amin, amax);
        return c;
    }

    /// <summary>随机模式下不换圈也能立刻换新一对端色。</summary>
    public void RefreshRandomEndpointsNow()
    {
        ClampAlphaRangeSerialized();
        if (!useRandomGradientColors)
            return;

        RollRandomGradientEndpoints();
    }

    void PushColor(Color c)
    {
        if (targetRenderer == null)
            return;

        targetRenderer.GetPropertyBlock(_mpb);
        _mpb.SetColor(_colorId, c);
        targetRenderer.SetPropertyBlock(_mpb);

        // Shader 若没有该属性则无效果但不报错。
    }

    /// <summary>外部改起点（例如关卡传送后重置）</summary>
    public void SetOrigin(Vector3 worldPosition)
    {
        _origin = worldPosition;
        transform.position = _origin;
    }
}
