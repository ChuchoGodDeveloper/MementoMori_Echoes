using System;
using System.Collections.Generic;
using UnityEngine;

namespace MementoMori.Player
{
    public enum KeyAction
    {
        MoveLeft = 0,
        MoveRight = 1,
        Jump = 2,
        Scythe = 3,
        Parry = 4,
        Dash = 5,
        LightOrb = 6,
        TacticalHeal = 7,
        MemoryRend = 8,
        Interact = 9,
        Inventory = 10,
        Map = 11,
        Manual = 12
    }

    public class CustomKeybindings
    {
        private const string PrefsPrefix = "MementoMori.Keybind.";
        private readonly Dictionary<KeyAction, KeyCode> bindings = new Dictionary<KeyAction, KeyCode>();

        public event Action OnKeybindingsChanged;

        public CustomKeybindings()
        {
            ResetToDefault(persist: false);
        }

        public static KeyCode GetDefaultKey(KeyAction action)
        {
            return action switch
            {
                KeyAction.MoveLeft => KeyCode.A,
                KeyAction.MoveRight => KeyCode.D,
                KeyAction.Jump => KeyCode.Space,
                KeyAction.Scythe => KeyCode.Q,
                KeyAction.Parry => KeyCode.R,
                KeyAction.Dash => KeyCode.LeftShift,
                KeyAction.LightOrb => KeyCode.E,
                KeyAction.TacticalHeal => KeyCode.C,
                KeyAction.MemoryRend => KeyCode.X,
                KeyAction.Interact => KeyCode.F,
                KeyAction.Inventory => KeyCode.I,
                KeyAction.Map => KeyCode.M,
                KeyAction.Manual => KeyCode.H,
                _ => KeyCode.None
            };
        }

        public KeyCode GetKey(KeyAction action)
        {
            return bindings.TryGetValue(action, out KeyCode key) ? key : GetDefaultKey(action);
        }

        public void SetKey(KeyAction action, KeyCode key, bool persist = true)
        {
            if (key == KeyCode.None) return;
            bindings[action] = key;
            if (persist)
            {
                PlayerPrefs.SetInt(PrefsPrefix + action, (int)key);
                PlayerPrefs.Save();
            }
            OnKeybindingsChanged?.Invoke();
        }

        public void ResetToDefault(bool persist = true)
        {
            foreach (KeyAction action in Enum.GetValues(typeof(KeyAction)))
            {
                KeyCode def = GetDefaultKey(action);
                bindings[action] = def;
                if (persist)
                {
                    PlayerPrefs.SetInt(PrefsPrefix + action, (int)def);
                }
            }
            if (persist) PlayerPrefs.Save();
            OnKeybindingsChanged?.Invoke();
        }

        public void LoadFromPrefs()
        {
            foreach (KeyAction action in Enum.GetValues(typeof(KeyAction)))
            {
                string prefKey = PrefsPrefix + action;
                if (PlayerPrefs.HasKey(prefKey))
                {
                    int saved = PlayerPrefs.GetInt(prefKey, (int)GetDefaultKey(action));
                    if (Enum.IsDefined(typeof(KeyCode), saved) && (KeyCode)saved != KeyCode.None)
                    {
                        bindings[action] = (KeyCode)saved;
                    }
                }
            }
        }
    }
    /// <summary>
    /// Snapshot inmutable de entrada por frame desacoplado de UnityEngine.Input.
    /// </summary>
    public struct PlayerInputFrame
    {
        public float MoveHorizontal;
        public bool JumpPressed;
        public bool JumpHeld;
        public bool DashPressed;
        public bool ScythePressed;
        public bool LightOrbPressed;
        public bool ParryPressed;
        public bool TacticalHealPressed;
        public bool MemoryRendPressed;
        public bool InteractPressed;
        public bool UpHeld;
        public bool DownHeld;
    }

    /// <summary>
    /// Lector de entrada multi-perfil (Teclado+Ratón, Teclado a Dos Manos y Mando).
    /// Soporta inyección determinista de frames para pruebas unitarias.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayerInputReader : MonoBehaviour
    {
        public const string ProfilePrefsKey = "MementoMori.ControlProfile";

        [SerializeField] private ControlProfile activeProfile = ControlProfile.KeyboardMouse;

        private bool hasInjectedFrame = false;
        private PlayerInputFrame injectedFrame;
        private int lastReadUnityFrame = -1;

        private const float InputBufferWindow = 0.14f;
        private float jumpBufferTimer;
        private float scytheBufferTimer;
        private float dashBufferTimer;
        private float parryBufferTimer;
        private float orbBufferTimer;
        private float memoryRendBufferTimer;
        private float healBufferTimer;
        private float interactBufferTimer;

        public ControlProfile ActiveProfile => activeProfile;
        public CustomKeybindings Keybindings { get; } = new CustomKeybindings();
        public PlayerInputFrame CurrentFrame { get; private set; }

        public event Action<ControlProfile> OnProfileChanged;

        private void Awake()
        {
            Keybindings.LoadFromPrefs();
            if (PlayerPrefs.HasKey(ProfilePrefsKey))
            {
                int saved = PlayerPrefs.GetInt(ProfilePrefsKey, (int)ControlProfile.KeyboardMouse);
                if (Enum.IsDefined(typeof(ControlProfile), saved))
                {
                    activeProfile = (ControlProfile)saved;
                }
            }
        }

        private void Update()
        {
            if (Application.isPlaying)
            {
                float dt = Time.deltaTime;
                if (jumpBufferTimer > 0f) jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - dt);
                if (scytheBufferTimer > 0f) scytheBufferTimer = Mathf.Max(0f, scytheBufferTimer - dt);
                if (dashBufferTimer > 0f) dashBufferTimer = Mathf.Max(0f, dashBufferTimer - dt);
                if (parryBufferTimer > 0f) parryBufferTimer = Mathf.Max(0f, parryBufferTimer - dt);
                if (orbBufferTimer > 0f) orbBufferTimer = Mathf.Max(0f, orbBufferTimer - dt);
                if (memoryRendBufferTimer > 0f) memoryRendBufferTimer = Mathf.Max(0f, memoryRendBufferTimer - dt);
                if (healBufferTimer > 0f) healBufferTimer = Mathf.Max(0f, healBufferTimer - dt);
                if (interactBufferTimer > 0f) interactBufferTimer = Mathf.Max(0f, interactBufferTimer - dt);

                ReadFrame();
            }
        }

        public void ResetKeybindingsToDefault(bool persist = true)
        {
            Keybindings.ResetToDefault(persist);
        }

        public void SetProfile(ControlProfile profile, bool persist = true)
        {
            if (activeProfile == profile)
            {
                if (persist)
                {
                    PlayerPrefs.SetInt(ProfilePrefsKey, (int)profile);
                    PlayerPrefs.Save();
                }
                return;
            }

            activeProfile = profile;
            if (persist)
            {
                PlayerPrefs.SetInt(ProfilePrefsKey, (int)profile);
                PlayerPrefs.Save();
            }
            OnProfileChanged?.Invoke(activeProfile);
        }

        public void SetInjectedFrame(PlayerInputFrame frame)
        {
            injectedFrame = frame;
            hasInjectedFrame = true;
            CurrentFrame = frame;
            LatchBufferedPresses(frame);
        }

        public void ClearInjectedFrame()
        {
            hasInjectedFrame = false;
        }

        public bool ConsumeJumpPressed() => ConsumeTimer(ref jumpBufferTimer, CurrentFrame.JumpPressed);
        public bool ConsumeScythePressed() => ConsumeTimer(ref scytheBufferTimer, CurrentFrame.ScythePressed);
        public bool ConsumeDashPressed() => ConsumeTimer(ref dashBufferTimer, CurrentFrame.DashPressed);
        public bool ConsumeParryPressed() => ConsumeTimer(ref parryBufferTimer, CurrentFrame.ParryPressed);
        public bool ConsumeLightOrbPressed() => ConsumeTimer(ref orbBufferTimer, CurrentFrame.LightOrbPressed);
        public bool ConsumeMemoryRendPressed() => ConsumeTimer(ref memoryRendBufferTimer, CurrentFrame.MemoryRendPressed);
        public bool ConsumeTacticalHealPressed() => ConsumeTimer(ref healBufferTimer, CurrentFrame.TacticalHealPressed);
        public bool ConsumeInteractPressed() => ConsumeTimer(ref interactBufferTimer, CurrentFrame.InteractPressed);

        private static bool ConsumeTimer(ref float timer, bool currentFlag)
        {
            if (timer > 0f || currentFlag)
            {
                timer = 0f;
                return true;
            }
            return false;
        }

        private void LatchBufferedPresses(PlayerInputFrame frame)
        {
            if (frame.JumpPressed) jumpBufferTimer = InputBufferWindow;
            if (frame.ScythePressed) scytheBufferTimer = InputBufferWindow;
            if (frame.DashPressed) dashBufferTimer = InputBufferWindow;
            if (frame.ParryPressed) parryBufferTimer = InputBufferWindow;
            if (frame.LightOrbPressed) orbBufferTimer = InputBufferWindow;
            if (frame.MemoryRendPressed) memoryRendBufferTimer = InputBufferWindow;
            if (frame.TacticalHealPressed) healBufferTimer = InputBufferWindow;
            if (frame.InteractPressed) interactBufferTimer = InputBufferWindow;
        }

        public PlayerInputFrame ReadFrame()
        {
            if (hasInjectedFrame)
            {
                CurrentFrame = injectedFrame;
                return CurrentFrame;
            }

            if (Application.isPlaying && lastReadUnityFrame == Time.frameCount)
            {
                return CurrentFrame;
            }
            lastReadUnityFrame = Time.frameCount;

            float axisH = 0f;
            float axisV = 0f;
            bool jumpDown = false;
            bool jumpHeld = false;
            bool rightTrigger = false;

            try { axisH = Input.GetAxisRaw("Horizontal"); } catch (ArgumentException) { }
            try { axisV = Input.GetAxisRaw("Vertical"); } catch (ArgumentException) { }
            try { jumpDown = Input.GetButtonDown("Jump"); } catch (ArgumentException) { }
            try { jumpHeld = Input.GetButton("Jump"); } catch (ArgumentException) { }
            try { rightTrigger = Input.GetAxisRaw("Fire1") > 0.5f; } catch (ArgumentException) { }

            CurrentFrame = activeProfile == ControlProfile.KeyboardMouse
                ? EvaluateCustomKeyboardMouse(Keybindings, Input.GetKey, Input.GetKeyDown, Input.GetMouseButtonDown, axisH, jumpDown, jumpHeld)
                : EvaluateProfileKeys(
                    activeProfile,
                    Input.GetKey,
                    Input.GetKeyDown,
                    Input.GetMouseButtonDown,
                    axisH,
                    axisV,
                    jumpDown,
                    jumpHeld,
                    rightTrigger);

            LatchBufferedPresses(CurrentFrame);
            return CurrentFrame;
        }

        public static PlayerInputFrame EvaluateCustomKeyboardMouse(
            CustomKeybindings keybindings,
            Func<KeyCode, bool> isKeyHeld,
            Func<KeyCode, bool> isKeyDown,
            Func<int, bool> isMouseDown,
            float axisH,
            bool axisJumpDown,
            bool axisJumpHeld)
        {
            CustomKeybindings kb = keybindings ?? new CustomKeybindings();
            var frame = new PlayerInputFrame();

            float kmH = axisH;
            if (isKeyHeld(kb.GetKey(KeyAction.MoveRight)) || isKeyHeld(KeyCode.RightArrow)) kmH = 1f;
            else if (isKeyHeld(kb.GetKey(KeyAction.MoveLeft)) || isKeyHeld(KeyCode.LeftArrow)) kmH = -1f;
            frame.MoveHorizontal = Mathf.Clamp(kmH, -1f, 1f);

            KeyCode jumpKey = kb.GetKey(KeyAction.Jump);
            frame.JumpPressed = axisJumpDown || isKeyDown(jumpKey) || isKeyDown(KeyCode.W) || isKeyDown(KeyCode.UpArrow) || isKeyDown(KeyCode.Space);
            frame.JumpHeld = axisJumpHeld || isKeyHeld(jumpKey) || isKeyHeld(KeyCode.W) || isKeyHeld(KeyCode.UpArrow) || isKeyHeld(KeyCode.Space);

            frame.DashPressed = isKeyDown(kb.GetKey(KeyAction.Dash)) || isKeyDown(KeyCode.RightShift);
            frame.ScythePressed = isKeyDown(kb.GetKey(KeyAction.Scythe)) || isKeyDown(KeyCode.Q) || isMouseDown(0);
            frame.LightOrbPressed = isKeyDown(kb.GetKey(KeyAction.LightOrb)) || isMouseDown(1);
            frame.ParryPressed = isKeyDown(kb.GetKey(KeyAction.Parry));
            frame.TacticalHealPressed = isKeyDown(kb.GetKey(KeyAction.TacticalHeal));
            frame.MemoryRendPressed = isKeyDown(kb.GetKey(KeyAction.MemoryRend));
            frame.InteractPressed = isKeyDown(kb.GetKey(KeyAction.Interact)) || isKeyDown(KeyCode.Return);
            frame.UpHeld = isKeyHeld(KeyCode.W) || isKeyHeld(KeyCode.UpArrow);
            frame.DownHeld = isKeyHeld(KeyCode.S) || isKeyHeld(KeyCode.DownArrow);

            return frame;
        }

        /// <summary>
        /// Función pura de mapeo por perfil, testeable sin hardware ni escena.
        /// </summary>
        public static PlayerInputFrame EvaluateProfileKeys(
            ControlProfile profile,
            Func<KeyCode, bool> isKeyHeld,
            Func<KeyCode, bool> isKeyDown,
            Func<int, bool> isMouseDown,
            float axisH,
            float axisV,
            bool axisJumpDown,
            bool axisJumpHeld,
            bool rightTriggerDown)
        {
            var frame = new PlayerInputFrame();

            switch (profile)
            {
                case ControlProfile.TwoHandedKeyboard:
                    float twoH = axisH;
                    if (isKeyHeld(KeyCode.D)) twoH = 1f;
                    else if (isKeyHeld(KeyCode.A)) twoH = -1f;
                    frame.MoveHorizontal = Mathf.Clamp(twoH, -1f, 1f);
                    frame.JumpPressed = isKeyDown(KeyCode.Space);
                    frame.JumpHeld = isKeyHeld(KeyCode.Space);
                    frame.ScythePressed = isKeyDown(KeyCode.J);
                    frame.DashPressed = isKeyDown(KeyCode.K);
                    frame.LightOrbPressed = isKeyDown(KeyCode.L);
                    frame.ParryPressed = isKeyDown(KeyCode.I);
                    frame.TacticalHealPressed = isKeyDown(KeyCode.U);
                    frame.MemoryRendPressed = isKeyDown(KeyCode.O);
                    frame.InteractPressed = isKeyDown(KeyCode.F) || isKeyDown(KeyCode.Return);
                    frame.UpHeld = isKeyHeld(KeyCode.W);
                    frame.DownHeld = isKeyHeld(KeyCode.S);
                    break;

                case ControlProfile.Gamepad:
                    frame.MoveHorizontal = Mathf.Abs(axisH) > 0.15f ? Mathf.Clamp(axisH, -1f, 1f) : 0f;
                    frame.JumpPressed = isKeyDown(KeyCode.JoystickButton0) || axisJumpDown;
                    frame.JumpHeld = isKeyHeld(KeyCode.JoystickButton0) || axisJumpHeld;
                    frame.DashPressed = isKeyDown(KeyCode.JoystickButton1);
                    frame.ScythePressed = isKeyDown(KeyCode.JoystickButton2);
                    frame.LightOrbPressed = isKeyDown(KeyCode.JoystickButton3);
                    frame.TacticalHealPressed = isKeyDown(KeyCode.JoystickButton4);
                    frame.ParryPressed = isKeyDown(KeyCode.JoystickButton5);
                    frame.MemoryRendPressed = isKeyDown(KeyCode.JoystickButton7) || rightTriggerDown;
                    frame.InteractPressed = isKeyDown(KeyCode.JoystickButton2) || isKeyDown(KeyCode.JoystickButton6);
                    frame.UpHeld = axisV > 0.45f;
                    frame.DownHeld = axisV < -0.45f;
                    break;

                case ControlProfile.KeyboardMouse:
                default:
                    float kmH = axisH;
                    if (isKeyHeld(KeyCode.D) || isKeyHeld(KeyCode.RightArrow)) kmH = 1f;
                    else if (isKeyHeld(KeyCode.A) || isKeyHeld(KeyCode.LeftArrow)) kmH = -1f;
                    frame.MoveHorizontal = Mathf.Clamp(kmH, -1f, 1f);
                    frame.JumpPressed = axisJumpDown || isKeyDown(KeyCode.Space) || isKeyDown(KeyCode.W) || isKeyDown(KeyCode.UpArrow);
                    frame.JumpHeld = axisJumpHeld || isKeyHeld(KeyCode.Space) || isKeyHeld(KeyCode.W) || isKeyHeld(KeyCode.UpArrow);
                    frame.DashPressed = isKeyDown(KeyCode.LeftShift) || isKeyDown(KeyCode.RightShift) || isKeyDown(KeyCode.K);
                    frame.ScythePressed = isKeyDown(KeyCode.Q) || isMouseDown(0);
                    frame.LightOrbPressed = isKeyDown(KeyCode.E) || isMouseDown(1);
                    frame.ParryPressed = isKeyDown(KeyCode.R);
                    frame.TacticalHealPressed = isKeyDown(KeyCode.C) || isKeyDown(KeyCode.V);
                    frame.MemoryRendPressed = isKeyDown(KeyCode.X);
                    frame.InteractPressed = isKeyDown(KeyCode.F) || isKeyDown(KeyCode.Return);
                    frame.UpHeld = isKeyHeld(KeyCode.W) || isKeyHeld(KeyCode.UpArrow);
                    frame.DownHeld = isKeyHeld(KeyCode.S) || isKeyHeld(KeyCode.DownArrow);
                    break;
            }

            return frame;
        }
    }
}
