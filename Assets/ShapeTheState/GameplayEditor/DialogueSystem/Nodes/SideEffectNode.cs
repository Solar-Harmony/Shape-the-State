using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Kingdom;
using UnityEditor.Search;
using ObjectField = UnityEditor.UIElements.ObjectField;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class SideEffectNode : BaseNode
    {
        public ChangeKingdomState Data { get; }
        public Port OutputPort { get; }

        public SideEffectNode(DialogueGraphView graphView, IDialogueSideEffect effect, DialogueSequenceSO owner) : base(graphView, "Kingdom State Change", owner)
        {
            Data = effect as ChangeKingdomState;
            AddToClassList("side-effect-node");

            var row = new VisualElement();
            row.AddToClassList("node-row");

            var aspectField = new ObjectField { objectType = typeof(KingdomAspectSO), value = Data?.Aspect };
            aspectField.AddToClassList("flex-grow-1");
            aspectField.RegisterValueChangedCallback(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Aspect");
                Data.Aspect = evt.newValue as KingdomAspectSO;
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            row.Add(aspectField);

            var deltaField = new IntegerField { value = Data?.Delta ?? 0 };
            BeautifyField(deltaField, 12, false); 
            deltaField.AddToClassList("width-80");
            deltaField.AddToClassList("text-align-right");
            
            UpdateDeltaColor(deltaField);
            deltaField.RegisterCallback<FocusInEvent>(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Delta");
            });
            deltaField.RegisterValueChangedCallback(evt => {
                Data.Delta = evt.newValue;
                UpdateDeltaColor(deltaField);
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            row.Add(deltaField);
            mainContainer.Insert(1, row);

            OutputPort = CreatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);

            RefreshPorts();
        }

        private void UpdateDeltaColor(IntegerField field)
        {
            field.RemoveFromClassList("delta-positive");
            field.RemoveFromClassList("delta-negative");
            field.RemoveFromClassList("delta-neutral");

            if (field.value > 0) field.AddToClassList("delta-positive");
            else if (field.value < 0) field.AddToClassList("delta-negative");
            else field.AddToClassList("delta-neutral");
        }

        public override object GetData() => Data;

        public override bool CanConnectTo(Port thisPort, Port otherPort, BaseNode otherNode)
        {
            if (otherNode is ChoiceNode cn && otherPort == cn.SideEffectPort) return true;
            return false;
        }

        public override void ConfigureSearchWindow(Port sourcePort, ref bool allowLines, ref bool allowChoices, ref bool allowConditions, ref bool allowSideEffects)
        {
            if (sourcePort.direction == Direction.Output)
            {
                allowChoices = true;
            }
        }

        public override int TraverseAndValidate(UnityEditor.SerializedProperty property, int index)
        {
            if (index >= property.arraySize) return index;
            var effectProp = property.GetArrayElementAtIndex(index);
            ValidateSelf(effectProp, GetType());
            return index;
        }

        public override void TraverseAndRebuild(DialogueSequenceSO owner, object context)
        {
            Owner = owner;
            if (context is System.Collections.Generic.List<IDialogueSideEffect> effects)
            {
                effects.Add(Data);
            }
        }
    }
}
