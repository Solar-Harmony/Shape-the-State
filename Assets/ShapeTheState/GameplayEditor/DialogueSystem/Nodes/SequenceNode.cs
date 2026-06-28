using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;
using UnityEditor.Search;
using ObjectField = UnityEditor.UIElements.ObjectField;
using System.Linq;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class SequenceNode : BaseNode
    {
        public DialogueSequenceSO Target { get; }
        public Port ConditionPort { get; }
        public Port OutputPort { get; }
        private IVisualElementScheduledItem _renameTask;

        public SequenceNode(DialogueGraphView graphView, DialogueSequenceSO seq) : base(graphView, "Dialogue Sequence", seq)
        {
            Target = seq;
            AddToClassList("sequence-node");
            capabilities &= ~Capabilities.Deletable;
            capabilities &= ~Capabilities.Copiable;

            var nameField = new TextField { value = seq.name };
            BeautifyField(nameField, 18);
            nameField.AddToClassList("sequence-name-field");
            
            nameField.RegisterValueChangedCallback(evt => {
                string newName = evt.newValue;
                _renameTask?.Pause();
                _renameTask = GraphView.schedule.Execute(() => {
                    if (Target != null && newName != Target.name && !string.IsNullOrWhiteSpace(newName))
                    {
                        string path = AssetDatabase.GetAssetPath(Target);
                        if (!string.IsNullOrEmpty(path))
                        {
                            AssetDatabase.RenameAsset(path, newName);
                            AssetDatabase.SaveAssets();
                            
                            DialogueOutlinerWindow.RefreshAll();
                        }
                    }
                }).StartingIn(1000); 
            });
            mainContainer.Insert(1, nameField);

            var speakerField = new ObjectField { objectType = typeof(SpeakerSO), value = seq.SpeakerSO };
            speakerField.AddToClassList("sequence-speaker-field");
            speakerField.RegisterValueChangedCallback(evt => {
                Undo.RecordObject(Target, "Change Speaker");
                Target.SpeakerSO = evt.newValue as SpeakerSO;
                EditorUtility.SetDirty(Target);
                GraphView.ValidateAllNodes();
            });
            mainContainer.Insert(2, speakerField);

            ConditionPort = CreatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
            ConditionPort.portName = "Conditions";
            inputContainer.Add(ConditionPort);

            OutputPort = CreatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(bool));
            OutputPort.portName = "";
            MergePortToHeader(OutputPort, false);
            
            RefreshPorts();
        }

        public override object GetData() => Target;

        public override bool CanConnectTo(Port thisPort, Port otherPort, BaseNode otherNode)
        {
            if (otherNode is DialogueNode) return !thisPort.connections.Any();
            return false;
        }

        public override void ConfigureSearchWindow(Port sourcePort, ref bool allowLines, ref bool allowChoices, ref bool allowConditions, ref bool allowSideEffects)
        {
            if (sourcePort.direction == Direction.Output)
            {
                allowLines = true;
            }
            else if (sourcePort == ConditionPort)
            {
                allowConditions = true;
            }
        }

        public override int TraverseAndValidate(SerializedProperty property, int index)
        {
            var so = new SerializedObject(Target);
            
            var soLogs = new System.Collections.Generic.List<ArtificeToolkit.Editor.Artifice_Validator.ValidatorLog>();
            var prop = so.GetIterator();
            if (prop.NextVisible(true)) {
                do {
                    if (prop.name == "Lines" || prop.name == "Conditions") {
                        ArtificeToolkit.Editor.Artifice_ValidatorExtensions.GenerateValidatorLogs(prop, soLogs, GetType());
                        continue;
                    }
                    GetValidationErrorsRecursive(prop, soLogs, GetType());
                } while (prop.NextVisible(false));
            }
            SetValidationErrors(soLogs);

            var conditionEdges = ConditionPort.connections.ToList();
            var conditionsProp = so.FindProperty("Conditions.Conditions");
            if (conditionsProp != null)
            {
                for (int i = 0; i < conditionEdges.Count; i++)
                {
                    if (i < conditionsProp.arraySize && conditionEdges[i].output.node is BaseNode cNode)
                    {
                        cNode.TraverseAndValidate(conditionsProp, i);
                    }
                }
            }

            var edges = OutputPort.connections.ToList();
            if (edges.Count > 0 && edges[0].input.node is BaseNode firstNode)
            {
                var linesProp = so.FindProperty("Lines");
                if (linesProp != null)
                {
                    firstNode.TraverseAndValidate(linesProp, 0);
                }
            }

            return index;
        }

        public override void TraverseAndRebuild(DialogueSequenceSO owner, object context)
        {
            owner.Conditions.Conditions.Clear();
            var condEdges = ConditionPort.connections.ToList();
            condEdges.Sort((a, b) => a.output.node.GetPosition().y.CompareTo(b.output.node.GetPosition().y));
            foreach (var edge in condEdges)
            {
                if (edge.output.node is BaseNode condNode)
                {
                    condNode.TraverseAndRebuild(owner, owner.Conditions.Conditions);
                }
            }

            owner.Lines.Clear();
            var outputEdges = OutputPort.connections.ToList();
            if (outputEdges.Count > 0 && outputEdges[0].input.node is BaseNode firstNode)
            {
                firstNode.TraverseAndRebuild(owner, owner.Lines);
            }
        }
    }
}
