using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// In-engine shots. Only this component uses real time while the shot is active.
public sealed class ChapterIntro : MonoBehaviour
{
    private Camera view;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private float originalSize;
    private Transform egg, dragon;
    private Material shell;
    private bool running, boss;
    private float elapsed;
    private Behaviour[] frozen;
    private Canvas[] overlays;
    private readonly System.Collections.Generic.List<Behaviour> paused =
        new System.Collections.Generic.List<Behaviour>();

    public void Play(Camera cameraToUse, Transform companion, bool isBoss)
    {
        view = cameraToUse;
        originalPosition = view.transform.position;
        originalRotation = view.transform.rotation;
        originalSize = view.orthographicSize;
        dragon = companion;
        boss = isBoss;
        running = true;
        frozen = new Behaviour[] { GetComponent<PrototypeSetup>(), GetComponent<CombatSystem>(),
            GetComponent<DragonCompanion>(), GetComponent<DungeonInventory>(), GetComponent<DungeonMinimap>(),
            GetComponent<DungeonPuzzleSystem>(), GetComponent<CampJourney>() };
        overlays = GetComponentsInChildren<Canvas>();
        foreach (var b in frozen) Freeze(b);
        foreach (var c in overlays) Freeze(c);
        Time.timeScale = 0f;
        if (!boss)
        {
            dragon.gameObject.SetActive(false);
            egg = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            egg.name = "Telur Ignis";
            egg.GetComponent<Collider>().enabled = false;
            egg.position = new Vector3(0,.74f,2.4f);
            egg.localScale = new Vector3(1.02f,1.48f,1.02f);
            shell = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            shell.color = new Color(.83f,.32f,.08f);
            shell.EnableKeyword("_EMISSION");
            egg.GetComponent<Renderer>().sharedMaterial = shell;
            var light = egg.gameObject.AddComponent<Light>();
            light.color = new Color(1,.38f,.05f);
            light.range = 5;
            light.intensity = 3;
        }
        StartCoroutine(Shot());
    }

    private void Freeze(Behaviour b)
    {
        if (b == null || !b.enabled) return;
        paused.Add(b);
        b.enabled = false;
    }

    private IEnumerator Shot()
    {
        float duration = boss ? 4.2f : 5.8f;
        Vector3 focus = boss ? new Vector3(0,1.8f,16) : new Vector3(0,1,2);
        Vector3 eye = focus + (boss ? new Vector3(5,4,-12) : new Vector3(3,3,-6));
        while (elapsed < duration)
        {
            bool skip = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
                (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
            if (elapsed > .3f && skip) break;
            float blend = Mathf.SmoothStep(0,1,Mathf.InverseLerp(duration-1.3f,duration,elapsed));
            view.transform.position = Vector3.Lerp(eye,originalPosition,blend);
            view.transform.rotation = Quaternion.Slerp(Quaternion.LookRotation(focus-eye),originalRotation,blend);
            view.orthographicSize = Mathf.Lerp(boss ? 4.5f : 3.2f, originalSize,blend);
            if (!boss)
            {
                float heat = Mathf.Clamp01(elapsed / 2.6f);
                egg.rotation = Quaternion.Euler(0,0,heat*15*Mathf.Sin(elapsed*21));
                shell.SetColor("_EmissionColor",new Color(1,.21f,.02f)*heat*heat*4f);
                if (elapsed >= 2.6f)
                {
                    egg.gameObject.SetActive(false);
                    dragon.gameObject.SetActive(true);
                    float lift = Mathf.SmoothStep(0,1,(elapsed-2.6f)/1.1f);
                    dragon.position = egg.position + Vector3.up*(1.35f*lift);
                    dragon.rotation = Quaternion.Euler(0,180+Mathf.Sin(elapsed*4)*14,0);
                    dragon.localScale = Vector3.one*(.18f+.82f*lift);
                }
            }
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        Restore();
        Destroy(this);
    }

    private void OnGUI()
    {
        if (!running) return;
        var old = GUI.matrix;
        float k = Mathf.Min(Screen.height/720f,Screen.width/1024f);
        if (k <= 0) return;
        GUI.matrix = Matrix4x4.Scale(new Vector3(k,k,1));
        float w = Screen.width/k, h = Screen.height/k;
        GUI.color = new Color(.04f,.02f,.025f,.94f);
        GUI.DrawTexture(new Rect(0,h-156,w,156),Texture2D.whiteTexture);
        GUI.color = Color.white;
        var label = new GUIStyle(GUI.skin.label) {alignment=TextAnchor.MiddleCenter, fontSize=24,
            fontStyle=FontStyle.Bold};
        label.normal.textColor = new Color(1,.72f,.35f);
        GUI.Label(new Rect(0,h-145,w,42),boss ? "IGNAROTH    /    PENJAGA API" :
            elapsed < 2.6f ? "THE AWAKENING OF FIRE" : "IGNIS",label);
        label.fontSize = 19;
        label.normal.textColor = Color.white;
        GUI.Label(new Rect(0,h-98,w,36),boss ? "Batu di bawah kakimu berpijar. Keluar dari lingkaran sebelum lava menyembur." :
            elapsed < 2.6f ? "Di antara bebatuan, sebuah telur bergetar saat kau mendekat." :
            "Cangkangnya pecah. Seekor naga kecil mengepakkan sayap dan mengikutimu.",label);
        label.fontSize = 14;
        GUI.Label(new Rect(0,h-52,w,34),"Ketuk layar atau tekan Spasi untuk melewati",label);
        GUI.matrix = old;
    }

    private void Restore()
    {
        if (!running) return;
        running = false;
        Time.timeScale = 1;
        MobileInput.Reset();
        if (view != null)
        {
            view.transform.SetPositionAndRotation(originalPosition,originalRotation);
            view.orthographicSize = originalSize;
        }
        if (dragon != null) { dragon.localScale = Vector3.one; dragon.gameObject.SetActive(true); }
        if (egg != null) Destroy(egg.gameObject);
        if (shell != null) Destroy(shell);
        foreach (var item in paused) if (item != null) item.enabled = true;
    }

    private void OnDisable() { Restore(); }
}
