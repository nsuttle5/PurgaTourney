using UnityEngine;

public class GlowEffect : MonoBehaviour
{
    [Header("Setup")]
    [Tooltip("The model's renderer. Auto-found in children if empty.")]
    public Renderer targetRenderer;
    [Tooltip("A material using the Rumble/GlowOverlay shader.")]
    public Material glowMaterial;
    [Tooltip("A material using the Rumble/GlowParticle shader.")]
    public Material particleMaterial;

    [Header("State")]
    public bool glowOn = true;
    [Tooltip("How quickly the effect fades in and out (1 = one second).")]
    public float fadeSpeed = 4f;

    [Header("Colour")]
    [ColorUsage(true, true)] public Color glowColor = new Color(1f, 0.85f, 0.1f, 1f);
    public Color particleColor = new Color(1f, 0.9f, 0.3f, 1f);

    [Header("Particles")]
    public float emissionRate = 30f;
    public float particleSize = 0.12f;
    public float particleLifetime = 1.2f;
    public float riseSpeed = 0.8f;

    Material instance;
    ParticleSystem ps;
    float strength;

    void Awake()
    {
        if (targetRenderer == null) targetRenderer = GetComponentInChildren<Renderer>();
        if (targetRenderer == null) { Debug.LogWarning("GlowEffect: no Renderer found.", this); enabled = false; return; }

        AddOverlayMaterial();
        CreateParticles();
        ApplyColor();
    }

    void AddOverlayMaterial()
    {
        if (glowMaterial == null) { Debug.LogWarning("GlowEffect: assign a Glow Material.", this); return; }

        instance = new Material(glowMaterial);          // per-object copy so each model can glow independently
        instance.SetFloat("_Strength", 0f);

        var mats = targetRenderer.sharedMaterials;
        var list = new Material[mats.Length + 1];
        mats.CopyTo(list, 0);
        list[mats.Length] = instance;
        targetRenderer.sharedMaterials = list;
    }

    void CreateParticles()
    {
        var go = new GameObject("GlowParticles");
        go.transform.SetParent(transform, false);
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;   // particles trail behind a moving model
        main.startLifetime = particleLifetime;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(particleSize * 0.5f, particleSize);

        var shape = ps.shape;
        shape.enabled = true;
        if (targetRenderer is SkinnedMeshRenderer smr)
        {
            shape.shapeType = ParticleSystemShapeType.SkinnedMeshRenderer;
            shape.skinnedMeshRenderer = smr;
        }
        else if (targetRenderer is MeshRenderer mr)
        {
            shape.shapeType = ParticleSystemShapeType.MeshRenderer;
            shape.meshRenderer = mr;
        }
        shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;   // emit from the surface

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = 0f;
        vel.y = riseSpeed;
        vel.z = 0f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        fade.color = grad;

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        if (particleMaterial != null) rend.material = particleMaterial;
        else Debug.LogWarning("GlowEffect: assign a Particle Material (Rumble/GlowParticle) to see particles.", this);

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        ps.Play();
    }

    void ApplyColor()
    {
        if (instance != null) instance.SetColor("_GlowColor", glowColor);
        if (ps != null)
        {
            var main = ps.main;
            main.startColor = particleColor;
        }
    }

    void Update()
    {
        strength = Mathf.MoveTowards(strength, glowOn ? 1f : 0f, fadeSpeed * Time.deltaTime);

        if (instance != null) instance.SetFloat("_Strength", strength);
        if (ps != null)
        {
            var emission = ps.emission;
            emission.rateOverTime = emissionRate * strength;
        }
    }

    public void SetGlow(bool on) => glowOn = on;

   
    public void SetColors(Color glow, Color particles)
    {
        glowColor = glow;
        particleColor = particles;
        ApplyColor();
    }

    void OnDestroy()
    {
        if (instance != null) Destroy(instance);
    }

#if UNITY_EDITOR
    void OnValidate() { if (Application.isPlaying) ApplyColor(); }
#endif
}
