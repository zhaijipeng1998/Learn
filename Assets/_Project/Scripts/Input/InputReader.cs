using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Wuxia.Input
{
    /// <summary>
    /// 全局唯一的输入读取点。其余模块只订阅本类的属性与事件，不直接访问 InputSystem。
    /// 「本帧按下」类标志在 LateUpdate 统一清除，保证所有模块的 Update 都能看到同一次按下。
    /// 生命周期：Awake 解析动作，OnEnable 订阅并启用映射，OnDisable 全部退订并禁用映射。
    /// @trace MECH-001
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _actions;
        [SerializeField] private string _gameplayMapName = InputActionNames.GAMEPLAY_MAP;
        [SerializeField] private string _debugMapName = InputActionNames.DEBUG_MAP;

        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _dropThroughAction;
        private InputAction _dashAction;
        private InputAction _attackAction;
        private InputAction _skill1Action;
        private InputAction _skill2Action;
        private InputAction _upAction;
        private InputAction _debugToggleAction;
        private InputAction _debugTriggerUpgradeAction;
        private InputAction _debugSkipBossAction;
        private InputAction _pauseAction;

        private bool _isJumpPressed;
        private bool _isDropThroughPressed;
        private bool _isDashPressed;
        private bool _isAttackPressed;
        private bool _isSkill1Pressed;
        private bool _isSkill2Pressed;
        private bool _isDebugTogglePressed;
        private bool _isDebugUpgradePressed;
        private bool _isDebugSkipBossPressed;
        private bool _isPausePressed;

        /// <summary>水平输入，-1 左 / 0 静止 / +1 右。</summary>
        public float MoveX { get; private set; }

        public bool IsJumpHeld { get; private set; }
        public bool IsUpHeld { get; private set; }
        public bool IsAttackHeld { get; private set; }

        public bool IsJumpPressed { get { return _isJumpPressed; } }
        public bool IsDropThroughPressed { get { return _isDropThroughPressed; } }
        public bool IsDashPressed { get { return _isDashPressed; } }
        public bool IsAttackPressed { get { return _isAttackPressed; } }
        public bool IsSkill1Pressed { get { return _isSkill1Pressed; } }
        public bool IsSkill2Pressed { get { return _isSkill2Pressed; } }
        public bool IsDebugTogglePressed { get { return _isDebugTogglePressed; } }
        public bool IsDebugUpgradePressed { get { return _isDebugUpgradePressed; } }
        public bool IsDebugBossPressed { get { return _isDebugSkipBossPressed; } }
        public bool IsPausePressed { get { return _isPausePressed; } }

        public event Action OnJumpPressed;
        public event Action OnDashPressed;
        public event Action OnAttackPressed;
        public event Action OnSkill1Pressed;
        public event Action OnSkill2Pressed;

        private void Awake()
        {
            ResolveActions();
        }

        private void OnEnable()
        {
            if (_actions == null)
            {
                return;
            }

            SubscribePerformed(_moveAction, HandleMovePerformed);
            SubscribeCanceled(_moveAction, HandleMoveCanceled);
            SubscribePerformed(_jumpAction, HandleJumpPerformed);
            SubscribeCanceled(_jumpAction, HandleJumpCanceled);
            SubscribePerformed(_dropThroughAction, HandleDropThroughPerformed);
            SubscribePerformed(_dashAction, HandleDashPerformed);
            SubscribePerformed(_attackAction, HandleAttackPerformed);
            SubscribeCanceled(_attackAction, HandleAttackCanceled);
            SubscribePerformed(_skill1Action, HandleSkill1Performed);
            SubscribePerformed(_skill2Action, HandleSkill2Performed);
            SubscribePerformed(_upAction, HandleUpPerformed);
            SubscribeCanceled(_upAction, HandleUpCanceled);
            SubscribePerformed(_debugToggleAction, HandleDebugTogglePerformed);
            SubscribePerformed(_debugTriggerUpgradeAction, HandleDebugUpgradePerformed);
            SubscribePerformed(_debugSkipBossAction, HandleDebugSkipBossPerformed);
            SubscribePerformed(_pauseAction, HandlePausePerformed);

            InputActionMap gameplay = _actions.FindActionMap(_gameplayMapName, false);
            if (gameplay != null)
            {
                gameplay.Enable();
            }

            InputActionMap debugMap = _actions.FindActionMap(_debugMapName, false);
            if (debugMap != null)
            {
                debugMap.Enable();
            }
        }

        private void OnDisable()
        {
            UnsubscribePerformed(_moveAction, HandleMovePerformed);
            UnsubscribeCanceled(_moveAction, HandleMoveCanceled);
            UnsubscribePerformed(_jumpAction, HandleJumpPerformed);
            UnsubscribeCanceled(_jumpAction, HandleJumpCanceled);
            UnsubscribePerformed(_dropThroughAction, HandleDropThroughPerformed);
            UnsubscribePerformed(_dashAction, HandleDashPerformed);
            UnsubscribePerformed(_attackAction, HandleAttackPerformed);
            UnsubscribeCanceled(_attackAction, HandleAttackCanceled);
            UnsubscribePerformed(_skill1Action, HandleSkill1Performed);
            UnsubscribePerformed(_skill2Action, HandleSkill2Performed);
            UnsubscribePerformed(_upAction, HandleUpPerformed);
            UnsubscribeCanceled(_upAction, HandleUpCanceled);
            UnsubscribePerformed(_debugToggleAction, HandleDebugTogglePerformed);
            UnsubscribePerformed(_debugTriggerUpgradeAction, HandleDebugUpgradePerformed);
            UnsubscribePerformed(_debugSkipBossAction, HandleDebugSkipBossPerformed);
            UnsubscribePerformed(_pauseAction, HandlePausePerformed);

            MoveX = 0f;
            IsJumpHeld = false;
            IsUpHeld = false;
            IsAttackHeld = false;
            ClearPressedFlags();
        }

        private void LateUpdate()
        {
            ClearPressedFlags();
        }

        private void ClearPressedFlags()
        {
            _isJumpPressed = false;
            _isDropThroughPressed = false;
            _isDashPressed = false;
            _isAttackPressed = false;
            _isSkill1Pressed = false;
            _isSkill2Pressed = false;
            _isDebugTogglePressed = false;
            _isDebugUpgradePressed = false;
            _isDebugSkipBossPressed = false;
            _isPausePressed = false;
        }

        private void ResolveActions()
        {
            if (_actions == null)
            {
                Debug.LogError("[InputReader] 未指定 InputActionAsset，输入将不可用。");
                return;
            }

            InputActionMap gameplay = _actions.FindActionMap(_gameplayMapName, false);
            if (gameplay == null)
            {
                Debug.LogError("[InputReader] 找不到动作映射 Gameplay，请检查 " + _actions.name);
                return;
            }

            _moveAction = FindAction(gameplay, InputActionNames.MOVE);
            _jumpAction = FindAction(gameplay, InputActionNames.JUMP);
            _dropThroughAction = FindAction(gameplay, InputActionNames.DROP_THROUGH);
            _dashAction = FindAction(gameplay, InputActionNames.DASH);
            _attackAction = FindAction(gameplay, InputActionNames.ATTACK);
            _skill1Action = FindAction(gameplay, InputActionNames.SKILL1);
            _skill2Action = FindAction(gameplay, InputActionNames.SKILL2);
            _upAction = FindAction(gameplay, InputActionNames.UP);

            InputActionMap debugMap = _actions.FindActionMap(_debugMapName, false);
            if (debugMap != null)
            {
                _debugToggleAction = FindAction(debugMap, InputActionNames.DEBUG_TOGGLE);
                _debugTriggerUpgradeAction = FindAction(debugMap, InputActionNames.DEBUG_TRIGGER_UPGRADE);
                _debugSkipBossAction = FindAction(debugMap, InputActionNames.DEBUG_SKIP_BOSS);
                _pauseAction = FindAction(debugMap, InputActionNames.PAUSE);
            }
        }

        private InputAction FindAction(InputActionMap map, string actionName)
        {
            InputAction action = map.FindAction(actionName, false);
            if (action == null)
            {
                Debug.LogError("[InputReader] 映射 " + map.name + " 缺少动作 " + actionName);
            }

            return action;
        }

        private static void SubscribePerformed(InputAction action, Action<InputAction.CallbackContext> handler)
        {
            if (action != null)
            {
                action.performed += handler;
            }
        }

        private static void SubscribeCanceled(InputAction action, Action<InputAction.CallbackContext> handler)
        {
            if (action != null)
            {
                action.canceled += handler;
            }
        }

        private static void UnsubscribePerformed(InputAction action, Action<InputAction.CallbackContext> handler)
        {
            if (action != null)
            {
                action.performed -= handler;
            }
        }

        private static void UnsubscribeCanceled(InputAction action, Action<InputAction.CallbackContext> handler)
        {
            if (action != null)
            {
                action.canceled -= handler;
            }
        }

        private void HandleMovePerformed(InputAction.CallbackContext context)
        {
            MoveX = context.ReadValue<float>();
        }

        private void HandleMoveCanceled(InputAction.CallbackContext context)
        {
            MoveX = 0f;
        }

        private void HandleJumpPerformed(InputAction.CallbackContext context)
        {
            _isJumpPressed = true;
            IsJumpHeld = true;
            if (OnJumpPressed != null)
            {
                OnJumpPressed();
            }
        }

        private void HandleJumpCanceled(InputAction.CallbackContext context)
        {
            IsJumpHeld = false;
        }

        private void HandleDropThroughPerformed(InputAction.CallbackContext context)
        {
            _isDropThroughPressed = true;
        }

        private void HandleDashPerformed(InputAction.CallbackContext context)
        {
            _isDashPressed = true;
            if (OnDashPressed != null)
            {
                OnDashPressed();
            }
        }

        private void HandleAttackPerformed(InputAction.CallbackContext context)
        {
            _isAttackPressed = true;
            IsAttackHeld = true;
            if (OnAttackPressed != null)
            {
                OnAttackPressed();
            }
        }

        private void HandleAttackCanceled(InputAction.CallbackContext context)
        {
            IsAttackHeld = false;
        }

        private void HandleSkill1Performed(InputAction.CallbackContext context)
        {
            _isSkill1Pressed = true;
            if (OnSkill1Pressed != null)
            {
                OnSkill1Pressed();
            }
        }

        private void HandleSkill2Performed(InputAction.CallbackContext context)
        {
            _isSkill2Pressed = true;
            if (OnSkill2Pressed != null)
            {
                OnSkill2Pressed();
            }
        }

        private void HandleUpPerformed(InputAction.CallbackContext context)
        {
            IsUpHeld = true;
        }

        private void HandleUpCanceled(InputAction.CallbackContext context)
        {
            IsUpHeld = false;
        }

        private void HandleDebugTogglePerformed(InputAction.CallbackContext context)
        {
            _isDebugTogglePressed = true;
        }

        private void HandleDebugUpgradePerformed(InputAction.CallbackContext context)
        {
            _isDebugUpgradePressed = true;
        }

        private void HandleDebugSkipBossPerformed(InputAction.CallbackContext context)
        {
            _isDebugSkipBossPressed = true;
        }

        private void HandlePausePerformed(InputAction.CallbackContext context)
        {
            _isPausePressed = true;
        }
    }
}
