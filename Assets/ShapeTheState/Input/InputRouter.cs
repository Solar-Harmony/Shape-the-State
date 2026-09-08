using UnityEngine;
using UnityEngine.InputSystem;

namespace ShapeTheState.Gameplay.Input
{
    public class InputRouter : MonoBehaviour
    {
        public InputSystem_Actions Actions { get; private set; }
        
        private void Awake()
        {
            Actions = new InputSystem_Actions();
        }
        
        private void OnEnable()
        {
            Actions.Enable();
        }
        
        private void OnDisable()
        {
            Actions.Disable();
        }

        private void OnDestroy()
        {
            Actions.Dispose();
        }
    }
}