using UnityEngine;

/// <summary>
/// ParticleSystem：泡泡向上飘、末端渐隐消失（URP 可用）。
/// 拖到带 ParticleSystem 的物体即可；可把材质换成 Custom/BubbleRainbow。
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
[RequireComponent(typeof(ParticleSystemRenderer))]
public sealed class BubbleFloatingParticles : MonoBehaviour
{
    public enum EmitPattern { BurstOnce, Continuous }

    [Header("发射模式")]
    [SerializeField] EmitPattern emitPattern = EmitPattern.BurstOnce;

    [Tooltip("BurstOnce：生成时喷发粒子数")]
    [SerializeField] int particleCountBurst = 72;

    [Tooltip("Continuous：每秒生成个数")]
    [SerializeField] float emissionRatePerSecond = 42f;

    [Header("生命周期")]
    [SerializeField, Min(0.1f)] float minLifetime = 1.2f;
    [SerializeField, Min(0.1f)] float maxLifetime = 2.6f;

    [Header("向上飞")]
    [SerializeField, Min(0f)] float riseSpeedMin = 0.9f;
    [SerializeField, Min(0f)] float riseSpeedMax = 2.4f;

    [Tooltip("横向飘逸，仅装饰。默认 0 = 只做竖直往上；调高才会略向左右散开。")]
    [SerializeField, Min(0f)] float sidewaysDrift = 0f;

    [Header("粒子大小")]
    [SerializeField, Min(0.001f)] float sizeMin = 0.055f;
    [SerializeField, Min(0.001f)] float sizeMax = 0.16f;

    [Header("外观")]
    [Tooltip("用你的泡泡材质可不填默认值")]
    [SerializeField] Material overrideMaterial;

    [Tooltip("软圆贴图；空则用内置 Default-Particle")]
    [SerializeField] Texture2D particleTexture;

    [SerializeField] bool applyOnAwake = true;

    ParticleSystem _ps;
    ParticleSystemRenderer _rend;

    static readonly int IdBaseMap = Shader.PropertyToID("_BaseMap");
    static readonly int IdMainTex = Shader.PropertyToID("_MainTex");

    void Awake()
    {
        CacheRefs();
        if (applyOnAwake)
            ApplySettings();
    }

#if UNITY_EDITOR
    void Reset() => RefreshInEditor();

    void OnValidate()
    {
        if (!Application.isPlaying)
            RefreshInEditor();
    }

    void RefreshInEditor()
    {
        CacheRefs();
        ApplySettings();
    }
#endif

    void CacheRefs()
    {
        if (_ps == null) _ps = GetComponent<ParticleSystem>();
        if (_rend == null) _rend = GetComponent<ParticleSystemRenderer>();
    }

    [ContextMenu("重新应用粒子配置")]
    public void ApplySettings()
    {
        CacheRefs();

        // duration / loop 等 Main 参数在「仍在播放」时不能改，否则会抛错；先完全停掉并清空
        _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = _ps.main;

        bool stream = emitPattern == EmitPattern.Continuous;
        main.loop = stream;

        main.duration = stream ? 5f : 10f;

        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minLifetime, maxLifetime);
        // 必须为 0：否则 Shape（球）会沿径向往外 + randomDirectionAmount 会向任意方向喷发
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f);

        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        main.startColor = Color.white;

        ParticleSystem.EmissionModule emission = _ps.emission;
        emission.rateOverTime = stream ? Mathf.Max(0.5f, emissionRatePerSecond) : 0f;

        if (stream)
            emission.SetBursts(System.Array.Empty<ParticleSystem.Burst>());
        else
        {
            short nBurst = (short)Mathf.Clamp(particleCountBurst, 1, short.MaxValue);
            emission.SetBursts(new ParticleSystem.Burst[]
            {
                new ParticleSystem.Burst(0f, nBurst)
            });
        }

        ParticleSystem.ShapeModule shape = _ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.38f;
        // 必须为 0，否则会从发射方向打散成「八面开花」
        shape.randomDirectionAmount = 0f;

        ParticleSystem.VelocityOverLifetimeModule vel = _ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;

        // 只靠本模块施加速度 → 全部为「本地坐标」轴向；xz=0 时仅沿 Emit 对象本地 Y（通常即向上）
        if (sidewaysDrift <= 1e-5f)
        {
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
        }
        else
        {
            vel.x = new ParticleSystem.MinMaxCurve(-sidewaysDrift, sidewaysDrift);
            vel.z = new ParticleSystem.MinMaxCurve(-sidewaysDrift * 0.8f, sidewaysDrift * 0.8f);
        }

        vel.y = new ParticleSystem.MinMaxCurve(riseSpeedMin, riseSpeedMax);

        ParticleSystem.ColorOverLifetimeModule col = _ps.colorOverLifetime;
        col.enabled = true;

        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f), },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.6f, 0.74f),
                new GradientAlphaKey(0f, 1f),
            });

        col.color = new ParticleSystem.MinMaxGradient(g);

        ParticleSystem.SizeOverLifetimeModule sol = _ps.sizeOverLifetime;
        sol.enabled = true;

        AnimationCurve kv = new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.22f, 1f),
            new Keyframe(1f, 0f));

        sol.size = new ParticleSystem.MinMaxCurve(1f, kv);

        ParticleSystem.RotationOverLifetimeModule rot = _ps.rotationOverLifetime;
        rot.enabled = false;

        _rend.renderMode = ParticleSystemRenderMode.Billboard;

        ApplyMaterial(tex: particleTexture ?? TryBuiltinParticleTexture());

        // 编辑阶段不要 Play，否则下次改 Inspector 时系统仍在「播放中」又会触发同样错误
        if (Application.isPlaying)
            _ps.Play();
    }

    void ApplyMaterial(Texture2D tex)
    {
        if (overrideMaterial != null)
        {
            _rend.sharedMaterial = overrideMaterial;

            BindTexturePass(_rend.sharedMaterial, tex);

            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");

        Material m = shader != null ? new Material(shader) : null;
        if (m == null)
            return;

        BindTexturePass(m, tex);
        _rend.sharedMaterial = m;
    }

    static void BindTexturePass(Material mat, Texture2D tex)
    {
        if (tex == null)
            return;

        if (mat.HasProperty(IdBaseMap))
            mat.SetTexture(IdBaseMap, tex);

        if (mat.HasProperty(IdMainTex))
            mat.SetTexture(IdMainTex, tex);
    }

    static Texture2D TryBuiltinParticleTexture()
    {
        return Resources.Load<Texture2D>("Default-Particle");
    }
}
