using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(HealthSystem))]
public sealed class IgnarothBoss : DungeonEnemy
{
    public override HealthSystem Health => hp;
    private HealthSystem hp, keeper;
    private Transform player, chest, left, right;
    private Material basalt, iron, fire, gold;
    private CharacterController body;
    private MeshCollider arena;
    private Vector3 home;
    private Quaternion guardRotation;
    private Transform leftHip, rightHip;
    private float stride, walkBlend, lastTravel;
    private int turnSide = 1;
    private const float Detect = 12f, Leash = 16f, StopAt = 2f;
    private static readonly float[] Turns = { 0f, 30f, -30f, 60f, -60f, 85f, -85f };
    private LineRenderer boundary, timerRing;
    private Transform eruption;
    private Light glow;
    private Vector3 target;
    private float clock, duration, radius;
    private bool slam, furious, active;
    private int sequence;
    private enum State { Rest, Warning, Impact, Dead }
    private State state;

    public static IgnarothBoss Spawn(Transform manager, Transform gate, Transform hero)
    {
        Transform ground = manager.Find("Chapter 1 - Fire Dungeon/" + ChapterOne.Arena);
        MeshCollider floor = ground == null ? null : ground.GetComponent<MeshCollider>();
        Vector3 point = gate.position + gate.forward * 6f;
        if (floor == null || !floor.Raycast(new Ray(point + Vector3.up * 5f,
            Vector3.down), out RaycastHit hit, 10f) || hit.normal.y < 0.8f)
        {
            Debug.LogError("[Ignaroth] Missing arena floor in front of gateway.", manager);
            return null;
        }
        var root = new GameObject("Ignaroth - Warden of the First Flame");
        root.transform.SetParent(manager, false);
        root.transform.SetPositionAndRotation(hit.point, gate.rotation);
        var boss = root.AddComponent<IgnarothBoss>();
        boss.player = hero;
        boss.arena = floor;
        boss.home = hit.point;
        boss.guardRotation = gate.rotation;
        boss.keeper = hero.GetComponent<HealthSystem>();
        boss.hp = root.GetComponent<HealthSystem>();
        boss.hp.Initialize(500f);
        boss.hp.OnDeath += boss.Die;
        boss.Build();
        boss.clock = 1.2f;
        Debug.Log("[Ignaroth] Ready at " + hit.point, root);
        return boss;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (state == State.Dead)
        {
            clock += dt;
            float t = Mathf.Clamp01(clock / 1.5f);
            chest.localRotation = Quaternion.Euler(75f * t, 0, 0);
            transform.localScale = Vector3.one * (1f - t * t);
            if (t >= 1f) Destroy(gameObject);
            return;
        }
        if (dt <= 0f) return;
        AnimateSteps(lastTravel, dt);
        lastTravel = 0f;
        if (player == null || keeper == null || keeper.IsDead)
        {
            CancelAttack();
            return;
        }

        Vector3 delta = player.position - transform.position;
        delta.y = 0f;
        float distance = delta.magnitude;
        Vector3 fromHome = player.position - home;
        fromHome.y = 0f;
        if (fromHome.magnitude > Leash || (!active && distance > Detect) ||
            player.position.y < home.y - 2f)
        {
            CancelAttack();
            Vector3 back = home - transform.position;
            back.y = 0f;
            if (back.magnitude > 0.08f)
                Walk(back, 3.5f, 0f, dt);
            else
                transform.rotation = Quaternion.RotateTowards(transform.rotation, guardRotation, 300f * dt);
            return;
        }
        active = true;
        if (!furious && hp.HealthPercent <= 0.5f)
        {
            furious = true;
            fire.SetColor("_EmissionColor", new Color(4f, 0.18f, 0.02f));
            glow.color = new Color(1f, 0.14f, 0.02f);
        }

        clock -= dt;
        if (state == State.Rest)
        {
            if (distance > StopAt)
                Walk(delta, furious ? 4.6f : 3.2f, StopAt, dt);
            else if (distance > 0.01f)
                Face(delta, dt);

            delta = player.position - transform.position;
            delta.y = 0f;
            distance = delta.magnitude;
        }
        // Pursue first. Cast at range if the player keeps running or leaves the floor.
        if (state == State.Rest && clock <= 0f && distance <= Detect &&
            (distance <= 3.6f || clock <= -1.3f))
        {
            // Lock the target once so the player can escape the marked area.
            slam = distance <= 3.6f && sequence % 2 == 0;
            sequence++;
            target = slam ? transform.position : player.position;
            target.y = transform.position.y + 0.09f;
            radius = slam ? 3.8f : (furious ? 2.5f : 2.05f);
            duration = furious ? 0.92f : 1.25f;
            clock = duration;
            state = State.Warning;
            Ring(boundary, radius);
        }
        if (state == State.Warning)
        {
            float charge = Mathf.Clamp01(1f - clock / duration);
            Ring(timerRing, radius * charge);
            if (clock <= 0f)
            {
                state = State.Impact;
                clock = 0.32f;
                timerRing.enabled = false;
                eruption.position = target;
                eruption.gameObject.SetActive(true);
                Vector3 miss = player.position - target;
                float elevation = miss.y;
                miss.y = 0f;
                // The slam can be jumped. Dodge immunity is handled by HealthSystem.
                if (miss.sqrMagnitude <= radius * radius && elevation >= -0.8f &&
                    elevation <= (slam ? 0.7f : 2.8f))
                    keeper.TakeDamage(slam ? 24f : 18f);
                if (!slam && !keeper.IsDead)
                {
                    var ally = GetComponentInParent<DragonCompanion>();
                    if (ally != null) ally.HitByEruption(target, radius);
                }
            }
        }
        if (state == State.Impact)
        {
            float pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01(clock / 0.32f));
            eruption.localScale = new Vector3(radius * 2f, pulse * (slam ? 0.65f : 2.8f), radius * 2f);
            if (clock <= 0f)
            {
                eruption.gameObject.SetActive(false);
                boundary.enabled = false;
                state = State.Rest;
                clock = furious ? 1.05f : 1.65f;
            }
        }
        float lift = state == State.Warning ? 1f - clock / duration : 0f;
        Pose(lift);
    }

    private void Face(Vector3 direction, float dt)
    {
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(direction), 330f * dt);
    }

    private bool HasFloor(Vector3 point)
    {
        return arena != null && arena.Raycast(new Ray(point + Vector3.up, Vector3.down),
            out RaycastHit hit, 1.25f) && hit.normal.y > 0.85f &&
            Mathf.Abs(hit.point.y - home.y) < 0.1f;
    }

    private bool CanStep(Vector3 dir, float step)
    {
        Vector3 pos = transform.position;
        Vector3 end = pos + dir * step;
        Vector3 rim = dir * (body.radius + 0.13f);
        if (!HasFloor(end + rim) ||
            !HasFloor(end + Quaternion.Euler(0, 55, 0) * rim) ||
            !HasFloor(end + Quaternion.Euler(0, -55, 0) * rim))
            return false;
        // Check pillars, guard rails, torches and other characters before moving.
        return !Physics.CapsuleCast(pos + Vector3.up * 1.03f,
            pos + Vector3.up * 2.47f, 0.91f, dir, step + 0.1f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    private void Walk(Vector3 toGoal, float speed, float stop, float dt)
    {
        float step = Mathf.Min(speed * MoveFactor * Mathf.Min(dt, 0.1f), toGoal.magnitude - stop);
        if (step <= 0f) return;
        Vector3 forward = toGoal.normalized;
        foreach (float angle in Turns)
        {
            Vector3 dir = Quaternion.Euler(0f, angle * turnSide, 0f) * forward;
            if (!CanStep(dir, step)) continue;
            if (angle < 0f) turnSide = -turnSide;
            Face(dir, dt);
            Vector3 before = transform.position;
            body.Move(dir * step);
            lastTravel = Vector3.Distance(before, transform.position);
            return;
        }
        Face(forward, dt);
    }

    private void AnimateSteps(float travel, float dt)
    {
        stride += travel * 3.6f;
        walkBlend = Mathf.MoveTowards(walkBlend, travel > 0f ? 1f : 0f,
            dt * (travel > 0f ? 16f : 8f));
        float swing = Mathf.Sin(stride) * 22f * walkBlend;
        leftHip.localRotation = Quaternion.Euler(swing, 0f, 0f);
        rightHip.localRotation = Quaternion.Euler(-swing, 0f, 0f);
    }

    private void Pose(float lift)
    {
        float breath = Mathf.Sin(Time.time * 2.4f);
        chest.localPosition = Vector3.up * (1.45f + 0.045f * breath + 0.06f * walkBlend * Mathf.Abs(Mathf.Sin(stride)));
        float pitch = state == State.Impact ? 32f : -18f * lift;
        chest.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        float swing = -18f - 135f * lift + 3f * breath;
        left.localRotation = Quaternion.Euler(swing, 0, -18f);
        right.localRotation = Quaternion.Euler(swing, 0, 18f);
        glow.intensity = 2f + lift * 5f + breath * 0.35f;
    }

    private void CancelAttack()
    {
        active = false;
        clock = 1.2f;
        state = State.Rest;
        boundary.enabled = timerRing.enabled = false;
        eruption.gameObject.SetActive(false);
        Pose(0f);
    }

    private void Die(HealthSystem source)
    {
        CancelAttack();
        state = State.Dead;
        clock = 0f;
        body.enabled = false;
        glow.enabled = false;
    }

    private void Ring(LineRenderer line, float size)
    {
        line.enabled = true;
        line.transform.position = target;
        for (int i = 0; i < line.positionCount; i++)
        {
            float a = i * 2f * Mathf.PI / line.positionCount;
            line.SetPosition(i, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size);
        }
    }

    private LineRenderer MakeRing(string label, Material mat, float width)
    {
        var line = Joint(label, transform, Vector3.zero).gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = 56;
        line.widthMultiplier = width;
        line.sharedMaterial = mat;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.enabled = false;
        return line;
    }

    private static Transform Joint(string label, Transform parent, Vector3 pos)
    {
        Transform joint = new GameObject(label).transform;
        joint.SetParent(parent, false);
        joint.localPosition = pos;
        return joint;
    }

    private static Transform Part(Transform parent, string label, Material mat, Vector3 pos,
        Vector3 size, float tilt = 0f, PrimitiveType shape = PrimitiveType.Cube)
    {
        GameObject obj = GameObject.CreatePrimitive(shape);
        obj.name = label;
        Collider col = obj.GetComponent<Collider>();
        col.enabled = false;
        Destroy(col);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = size;
        obj.transform.localRotation = Quaternion.Euler(0, 0, tilt);
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        return obj.transform;
    }

    private static Material Metal(Color color, float heat = 0)
    {
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        mat.SetFloat("_Smoothness", 0.25f);
        if (heat > 0)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * heat);
        }
        return mat;
    }

    private void Build()
    {
        body = gameObject.AddComponent<CharacterController>();
        body.skinWidth = 0.04f;
        body.stepOffset = 0f;
        body.minMoveDistance = 0f;
        body.height = 3.5f;
        body.center = Vector3.up * 1.75f;
        body.radius = 0.95f;
        basalt = Metal(new Color(0.105f, 0.075f, 0.105f));
        iron = Metal(new Color(0.36f, 0.145f, 0.065f));
        fire = Metal(new Color(1f, 0.17f, 0.015f), 2.4f);
        gold = Metal(new Color(1f, 0.68f, 0.11f), 2.2f);
        chest = Joint("Spine", transform, Vector3.up * 1.45f);
        Part(chest, "Obsidian chest", basalt, new Vector3(0, 0.67f, 0), new Vector3(1.8f, 1.6f, 1.25f), 0, PrimitiveType.Sphere);
        Part(chest, "Lower plate", iron, Vector3.zero, new Vector3(1.24f, 0.6f, 0.88f));
        Part(chest, "Furnace", fire, new Vector3(0, 0.74f, 0.61f), Vector3.one * 0.53f, 45);
        Part(chest, "Ember", gold, new Vector3(0, 0.74f, 0.89f), new Vector3(0.27f, 0.27f, 0.05f), 45);
        Part(chest, "Helm", basalt, new Vector3(0, 1.65f, 0.23f), new Vector3(1, 0.87f, 0.9f));
        Part(chest, "Jaw", iron, new Vector3(0, 1.36f, 0.61f), new Vector3(0.76f, 0.28f, 0.45f));
        for (int s = -1; s <= 1; s += 2)
        {
            Transform hip = Joint("Hip", transform, new Vector3(s * 0.55f, 1.45f, 0f));
            if (s < 0) leftHip = hip; else rightHip = hip;
            Part(hip, "Leg", basalt, new Vector3(0f, -0.66f, 0f), new Vector3(0.68f, 1.38f, 0.76f), s * 7);
            Part(hip, "Sabatons", iron, new Vector3(s * 0.08f, -1.2f, 0.16f), new Vector3(0.83f, 0.5f, 1.12f));
            Part(chest, "Eye", gold, new Vector3(s * 0.23f, 1.72f, 0.7f), new Vector3(0.32f, 0.085f, 0.07f), s * 18);
            Part(chest, "Horn", iron, new Vector3(s * 0.63f, 2f, 0.15f), new Vector3(0.3f, 0.83f, 0.32f), -s * 42);
            Part(chest, "Horn tip", fire, new Vector3(s * 0.86f, 2.51f, 0.15f), new Vector3(0.14f, 0.5f, 0.16f), s * 9);
            Transform arm = Joint("Shoulder", chest, new Vector3(s * 1.04f, 1.06f, 0));
            if (s < 0) left = arm; else right = arm;
            Part(arm, "Pauldron", iron, Vector3.zero, new Vector3(0.86f, 0.76f, 1.02f), s * 12);
            Part(arm, "Arm", basalt, Vector3.down * 0.72f, new Vector3(0.6f, 1.25f, 0.68f));
            Part(arm, "Cuff", fire, Vector3.down * 1.08f, new Vector3(0.76f, 0.17f, 0.82f));
            Part(arm, "Fist", basalt, Vector3.down * 1.56f, new Vector3(0.89f, 0.84f, 0.95f));
            for (int i = 0; i < 3; i++)
                Part(arm, "Knuckle", iron, new Vector3((i-1)*0.26f, -1.57f, 0.47f), new Vector3(0.2f, 0.47f, 0.16f));
        }
        glow = Joint("Core light", chest, new Vector3(0, 0.8f, 1.15f)).gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 5f;
        glow.color = new Color(1, 0.32f, 0.05f);
        glow.shadows = LightShadows.None;
        boundary = MakeRing("Blast radius", fire, 0.14f);
        timerRing = MakeRing("Countdown", gold, 0.085f);
        eruption = Part(transform, "Lava burst", fire, Vector3.zero, Vector3.one, 0f, PrimitiveType.Cylinder);
        eruption.gameObject.SetActive(false);
        Pose(0f);
    }

    private void OnGUI()
    {
        if (!active || hp == null || hp.IsDead || keeper == null || keeper.IsDead) return;
        float w = Screen.width * 0.38f;
        float x = (Screen.width - w) / 2f;
        float h = Mathf.Clamp(Screen.height * 0.022f, 10f, 36f);
        Color previous = GUI.color;
        GUI.color = new Color(0.1f, 0.045f, 0.04f, 0.95f);
        GUI.DrawTexture(new Rect(x, h, w, 4.6f*h), Texture2D.whiteTexture);
        GUI.color = furious ? Color.red : new Color(1f, 0.38f, 0.05f);
        GUI.DrawTexture(new Rect(x+5f, 3*h, (w-10f)*hp.HealthPercent, 0.7f*h), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontStyle = FontStyle.Bold;
        style.fontSize = Mathf.RoundToInt(h);
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(x, h, w, 2*h), "IGNAROTH   " + Mathf.CeilToInt(hp.CurrentHealth) + " / "+Mathf.CeilToInt(hp.MaxHealth), style);
        string action = state == State.Warning ? (slam ? "HANTAMAN TANAH" : "LETUSAN LAVA")
            : (furious ? "MENGAMUK" : "PENJAGA API PERTAMA");
        GUI.Label(new Rect(x, 3.7f*h, w, 1.9f*h), action, style);
        GUI.color = previous;
    }

    private void OnDestroy()
    {
        if (hp != null) hp.OnDeath -= Die;
        Destroy(basalt);
        Destroy(iron);
        Destroy(fire);
        Destroy(gold);
    }
}
