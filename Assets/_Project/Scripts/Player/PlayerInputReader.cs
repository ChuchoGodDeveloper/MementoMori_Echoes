using System;
using UnityEngine;

namespace MementoMori.Player
{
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
    public class PlayerInputReader : MonoBehaviour
    {
        public const string ProfilePrefsKey = "MementoMori.ControlProfile";

        [SerializeField] private ControlProfile activeProfile = ControlProfile.KeyboardMouse;

        private bool hasInjectedFrame = false;
        private PlayerInputFrame injectedFrame;

        public ControlProfile ActiveProfile => activeProfile;
        public PlayerInputFrame CurrentFrame { get; private set; }

        public event Action<ControlProfile> OnProfileChanged;

        private void Awake()
        {
            if (PlayerPrefs.HasKey(ProfilePrefsKey))
            {
                int saved = PlayerPrefs.GetInt(ProfilePrefsKey, (int)ControlProfile.KeyboardMouse);
                if (Enum.IsDefined(typeof(ControlProfile), saved))
                {
                    activeProfile = (ControlProfile)saved;
                }
            }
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
        }

        public void ClearInjectedFrame()
        {
            hasInjectedFrame = false;
        }

        public PlayerInputFrame ReadFrame()
        {
            if (hasInjectedFrame)
            {
                CurrentFrame = injectedFrame;
                return CurrentFrame;
            }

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

            CurrentFrame = EvaluateProfileKeys(
                activeProfile,
                Input.GetKey,
                Input.GetKeyDown,
                Input.GetMouseButtonDown,
                axisH,
                axisV,
                jumpDown,
                jumpHeld,
                rightTrigger);

            return CurrentFrame;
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
