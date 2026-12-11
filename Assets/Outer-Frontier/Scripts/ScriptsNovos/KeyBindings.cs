using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameAction
{
    MoveForward, MoveBack, MoveLeft, MoveRight, Run, Jump, Interact, Inventory, Flashlight,
    MinigameLeft, MinigameRight, HotbarUse, Hotbar1, Hotbar2, Hotbar3, Hotbar4, Hotbar5, HotbarDrop, Pause, QuestJournal, WalkieTalkie
}

[Serializable]
public struct KeyBinding
{
    public bool isMouse;
    public KeyCode keyboard;
    public int mouseButton;

    public static KeyBinding FromKey(KeyCode key) => new KeyBinding { isMouse = false, keyboard = key };
    public static KeyBinding FromMouse(int button) => new KeyBinding { isMouse = true, mouseButton = button };

    public bool IsDown() => isMouse ? Input.GetMouseButtonDown(mouseButton) : Input.GetKeyDown(keyboard);
    public bool IsHeld() => isMouse ? Input.GetMouseButton(mouseButton) : Input.GetKey(keyboard);
    public bool IsUp() => isMouse ? Input.GetMouseButtonUp(mouseButton) : Input.GetKeyUp(keyboard);

    public string DisplayName()
    {
        if (isMouse) return mouseButton == 0 ? "Mouse Esq." : (mouseButton == 1 ? "Mouse Dir." : "Mouse Meio");
        return PrettyKeyName(keyboard);
    }

    static string PrettyKeyName(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.Escape: return "Esc";
            case KeyCode.LeftControl: return "Ctrl";
            case KeyCode.Return: return "Enter";
            case KeyCode.RightShift: return "Shift Dir.";
            case KeyCode.LeftShift: return "Shift Esq.";
            case KeyCode.Space: return "Espaço";
            case KeyCode.Alpha1: return "1";
            case KeyCode.Alpha2: return "2";
            case KeyCode.Alpha3: return "3";
            case KeyCode.Alpha4: return "4";
            case KeyCode.Alpha5: return "5";
            default: return k.ToString();
        }
    }
}

public static class KeyBindings
{
    public static event Action<GameAction> OnBindingChanged;
    public static event Action<GameAction> OnRebindStarted;
    public static event Action<GameAction> OnRebindCancelled;

    static Dictionary<GameAction, KeyBinding> bindings;

    static readonly Dictionary<GameAction, KeyBinding> defaults = new Dictionary<GameAction, KeyBinding>
    {
        { GameAction.MoveForward,   KeyBinding.FromKey(KeyCode.W) },
        { GameAction.MoveBack,      KeyBinding.FromKey(KeyCode.S) },
        { GameAction.MoveLeft,      KeyBinding.FromKey(KeyCode.A) },
        { GameAction.MoveRight,     KeyBinding.FromKey(KeyCode.D) },
        { GameAction.Run,           KeyBinding.FromKey(KeyCode.LeftShift) },
        { GameAction.Jump,          KeyBinding.FromKey(KeyCode.Space) },
        { GameAction.Interact,      KeyBinding.FromKey(KeyCode.E) },
        { GameAction.Inventory,     KeyBinding.FromKey(KeyCode.I) },
        { GameAction.Flashlight,    KeyBinding.FromKey(KeyCode.F) },
        { GameAction.MinigameLeft,  KeyBinding.FromMouse(0) },
        { GameAction.MinigameRight, KeyBinding.FromMouse(1) },
        { GameAction.HotbarUse,     KeyBinding.FromMouse(1) },
        { GameAction.HotbarDrop,    KeyBinding.FromKey(KeyCode.Q) },
        { GameAction.Hotbar1,       KeyBinding.FromKey(KeyCode.Alpha1) },
        { GameAction.Hotbar2,       KeyBinding.FromKey(KeyCode.Alpha2) },
        { GameAction.Hotbar3,       KeyBinding.FromKey(KeyCode.Alpha3) },
        { GameAction.Hotbar4,       KeyBinding.FromKey(KeyCode.Alpha4) },
        { GameAction.Hotbar5,       KeyBinding.FromKey(KeyCode.Alpha5) },
        { GameAction.Pause,         KeyBinding.FromKey(KeyCode.Escape) },
        { GameAction.WalkieTalkie,  KeyBinding.FromKey(KeyCode.C) },
        { GameAction.QuestJournal,  KeyBinding.FromKey(KeyCode.J) },
    };

    static GameAction? rebinding;
    static int rebindStartFrame = -1;
    static KeyBindingsRunner runner;

    public static bool IsRebinding => rebinding.HasValue;
    static int rebindEndFrame = -1;
    public static bool RebindEndedThisFrame => rebindEndFrame == Time.frameCount;
    static KeyBindings() { Load(); }

    public static KeyBinding Get(GameAction action) { if (bindings == null) Load(); return bindings[action]; }
    public static bool GetDown(GameAction action) => Get(action).IsDown();
    public static bool GetHeld(GameAction action) => Get(action).IsHeld();
    public static bool GetUp(GameAction action) => Get(action).IsUp();

    public static void StartRebind(GameAction action)
    {
        rebinding = action;
        rebindStartFrame = Time.frameCount;
        EnsureRunner();
        OnRebindStarted?.Invoke(action);
    }

    public static void CancelRebind()
    {
        if (!rebinding.HasValue) return;
        var a = rebinding.Value; rebinding = null;
        rebindEndFrame = Time.frameCount;
        OnRebindCancelled?.Invoke(a);
    }

    static void CompleteRebind(KeyBinding newBinding)
    {
        if (!rebinding.HasValue) return;
        var action = rebinding.Value;
        var previous = bindings[action];
        GameAction? conflict = FindActionUsing(newBinding, action);
        if (conflict.HasValue) bindings[conflict.Value] = previous;
        bindings[action] = newBinding;
        rebinding = null;
        rebindEndFrame = Time.frameCount;
        Save();
        OnBindingChanged?.Invoke(action);
        if (conflict.HasValue) OnBindingChanged?.Invoke(conflict.Value);
    }

    static GameAction? FindActionUsing(KeyBinding target, GameAction exclude)
    {
        foreach (var kv in bindings)
        {
            if (kv.Key == exclude) continue;
            KeyBinding b = kv.Value;
            if (b.isMouse != target.isMouse) continue;
            if (b.isMouse && b.mouseButton == target.mouseButton) return kv.Key;
            if (!b.isMouse && b.keyboard == target.keyboard) return kv.Key;
        }
        return null;
    }

    public static void ResetToDefaults()
    {
        bindings = new Dictionary<GameAction, KeyBinding>(defaults);
        Save();
        foreach (var a in defaults.Keys) OnBindingChanged?.Invoke(a);
    }

    static string PrefKey(GameAction a) => "bind_" + a;
    static void Save() { foreach (var kv in bindings) { string v = kv.Value.isMouse ? ("m" + kv.Value.mouseButton) : ((int)kv.Value.keyboard).ToString(); PlayerPrefs.SetString(PrefKey(kv.Key), v); } PlayerPrefs.Save(); }
    static void Load() { LoadSaved(); MigrateOldHotbarUse(); }

    // Saves antigos guardavam "usar item" no Q, que agora é o drop
    static void MigrateOldHotbarUse()
    {
        if (PlayerPrefs.HasKey(PrefKey(GameAction.HotbarDrop))) return;
        KeyBinding use = bindings[GameAction.HotbarUse];
        if (!use.isMouse && use.keyboard == KeyCode.Q) bindings[GameAction.HotbarUse] = KeyBinding.FromMouse(1);
    }

    static void LoadSaved() { bindings = new Dictionary<GameAction, KeyBinding>(); foreach (var kv in defaults) { string s = PlayerPrefs.GetString(PrefKey(kv.Key), ""); if (string.IsNullOrEmpty(s)) { bindings[kv.Key] = kv.Value; continue; } if (s[0] == 'm') bindings[kv.Key] = int.TryParse(s.Substring(1), out int mb) ? KeyBinding.FromMouse(mb) : kv.Value; else bindings[kv.Key] = int.TryParse(s, out int kc) ? KeyBinding.FromKey((KeyCode)kc) : kv.Value; } }

    static void EnsureRunner() { if (runner != null) return; var go = new GameObject("[KeyBindings]"); UnityEngine.Object.DontDestroyOnLoad(go); runner = go.AddComponent<KeyBindingsRunner>(); }

    internal static void ProcessRebindInput()
    {
        if (!rebinding.HasValue || Time.frameCount == rebindStartFrame) return;
        if (Input.GetKeyDown(KeyCode.Escape) && rebinding.Value != GameAction.Pause) { CancelRebind(); return; }
        for (int i = 0; i < 3; i++) if (Input.GetMouseButtonDown(i)) { CompleteRebind(KeyBinding.FromMouse(i)); return; }
        foreach (KeyCode kc in Enum.GetValues(typeof(KeyCode))) { if (kc == KeyCode.None || (kc >= KeyCode.Mouse0 && kc <= KeyCode.Mouse6)) continue; if (Input.GetKeyDown(kc)) { CompleteRebind(KeyBinding.FromKey(kc)); return; } }
    }
}

public class KeyBindingsRunner : MonoBehaviour { void Update() => KeyBindings.ProcessRebindInput(); }