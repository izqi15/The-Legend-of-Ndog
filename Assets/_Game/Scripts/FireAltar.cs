
using UnityEngine;

[DisallowMultipleComponent]
public class FireAltar : MonoBehaviour
{
    public bool IsActivated { get; private set; }

    private Transform crystal;
    private Light altarLight;
    private ParticleSystem fireParticles;

    private Material stoneMaterial;
    private Material goldMaterial;
    private Material crystalMaterial;

    private float animationOffset;
    private bool initialized;

    public void Initialize(int altarNumber)
    {
        if (initialized)
            return;

        gameObject.name = "Fire Altar " + altarNumber;

        animationOffset = altarNumber * 1.5f;

        CreateMaterials();
        CreateModel();
        CreateParticles();

        initialized = true;
    }

    private void Update()
    {
        if (!initialized || crystal == null)
            return;

        float time = Time.time + animationOffset;

        crystal.localPosition = new Vector3(
            0f,
            1.35f + Mathf.Sin(time * 2f) * 0.12f,
            0f
        );

        crystal.Rotate(
            0f,
            (IsActivated ? 75f : 25f) * Time.deltaTime,
            0f
        );

        if (IsActivated)
        {
            altarLight.intensity =
                3f + Mathf.Sin(time * 6f) * 0.5f;
        }
    }

    public bool Activate()
    {
        if (!initialized || IsActivated)
            return false;

        IsActivated = true;

        crystalMaterial.color =
            new Color(1f, 0.45f, 0.05f);

        crystalMaterial.EnableKeyword("_EMISSION");

        crystalMaterial.SetColor(
            "_EmissionColor",
            new Color(1f, 0.3f, 0.025f) * 4f
        );

        altarLight.enabled = true;

        if (fireParticles != null)
            fireParticles.Play();

        Debug.Log(gameObject.name + " activated!");

        return true;
    }

    private void CreateMaterials()
    {
        stoneMaterial = MakeMaterial(
            new Color(0.19f, 0.16f, 0.14f)
        );

        goldMaterial = MakeMaterial(
            new Color(0.65f, 0.38f, 0.12f)
        );

        crystalMaterial = MakeMaterial(
            new Color(0.24f, 0.12f, 0.06f)
        );
    }

    private void CreateModel()
    {
        // Altar foundation
        Part(
            "Foundation",
            PrimitiveType.Cylinder,
            new Vector3(0f, 0.12f, 0f),
            new Vector3(1.4f, 0.12f, 1.4f),
            stoneMaterial
        );

        // Main pillar
        Part(
            "Stone Pillar",
            PrimitiveType.Cylinder,
            new Vector3(0f, 0.5f, 0f),
            new Vector3(0.8f, 0.35f, 0.8f),
            stoneMaterial
        );

        // Golden ring
        Part(
            "Golden Ring",
            PrimitiveType.Cylinder,
            new Vector3(0f, 0.85f, 0f),
            new Vector3(1.05f, 0.08f, 1.05f),
            goldMaterial
        );

        Part(
            "Crystal Platform",
            PrimitiveType.Cylinder,
            new Vector3(0f, 0.98f, 0f),
            new Vector3(0.9f, 0.08f, 0.9f),
            stoneMaterial
        );

        // Floating crystal
        GameObject crystalObject = Part(
            "Fire Crystal",
            PrimitiveType.Cube,
            new Vector3(0f, 1.35f, 0f),
            new Vector3(0.4f, 0.4f, 0.4f),
            crystalMaterial
        );

        crystal = crystalObject.transform;

        crystal.localRotation =
            Quaternion.Euler(45f, 0f, 45f);

        // Decorative rune stones
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f * Mathf.Deg2Rad;

            GameObject rune = Part(
                "Rune " + i,
                PrimitiveType.Cube,
                new Vector3(
                    Mathf.Sin(angle) * 0.55f,
                    0.26f,
                    Mathf.Cos(angle) * 0.55f
                ),
                new Vector3(0.12f, 0.08f, 0.22f),
                goldMaterial
            );

            rune.transform.localRotation =
                Quaternion.Euler(0f, i * 45f, 0f);
        }

        // Fire glow
        GameObject lightObject =
            new GameObject("Altar Glow");

        lightObject.transform.SetParent(transform, false);

        lightObject.transform.localPosition =
            new Vector3(0f, 1.5f, 0f);

        altarLight = lightObject.AddComponent<Light>();

        altarLight.type = LightType.Point;
        altarLight.color = new Color(1f, 0.35f, 0.05f);
        altarLight.intensity = 3f;
        altarLight.range = 4f;
        altarLight.shadows = LightShadows.None;
        altarLight.enabled = false;
    }

    private void CreateParticles()
    {
        GameObject obj =
            new GameObject("Altar Fire Particles");

        obj.transform.SetParent(transform, false);

        obj.transform.localPosition =
            new Vector3(0f, 1.05f, 0f);

        fireParticles = obj.AddComponent<ParticleSystem>();

        fireParticles.Stop(
            true,
            ParticleSystemStopBehavior.StopEmittingAndClear
        );

        var main = fireParticles.main;

        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = 0.8f;
        main.startSpeed = 0.8f;
        main.startSize = 0.12f;
        main.maxParticles = 60;

        main.startColor =
            new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.25f, 0.02f),
                new Color(1f, 0.85f, 0.2f)
            );

        var emission = fireParticles.emission;
        emission.rateOverTime = 25f;

        var shape = fireParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 15f;
        shape.radius = 0.25f;

        shape.rotation = new Vector3(-90f, 0f, 0f);

        var velocity = fireParticles.velocityOverLifetime;
        velocity.enabled = true;

        velocity.y =
            new ParticleSystem.MinMaxCurve(0.6f);

        var size = fireParticles.sizeOverLifetime;
        size.enabled = true;

        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            AnimationCurve.EaseInOut(0f, 1f, 1f, 0f)
        );

        ParticleSystemRenderer renderer =
            obj.GetComponent<ParticleSystemRenderer>();

        renderer.sharedMaterial = crystalMaterial;
    }

    private GameObject Part(
        string partName,
        PrimitiveType type,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(type);

        obj.name = partName;

        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;

        obj.GetComponent<Renderer>().sharedMaterial =
            material;

        Collider col = obj.GetComponent<Collider>();

        if (col != null)
        {
            col.enabled = false;
            Destroy(col);
        }

        return obj;
    }

    private Material MakeMaterial(Color color)
    {
        Material material = new Material(
            Shader.Find("Universal Render Pipeline/Lit")
        );

        material.color = color;
        material.SetFloat("_Smoothness", 0.25f);

        return material;
    }

    private void OnDestroy()
    {
        Destroy(stoneMaterial);
        Destroy(goldMaterial);
        Destroy(crystalMaterial);
    }
}
