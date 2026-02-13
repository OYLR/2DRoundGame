using UnityEngine;
using UnityEngine.InputSystem;
using QFramework;
using System;

namespace GameLogic.Input
{
    public interface IInputSystem : ISystem
    {
        public InputAction BattleBack { get; }
        public void SetBattleState(bool enabled);
    }

    public class InputSystem : AbstractSystem, IInputSystem
    {
        public InputAction BattleBack => _inputActions.Battle.Back;

        private InputActions _inputActions;

        protected override void OnInit()
        {
            _inputActions = new InputActions();
            _inputActions.Enable();
        }

        protected override void OnDeinit()
        {
            if (_inputActions != null)
            {
                _inputActions.Disable();
                _inputActions.Dispose();
                _inputActions = null;
            }
        }

        public void SetBattleState(bool enabled)
        {
            if (enabled)
            {
                _inputActions.Battle.Enable();
            }
            else
            {
                _inputActions.Battle.Disable();
            }
        }
    }
}