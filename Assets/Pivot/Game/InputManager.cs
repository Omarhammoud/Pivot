using UnityEngine;
using UnityEngine.InputSystem;

namespace Pivot.Game
{
    /// <summary>Keyboard play on a computer, and the Android back button. Touch goes through the interface itself.</summary>
    public sealed class InputManager : MonoBehaviour
    {
        [SerializeField] GameManager _game;
        [SerializeField] UIManager _ui;

        static readonly Key[] Digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        static readonly Key[] Pad = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

        void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.escapeKey.wasPressedThisFrame) { _ui.Back(); return; }
            if (!_ui.IsBoardActive) return;
            if (k.upArrowKey.wasPressedThisFrame) _game.Move(0, -1);
            if (k.downArrowKey.wasPressedThisFrame) _game.Move(0, 1);
            if (k.leftArrowKey.wasPressedThisFrame) _game.Move(-1, 0);
            if (k.rightArrowKey.wasPressedThisFrame) _game.Move(1, 0);
            for (int i = 0; i < _game.Rules.MaxValue; i++)
                if (k[Digits[i]].wasPressedThisFrame || k[Pad[i]].wasPressedThisFrame) _game.Enter(i + 1);
            if (k.backspaceKey.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame) _game.Erase();
            if (k.pKey.wasPressedThisFrame) _game.TogglePencil();
            if (k.hKey.wasPressedThisFrame) _game.AskHint();
            bool control = k.ctrlKey.isPressed || k.leftCommandKey.isPressed;
            if (control && k.zKey.wasPressedThisFrame) _game.Undo();
            if (control && k.yKey.wasPressedThisFrame) _game.Redo();
        }
    }
}
