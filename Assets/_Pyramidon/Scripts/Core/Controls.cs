using UnityEngine;
using UnityEngine.InputSystem;

namespace Pyramidon
{
    /// <summary>
    /// Toutes les commandes du jeu, clavier, manette et doigts, lues à un seul endroit.
    /// Tout tient autour des flèches : Ctrl pour l'épée, 0 pour le lasso, 1 pour l'arc. A Z E marchent aussi
    /// (les lettres sont repérées par leur place sur un clavier français).
    /// </summary>
    public static class Controls
    {
        /// <summary>Commandes simulées, utilisées par le testeur automatique.</summary>
        public struct Fake
        {
            public float move, climb;
            public bool jump, jumpHeld, attack, lasso, bow, confirm;
        }

        public static Fake? fake;

        /// <summary>Ce que font les doigts sur l'écran (voir TouchUI).</summary>
        public struct Touch
        {
            public float move, climb;
            public bool jump, jumpHeld, attack, lasso, bow, pause;
        }

        public static Touch touch;

        /// <summary>On joue avec les doigts : les conseils parlent alors des boutons de l'écran, pas des touches.</summary>
        public static bool Fingers { get; private set; }

        /// <summary>Les touches montrées à l'enfant.</summary>
        public const string AttackKey = "Ctrl", LassoKey = "0", BowKey = "1";

        public static float Move { get; private set; }
        /// <summary>1 vers le haut, -1 vers le bas : grimper, viser.</summary>
        public static float Climb { get; private set; }
        public static bool Jump { get; private set; }
        /// <summary>Sauter avec la barre d'espace seulement (la flèche du haut sert aussi à grimper).</summary>
        public static bool Hop { get; private set; }
        public static bool JumpHeld { get; private set; }
        public static bool Attack { get; private set; }
        public static bool Lasso { get; private set; }
        public static bool Bow { get; private set; }
        public static bool Confirm { get; private set; }
        public static bool Pause { get; private set; }
        /// <summary>-1 gauche, +1 droite, une seule fois par appui (menus).</summary>
        public static int MenuStep { get; private set; }
        /// <summary>1 à 4 si l'enfant tape un chiffre, sinon 0.</summary>
        public static int Digit { get; private set; }

        static float lastAxis;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetAll()
        {
            fake = null; touch = default;
            Fingers = Application.isMobilePlatform;
            lastAxis = 0;
        }

        public static void Read()
        {
            float move = 0, climb = 0;
            bool hop = false, jump = false, held = false, attack = false, lasso = false, bow = false, ok = false, pause = false;
            int step = 0, digit = 0;

            var screen = Touchscreen.current;
            if (screen != null && screen.primaryTouch.press.isPressed) Fingers = true;

            var k = Keyboard.current;
            if (k != null)
            {
                if (k.anyKey.wasPressedThisFrame) Fingers = false;
                if (k.leftArrowKey.isPressed) move -= 1;
                if (k.rightArrowKey.isPressed) move += 1;
                if (k.upArrowKey.isPressed) climb += 1;
                if (k.downArrowKey.isPressed) climb -= 1;
                hop = k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
                jump = hop || k.upArrowKey.wasPressedThisFrame;
                held = k.spaceKey.isPressed || k.upArrowKey.isPressed;
                attack = k.rightCtrlKey.wasPressedThisFrame || k.leftCtrlKey.wasPressedThisFrame || k.qKey.wasPressedThisFrame;                            // A en AZERTY
                lasso = k.numpad0Key.wasPressedThisFrame || k.digit0Key.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame;     // Z en AZERTY
                bow = k.numpad1Key.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame || k.digit4Key.wasPressedThisFrame || k.eKey.wasPressedThisFrame;
                ok = k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
                pause = k.escapeKey.wasPressedThisFrame;
                if (k.leftArrowKey.wasPressedThisFrame) step = -1;
                if (k.rightArrowKey.wasPressedThisFrame) step = 1;
                if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) digit = 1;
                if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) digit = 2;
                if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) digit = 3;
                if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) digit = 4;
            }

            var g = Gamepad.current;
            if (g != null)
            {
                float axis = g.leftStick.x.ReadValue() + g.dpad.x.ReadValue();
                if (Mathf.Abs(axis) > .3f) move = Mathf.Clamp(axis, -1, 1);
                float tall = g.leftStick.y.ReadValue() + g.dpad.y.ReadValue();
                if (Mathf.Abs(tall) > .4f) climb = Mathf.Clamp(tall, -1, 1);
                hop |= g.buttonSouth.wasPressedThisFrame;
                jump |= g.buttonSouth.wasPressedThisFrame;
                held |= g.buttonSouth.isPressed;
                attack |= g.buttonWest.wasPressedThisFrame;
                lasso |= g.buttonNorth.wasPressedThisFrame;
                bow |= g.buttonEast.wasPressedThisFrame;
                ok |= g.buttonSouth.wasPressedThisFrame;
                pause |= g.startButton.wasPressedThisFrame;
                if (hop || attack || lasso || bow || Mathf.Abs(axis) > .5f) Fingers = false;
                if (Mathf.Abs(axis) > .5f && Mathf.Abs(lastAxis) <= .5f) step = axis > 0 ? 1 : -1;
                lastAxis = axis;
            }

            if (touch.move != 0) move = touch.move;
            if (touch.climb != 0) climb = touch.climb;
            hop |= touch.jump; jump |= touch.jump; ok |= touch.jump; held |= touch.jumpHeld;
            attack |= touch.attack; lasso |= touch.lasso; bow |= touch.bow; pause |= touch.pause;
            touch.jump = touch.attack = touch.lasso = touch.bow = touch.pause = false;

            if (fake.HasValue)
            {
                var f = fake.Value;
                move = f.move; climb = f.climb;
                jump = hop = f.jump; held = f.jumpHeld; attack = f.attack;
                lasso = f.lasso; bow = f.bow; ok = f.confirm;
                f.jump = f.attack = f.lasso = f.bow = f.confirm = false;   // un appui ne dure qu'une image
                fake = f;
            }

            Move = Mathf.Clamp(move, -1, 1);
            Climb = Mathf.Clamp(climb, -1, 1); Hop = hop;
            Jump = jump; JumpHeld = held; Attack = attack; Lasso = lasso; Bow = bow;
            Confirm = ok; Pause = pause; MenuStep = step; Digit = digit;
        }
    }
}
