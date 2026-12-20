using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Automatically follows PrototypeSetup across Play, replay and return to Camp.
// No prefab, scene edit, persistent GameObject or extra AudioListener required.
[DisallowMultipleComponent]
public sealed class EmberCampAudio : MonoBehaviour
{
    [Range(0f,1f)] public float musicGain = .44f;
    [Range(0f,1f)] public float fireGain = .15f;
    [Min(0f)] public float nearDistance = 2.5f;
    [Min(1f)] public float farDistance = 10f;

    private Transform keeper;
    private CampJourney journey;
    private AudioSource music, fire;
    private float fade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Watch;
        SceneManager.sceneLoaded += Watch;
    }

    private static void Watch(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var setup = root.GetComponentInChildren<PrototypeSetup>();
            if (!setup) continue;
            if (!setup.TryGetComponent<EmberCampAudio>(out _))
                setup.gameObject.AddComponent<EmberCampAudio>();
            return;
        }
    }

    private IEnumerator Start()
    {
        // The main menu can keep the scene open indefinitely before Play.
        var wait = new WaitForSecondsRealtime(.2f);
        while (!(journey = GetComponent<CampJourney>())) yield return wait;
        if (!journey.InCamp || !GetComponent<EmberCamp>())
        {
            Destroy(this);
            yield break;
        }

        var player = GameObject.FindWithTag("Player");
        if (player && player.scene == gameObject.scene) keeper = player.transform;
        else Debug.LogWarning("[EmberCampAudio] Keeper tidak ditemukan. Hanya musik yang aktif.");

        music = Loop("LastLight", Vector3.zero);
        if (keeper) fire = Loop("Coals", EmberCamp.Stations[0]);
    }

    private AudioSource Loop(string id, Vector3 location)
    {
        var clip = Resources.Load<AudioClip>("EmberAudio/" + id);
        if (!clip)
        {
            Debug.LogWarning("[EmberCampAudio] Cek Resources/EmberAudio/" + id + ".ogg");
            return null;
        }
        var node = new GameObject("Camp Audio - " + id);
        node.transform.SetParent(transform, false);
        node.transform.position = location;
        var source = node.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.volume = 0f;
        // The listener is on the elevated camera. Attenuate manually from the Keeper.
        source.spatialBlend = 0f;
        source.clip = clip;
        source.Play();
        return source;
    }

    private void LateUpdate()
    {
        if (!music && !fire) return;
        float dt = Time.unscaledDeltaTime;
        bool active = journey && journey.InCamp;
        fade = Mathf.MoveTowards(fade, active ? 1f : 0f, dt / 2.8f);
        float envelope = Mathf.SmoothStep(0f,1f,fade);
        if (music) music.volume = musicGain * NdogMainMenu.MusicVolume * envelope;
        if (!fire) return;

        float target = 0f;
        if (keeper && active)
        {
            Vector3 delta = fire.transform.position - keeper.position;
            delta.y = 0f;
            float t = Mathf.InverseLerp(nearDistance, Mathf.Max(nearDistance+.1f, farDistance), delta.magnitude);
            target = fireGain * NdogMainMenu.EffectVolume * envelope * Mathf.SmoothStep(1f,0f,t);
            fire.panStereo = .24f * Mathf.Clamp(delta.x / 4f, -1f, 1f);
        }
        fire.volume = Mathf.Lerp(fire.volume, target, 1f - Mathf.Exp(-6f * dt));
    }

    private void OnDisable()
    {
        if (music) music.Pause();
        if (fire) fire.Pause();
    }

    private void OnEnable()
    {
        if (music) music.UnPause();
        if (fire) fire.UnPause();
    }

    private void OnDestroy()
    {
        if (music) Destroy(music.gameObject);
        if (fire) Destroy(fire.gameObject);
    }
}
