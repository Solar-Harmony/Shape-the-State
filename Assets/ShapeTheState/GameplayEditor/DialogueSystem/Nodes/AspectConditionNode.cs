using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Kingdom;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class AspectConditionNode : ConditionNode
    {
        public AspectCondition Data { get; private set; }

        public AspectConditionNode(DialogueGraphView graphView, AspectCondition cond, DialogueSequenceSO owner) : base(graphView, "Aspect Check Condition", owner)
        {
            Data = cond;

            var row = new VisualElement();
            row.AddToClassList("node-row");

            var aspectField = new ObjectField { objectType = typeof(KingdomAspectSO), value = cond.Aspect };
            aspectField.AddToClassList("flex-grow-1");
            aspectField.AddToClassList("flex-shrink-1");
            aspectField.RegisterValueChangedCallback(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Aspect");
                cond.Aspect = evt.newValue as KingdomAspectSO;
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            row.Add(aspectField);

            var opField = new EnumField(cond.ComparisonOperator);
            opField.AddToClassList("width-60");
            opField.AddToClassList("flex-shrink-0");
            opField.RegisterValueChangedCallback(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Operator");
                cond.ComparisonOperator = (ComparisonOperator)evt.newValue;
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            row.Add(opField);

            var valField = new IntegerField { value = cond.Value };
            BeautifyField(valField, 13, false); 
            valField.AddToClassList("width-50");
            valField.AddToClassList("flex-shrink-0");
            valField.RegisterCallback<FocusInEvent>(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Value");
            });
            valField.RegisterValueChangedCallback(evt => {
                cond.Value = evt.newValue;
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            row.Add(valField);
            
            mainContainer.Insert(1, row);
            RefreshPorts();
        }

        public override object GetData() => Data;
    }
}