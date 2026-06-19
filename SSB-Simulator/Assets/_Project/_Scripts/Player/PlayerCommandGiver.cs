using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GOAP
{
    public class PlayerCommandGiver : MonoBehaviour
    {
        [SerializeField] private GoapAgent _agent;
        [SerializeField] private LayerMask _groundMask;

        [SerializeField] private List<TestItem> testItems = new();

        [SerializeField] private Camera _camera;

        private Vector2 tapPosition;

        void Awake()
        {
            _agent.SetPlayer(this);
        }

        void Start()
        {
        }

        public void CommandMoveTo(Vector3 point)
        {
            _agent.worldState.Set("atPoint", false);
            _agent.blackboard.Set("targetPoint", point);

            var goal = new GoapGoal("MoveToPoint", new Dictionary<string, bool>
            {
                { "atPoint", true }
            }, 1);
            _agent.SetGoal(goal);
        }

        public void CommandJump()
        {
            var goal = new GoapGoal("Jump", new Dictionary<string, bool>
            {
                { "hasJumped", true }
            }, 1);
            _agent.SetGoal(goal);
        }

        [ContextMenu("Fetch Nearest Item")]
        public void CommandFetchItem()
        {
            var goal = new GoapGoal("FetchItem", new Dictionary<string, bool>
            {
                { "hasItem", true }
            }, 1);
            _agent.SetGoal(goal);
        }

        public void CommandFetchItem(ItemBase targetItem)
        {
            _agent.blackboard.Set("requestedTarget", targetItem);
            var goal = new GoapGoal("FetchItem", new Dictionary<string, bool>
            {
                { "hasItem", true }
            }, 1);
            _agent.SetGoal(goal);
        }

        public void CommandDropItem()
        {
            if (testItems.Count == 0)
            {
                Debug.LogWarning("[GOAP] No items to drop.");
                return;
            }

            var item = testItems[0];
            _agent.blackboard.Set("requestedTarget", item);

            var goal = new GoapGoal("DropItem", new Dictionary<string, bool>
            {
                { "hasItem", false }
            }, 1);
            _agent.SetGoal(goal);;
        }

        public void CommandDropItem(ItemBase targetItem)
        {
            _agent.blackboard.Set("requestedTarget", targetItem);
            var goal = new GoapGoal("DropItem", new Dictionary<string, bool>
            {
                { "hasItem", false }
            }, 1);
            _agent.SetGoal(goal);
        }

        public void AddItem(TestItem item)
        {
            testItems.Add(item);
        }

        public void RemoveItem(TestItem item) => testItems.Remove(item);

        // Input Actions

        private bool IsPointerOverUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null) return false;

            var pointerData = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };

            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, results);
            return results.Count > 0;
        }

        public void OnTap(InputAction.CallbackContext context)
        {
            if (!context.started) return;
            if (_camera == null) return;
            if (IsPointerOverUI(tapPosition)) return;

            if (tapPosition.x < 0 || tapPosition.y < 0 ||
                tapPosition.x > Screen.width || tapPosition.y > Screen.height) return;

            Ray ray = _camera.ScreenPointToRay(tapPosition);
            if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, _groundMask))
                CommandMoveTo(hit.point);
        }

        public void OnTapPosition(InputAction.CallbackContext context)
        {
            if (!context.performed) return;

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.tap.isPressed)
                tapPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            else
                tapPosition = Mouse.current.position.ReadValue();
        }

        public void OnItemPickUp(InputAction.CallbackContext context)
        {
            if (!context.started) return;
            CommandFetchItem();
        }

    }
}