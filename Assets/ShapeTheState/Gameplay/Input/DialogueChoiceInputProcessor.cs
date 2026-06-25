using UnityEngine;

namespace ShapeTheState.Gameplay.Input
{
#if UNITY_EDITOR
    using UnityEditor;
#endif
    using UnityEngine.InputSystem;

#if UNITY_EDITOR
    [InitializeOnLoad]
#endif
    public class IndexProcessor : InputProcessor<float>
    {
        public int IndexValue;
        
        static IndexProcessor() => InputSystem.RegisterProcessor<IndexProcessor>();
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize() => InputSystem.RegisterProcessor<IndexProcessor>();

        public override float Process(float value, InputControl control)
        {
            return IndexValue;
        }
    }
}