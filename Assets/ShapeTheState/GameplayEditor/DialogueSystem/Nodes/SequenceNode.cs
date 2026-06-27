using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Dialogue;
using UnityEditor.Search;
using ObjectField = UnityEditor.UIElements.ObjectField;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class SequenceNode : BaseNode
    {
        public DialogueSequenceSO Target { get; private set; }
        public Port ConditionPort { get; private set; }
        public Port OutputPort { get; private set; }
        private IVisualElementScheduledItem _renameTask;

        public SequenceNode(DialogueGraphView graphView, DialogueSequenceSO seq) : base(graphView, "Dialogue Sequence", seq)
        {
            Target = seq;
            AddToClassList("sequence-node");
            capabilities &= ~Capabilities.Deletable;
            capabilities &= ~Capabilities.Copiable;

            var nameField = new TextField { value = seq.name };
            BeautifyField(nameField, 18, true);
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
                            
                            if (GraphView.window is DialogueSequencesWindow seqWindow)
                            {
                                seqWindow.RefreshListOnly();
                            }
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
    }
}