using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;
using UnityEditor.Search;
using ObjectField = UnityEditor.UIElements.ObjectField;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class EventCountConditionNode : ConditionNode
    {
        public EventCountCondition Data { get; private set; }

        public EventCountConditionNode(DialogueGraphView graphView, EventCountCondition cond, DialogueSequenceSO owner) : base(graphView, "Play Count Condition", owner)
        {
            Data = cond;

            var row = new VisualElement();
            row.AddToClassList("node-row");

            var seqField = new ObjectField { objectType = typeof(DialogueSequenceSO), value = cond.Sequence };
            seqField.AddToClassList("flex-grow-1");
            seqField.AddToClassList("flex-shrink-1");
            seqField.RegisterValueChangedCallback(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Target Sequence");
                cond.Sequence = evt.newValue as DialogueSequenceSO;
                if (Owner != null) EditorUtility.SetDirty(Owner);
                GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
            });
            row.Add(seqField);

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

            var valField = new IntegerField { value = cond.Count };
            BeautifyField(valField, 13, false); 
            valField.AddToClassList("width-50");
            valField.AddToClassList("flex-shrink-0");
            valField.RegisterCallback<FocusInEvent>(evt => {
                if (Owner != null) Undo.RecordObject(Owner, "Change Count");
            });
            valField.RegisterValueChangedCallback(evt => {
                cond.Count = evt.newValue;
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