using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Lumenfall
{
    /// <summary>
    /// Membaca keyboard, mouse, dan gamepad lalu menyajikannya sebagai aksi permainan.
    /// Tombol yang baru ditekan disimpan sebentar (buffer) agar combo terasa responsif.
    /// </summary>
    public sealed class InputService : MonoBehaviour
    {
        private const float BufferTime = 0.24f;

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public float Zoom { get; private set; }
        public bool UsingGamepad { get; private set; }

        public bool AttackHeld { get; private set; }
        public float AttackHeldTime { get; private set; }
        public bool ParryHeld { get; private set; }
        public bool LauncherHeld { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool CursorHeld { get; private set; }

        public bool InteractPressed { get; private set; }
        public bool LockPressed { get; private set; }
        public bool MenuPressed { get; private set; }
        /// <summary>Tombol kembali gamepad (B atau lingkaran), dipakai di dalam menu.</summary>
        public bool BackPressed { get; private set; }
        public bool MapPressed { get; private set; }
        public bool GachaPressed { get; private set; }
        public bool CharacterPressed { get; private set; }
        public bool QuestPressed { get; private set; }
        public bool InventoryPressed { get; private set; }
        public bool SubmitPressed { get; private set; }
        public bool SkipPressed { get; private set; }
        public int SwitchPressed { get; private set; }

        private float attackBuffer;
        private float parryBuffer;
        private float dodgeBuffer;
        private float jumpBuffer;
        private float skillBuffer;
        private float ultimateBuffer;
        private float launcherBuffer;
        private bool heldConsumed;

        /// <summary>Saat false, gerak dan serangan diabaikan (menu, dialog, atau adegan).</summary>
        public bool GameplayEnabled { get; set; } = true;

        public float LookSensitivity { get; set; } = 1f;
        public bool InvertY { get; set; }

        public bool ConsumeAttack() => Consume(ref attackBuffer);
        public bool ConsumeParry() => Consume(ref parryBuffer);
        public bool ConsumeDodge() => Consume(ref dodgeBuffer);
        public bool ConsumeJump() => Consume(ref jumpBuffer);
        public bool ConsumeSkill() => Consume(ref skillBuffer);
        public bool ConsumeUltimate() => Consume(ref ultimateBuffer);
        public bool ConsumeLauncher() => Consume(ref launcherBuffer);
        public bool PeekAttack() => attackBuffer > 0f;
        public bool PeekJump() => jumpBuffer > 0f;

        /// <summary>Bernilai true satu kali ketika tombol serang ditahan melewati batas waktu.</summary>
        public bool ConsumeHeavyHold(float threshold)
        {
            if (!AttackHeld || heldConsumed || AttackHeldTime < threshold) return false;
            heldConsumed = true;
            attackBuffer = 0f;
            return true;
        }

        public void ClearBuffers()
        {
            attackBuffer = parryBuffer = dodgeBuffer = jumpBuffer = skillBuffer = ultimateBuffer = launcherBuffer = 0f;
        }

        private static bool Consume(ref float buffer)
        {
            if (buffer <= 0f) return false;
            buffer = 0f;
            return true;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            attackBuffer -= dt;
            parryBuffer -= dt;
            dodgeBuffer -= dt;
            jumpBuffer -= dt;
            skillBuffer -= dt;
            ultimateBuffer -= dt;
            launcherBuffer -= dt;

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            DetectDevice(keyboard, mouse, pad);

            Vector2 move = Vector2.zero;
            Vector2 look = Vector2.zero;
            bool attack = false;
            bool parry = false;
            bool sprint = false;
            bool jump = false;
            bool launcher = false;
            Zoom = 0f;
            InteractPressed = LockPressed = MenuPressed = MapPressed = GachaPressed = false;
            CharacterPressed = QuestPressed = InventoryPressed = SubmitPressed = SkipPressed = BackPressed = false;
            SwitchPressed = -1;

            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed) move.y += 1f;
                if (keyboard.sKey.isPressed) move.y -= 1f;
                if (keyboard.dKey.isPressed) move.x += 1f;
                if (keyboard.aKey.isPressed) move.x -= 1f;
                sprint |= keyboard.leftShiftKey.isPressed;
                jump |= keyboard.spaceKey.isPressed;
                launcher |= keyboard.rKey.isPressed;
                CursorHeld = keyboard.leftAltKey.isPressed;
                if (Pressed(keyboard.leftShiftKey)) dodgeBuffer = BufferTime;
                if (Pressed(keyboard.spaceKey)) jumpBuffer = BufferTime;
                if (Pressed(keyboard.eKey)) skillBuffer = BufferTime;
                if (Pressed(keyboard.qKey)) ultimateBuffer = BufferTime;
                if (Pressed(keyboard.rKey)) launcherBuffer = BufferTime;
                InteractPressed |= Pressed(keyboard.fKey);
                LockPressed |= Pressed(keyboard.tabKey);
                MenuPressed |= Pressed(keyboard.escapeKey);
                MapPressed |= Pressed(keyboard.mKey);
                GachaPressed |= Pressed(keyboard.vKey);
                CharacterPressed |= Pressed(keyboard.cKey);
                QuestPressed |= Pressed(keyboard.jKey);
                InventoryPressed |= Pressed(keyboard.bKey);
                SubmitPressed |= Pressed(keyboard.fKey) || Pressed(keyboard.spaceKey) || Pressed(keyboard.enterKey);
                SkipPressed |= Pressed(keyboard.leftCtrlKey);
                if (Pressed(keyboard.digit1Key)) SwitchPressed = 0;
                if (Pressed(keyboard.digit2Key)) SwitchPressed = 1;
                if (Pressed(keyboard.digit3Key)) SwitchPressed = 2;
                if (Pressed(keyboard.digit4Key)) SwitchPressed = 3;
            }
            else
            {
                CursorHeld = false;
            }

            bool pointerFree = UnityEngine.Cursor.lockState != CursorLockMode.Locked;
            if (mouse != null)
            {
                if (!pointerFree) look += mouse.delta.ReadValue() * 0.085f;
                Zoom = Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f);
                if (!pointerFree)
                {
                    attack |= mouse.leftButton.isPressed;
                    parry |= mouse.rightButton.isPressed;
                    if (mouse.leftButton.wasPressedThisFrame) attackBuffer = BufferTime;
                    if (mouse.rightButton.wasPressedThisFrame) parryBuffer = BufferTime;
                    LockPressed |= mouse.middleButton.wasPressedThisFrame;
                }
                SubmitPressed |= mouse.leftButton.wasPressedThisFrame;
            }

            if (pad != null)
            {
                Vector2 left = pad.leftStick.ReadValue();
                if (left.sqrMagnitude > 0.03f) move += left;
                Vector2 right = pad.rightStick.ReadValue();
                if (right.sqrMagnitude > 0.02f) look += right * (right.magnitude * 210f * dt);
                attack |= pad.buttonWest.isPressed;
                parry |= pad.leftShoulder.isPressed;
                sprint |= pad.buttonEast.isPressed;
                jump |= pad.buttonSouth.isPressed;
                launcher |= pad.buttonNorth.isPressed;
                if (pad.buttonWest.wasPressedThisFrame) attackBuffer = BufferTime;
                if (pad.leftShoulder.wasPressedThisFrame) parryBuffer = BufferTime;
                if (pad.buttonEast.wasPressedThisFrame) dodgeBuffer = BufferTime;
                if (pad.buttonSouth.wasPressedThisFrame) jumpBuffer = BufferTime;
                if (pad.buttonNorth.wasPressedThisFrame) launcherBuffer = BufferTime;
                if (pad.rightShoulder.wasPressedThisFrame) skillBuffer = BufferTime;
                if (pad.rightTrigger.wasPressedThisFrame) ultimateBuffer = BufferTime;
                InteractPressed |= pad.leftTrigger.wasPressedThisFrame;
                LockPressed |= pad.rightStickButton.wasPressedThisFrame;
                MenuPressed |= pad.startButton.wasPressedThisFrame;
                BackPressed |= pad.buttonEast.wasPressedThisFrame;
                MapPressed |= pad.selectButton.wasPressedThisFrame;
                SubmitPressed |= pad.buttonSouth.wasPressedThisFrame;
                SkipPressed |= pad.buttonNorth.wasPressedThisFrame;
                if (pad.dpad.up.wasPressedThisFrame) SwitchPressed = 0;
                if (pad.dpad.right.wasPressedThisFrame) SwitchPressed = 1;
                if (pad.dpad.down.wasPressedThisFrame) SwitchPressed = 2;
                if (pad.dpad.left.wasPressedThisFrame) SwitchPressed = 3;
            }

            look *= LookSensitivity;
            if (InvertY) look.y = -look.y;
            bool active = GameplayEnabled;
            Move = active ? Vector2.ClampMagnitude(move, 1f) : Vector2.zero;
            Look = active ? look : Vector2.zero;
            ParryHeld = active && parry;
            SprintHeld = active && sprint;
            JumpHeld = active && jump;
            LauncherHeld = active && launcher;
            bool wasHeld = AttackHeld;
            AttackHeld = active && attack;
            if (!AttackHeld)
            {
                AttackHeldTime = 0f;
                heldConsumed = false;
            }
            else
            {
                AttackHeldTime = wasHeld ? AttackHeldTime + dt : 0f;
            }
            if (!active)
            {
                ClearBuffers();
                SwitchPressed = -1;
                LockPressed = false;
            }
        }

        private void DetectDevice(Keyboard keyboard, Mouse mouse, Gamepad pad)
        {
            if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > 0.2f || pad.rightStick.ReadValue().sqrMagnitude > 0.2f
                || pad.buttonSouth.isPressed || pad.buttonWest.isPressed || pad.buttonEast.isPressed || pad.buttonNorth.isPressed
                || pad.dpad.IsPressed() || pad.startButton.isPressed || pad.selectButton.isPressed || pad.leftShoulder.isPressed
                || pad.rightShoulder.isPressed || pad.leftTrigger.isPressed || pad.rightTrigger.isPressed))
            {
                UsingGamepad = true;
            }
            else if ((keyboard != null && keyboard.anyKey.isPressed) || (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 4f))
            {
                UsingGamepad = false;
            }
        }

        private static bool Pressed(ButtonControl control)
        {
            return control != null && control.wasPressedThisFrame;
        }

        /// <summary>Getaran gamepad singkat untuk mempertegas benturan.</summary>
        public void Rumble(float low, float high, float seconds)
        {
            if (!UsingGamepad || Gamepad.current == null) return;
            Gamepad.current.SetMotorSpeeds(low, high);
            CancelInvoke(nameof(StopRumble));
            Invoke(nameof(StopRumble), seconds);
        }

        private void StopRumble()
        {
            if (Gamepad.current != null) Gamepad.current.SetMotorSpeeds(0f, 0f);
        }

        private void OnDisable()
        {
            StopRumble();
        }
    }
}
