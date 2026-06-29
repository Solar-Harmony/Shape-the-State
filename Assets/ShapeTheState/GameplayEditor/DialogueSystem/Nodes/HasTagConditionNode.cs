using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using ShapeTheState.Gameplay.Dialogue;
using BandoWare.GameplayTags;
using System.Linq;
using ShapeTheState.Gameplay.Events;

namespace ShapeTheState.Editor.DialogueSystem
{
    public class HasTagConditionNode : ConditionNode
    {
        public HasTagsCondition Data { get; }

        public HasTagConditionNode(DialogueGraphView graphView, HasTagsCondition cond, DialogueSequenceSO owner) : base(graphView, "Tag Check Condition", owner)
        {
            Data = cond;

            var row = new VisualElement();
            row.AddToClassList("node-row");

            var tagsContainer = new IMGUIContainer(() => {
                if (Owner == null) return;
                var so = new SerializedObject(Owner);
                var prop = FindPropertyForData(so);
                if (prop != null) {
                    var includedProp = prop.FindPropertyRelative("IncludedTags");
                    var excludedProp = prop.FindPropertyRelative("ExcludedTags");
                    
                    EditorGUI.BeginChangeCheck();
                    if (includedProp != null) EditorGUILayout.PropertyField(includedProp);
                    if (excludedProp != null) EditorGUILayout.PropertyField(excludedProp);
                    
                    if (EditorGUI.EndChangeCheck()) {
                        so.ApplyModifiedProperties();
                        if (Owner != null) EditorUtility.SetDirty(Owner);
                        GraphView.schedule.Execute(() => GraphView.ValidateAllNodes());
                    }
                }
            });
            tagsContainer.AddToClassList("flex-grow-1");
            row.Add(tagsContainer);

            mainContainer.Insert(1, row);
            RefreshPorts();
        }

        private SerializedProperty FindPropertyForData(SerializedObject so)
        {
            // First check top level conditions
            var conditionsProp = so.FindProperty("Conditions.Conditions");
            if (conditionsProp != null) {
                for (int i = 0; i < conditionsProp.arraySize; i++) {
                    var p = conditionsProp.GetArrayElementAtIndex(i);
                    if (p.managedReferenceValue == Data) return p;
                }
            }
            
            // Then search in dialogue lines
            var linesProp = so.FindProperty("Lines");
            if (linesProp != null) {
                for (int i = 0; i < linesProp.arraySize; i++) {
                    var p = FindInDataRecursive(linesProp.GetArrayElementAtIndex(i));
                    if (p != null) return p;
                }
            }

            return null;
        }

        private SerializedProperty FindInDataRecursive(SerializedProperty element) {
            var specialPrompts = element.FindPropertyRelative("SpecialPrompts");
            if (specialPrompts != null) {
                for (int i = 0; i < specialPrompts.arraySize; i++) {
                    var cand = specialPrompts.GetArrayElementAtIndex(i);
                    var conds = cand.FindPropertyRelative("ConditionSet.Conditions");
                    if (conds != null) {
                        for (int j = 0; j < conds.arraySize; j++) {
                            var p = conds.GetArrayElementAtIndex(j);
                            if (p.managedReferenceValue == Data) return p;
                        }
                    }
                }
            }

            var choices = element.FindPropertyRelative("Choices");
            if (choices != null) {
                for (int i = 0; i < choices.arraySize; i++) {
                    var choice = choices.GetArrayElementAtIndex(i);
                    var followUp = choice.FindPropertyRelative("FollowUpLines");
                    if (followUp != null) {
                        for (int j = 0; j < followUp.arraySize; j++) {
                            var p = FindInDataRecursive(followUp.GetArrayElementAtIndex(j));
                            if (p != null) return p;
                        }
                    }
                }
            }

            return null;
        }

        public override object GetData() => Data;
    }
}
