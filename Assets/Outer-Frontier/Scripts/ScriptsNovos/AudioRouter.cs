using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class AudioRouter : MonoBehaviour
{
    static AudioRouter instance;

    [SerializeField] AudioMixer mixer;
    [SerializeField] string sfxGroupPath = "Master/SFX";
    [SerializeField] float scanInterval = 2f;

    AudioMixerGroup sfxGroup;
    float nextScan;

    // NOVO: se ninguém colocou o AudioRouter na cena, cria sozinho.
    // Evita a race de "dois Awakes no mesmo frame".
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        if (FindFirstObjectByType<AudioRouter>() != null) return;
        GameObject go = new GameObject("[AudioRouter]");
        DontDestroyOnLoad(go);
        go.AddComponent<AudioRouter>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        if (mixer != null)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(sfxGroupPath);
            if (groups != null && groups.Length > 0) sfxGroup = groups[0];
        }

        if (sfxGroup == null)
            Debug.LogWarning("[Config] Grupo '" + sfxGroupPath + "' não encontrado no AudioMixer.");

        SceneManager.sceneLoaded += OnSceneLoaded;
        Scan();
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Scan(); }

    void Update()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + scanInterval;
            Scan();
        }
    }

    void Scan()
    {
        if (sfxGroup == null) return;
        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i].outputAudioMixerGroup == null)
                sources[i].outputAudioMixerGroup = sfxGroup;
        }
    }
}