using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Events;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using ArtificeToolkit.Editor;

namespace ShapeTheState.Editor.DialogueSystem
{
    public abstract class BaseNode : Node
    {
        public DialogueSequenceSO Owner { get; set; }
        protected DialogueGraphView GraphView { get; }

        protected BaseNode(DialogueGraphView graphView, string headerTitle, DialogueSequenceSO owner)
        {
            GraphView = graphView;
            Owner = owner;
            title = headerTitle;
            AddToClassList("base-node");
            
            RegisterCallback<PointerDownEvent>(evt => {
                if (evt.clickCount == 2 && Owner != null)
                {
                    Selection.activeObject = Owner;
                    EditorGUIUtility.PingObject(Owner);
                    EditorUtility.FocusProjectWindow();
                    evt.StopPropagation();
                }
            });
        }

        public abstract object GetData();

        public virtual bool CanConnectTo(Port thisPort, Port otherPort, BaseNode otherNode) { return false; }
        
        public virtual void ConfigureSearchWindow(Port sourcePort, ref bool allowLines, ref bool allowChoices, ref bool allowConditions, ref bool allowSideEffects) {}
        
        public virtual void TraverseAndRebuild(DialogueSequenceSO owner, object context) {}
        
        public virtual int TraverseAndValidate(SerializedProperty property, int index) { return index; }

        public void ValidateSelf(SerializedProperty property, Type ownerType)
        {
            var logs = new List<ArtificeToolkit.Editor.Artifice_Validator.ValidatorLog>();
            GetValidationErrorsRecursive(property, logs, ownerType);
            SetValidationErrors(logs);
        }

        public static void GetValidationErrorsRecursive(SerializedProperty property, List<Artifice_Validator.ValidatorLog> logs, Type ownerType)
        {
            if (property == null) return;
            
            Artifice_ValidatorExtensions.GenerateValidatorLogs(property, logs, ownerType);

            if (property.propertyType != SerializedPropertyType.Generic && property.propertyType != SerializedPropertyType.ManagedReference) return;

            var endProp = property.GetEndProperty();
            var childProp = property.Copy();
            if (childProp.NextVisible(true))
            {
                do
                {
                    if (SerializedProperty.EqualContents(childProp, endProp)) break;
                    
                    if (childProp.name == "Choices" || childProp.name == "FollowUpLines" || childProp.name == "SideEffects" || childProp.name == "Conditions" || childProp.name == "Lines")
                    {
                        Artifice_ValidatorExtensions.GenerateValidatorLogs(childProp, logs, ownerType);
                        continue; 
                    }
                    
                    GetValidationErrorsRecursive(childProp, logs, ownerType);
                } while (childProp.NextVisible(false));
            }
        }
        
        public void SetValidationErrors(List<Artifice_Validator.ValidatorLog> logs)
        {
            var errorBanner = mainContainer.Q<VisualElement>("validation-error-banner");
            if (logs != null && logs.Count > 0)
            {
                if (errorBanner == null)
                {
                    errorBanner = new VisualElement { name = "validation-error-banner" };
                    errorBanner.style.flexDirection = FlexDirection.Row;
                    errorBanner.style.backgroundColor = new Color(0.3f, 0.1f, 0.1f, 0.8f);
                    errorBanner.style.paddingLeft = 5;
                    errorBanner.style.paddingRight = 5;
                    errorBanner.style.paddingTop = 3;
                    errorBanner.style.paddingBottom = 3;
                    errorBanner.style.borderBottomLeftRadius = 5;
                    errorBanner.style.borderBottomRightRadius = 5;
                    errorBanner.style.alignItems = Align.Center;

                    var errorIcon = new VisualElement();
                    errorIcon.style.width = 16;
                    errorIcon.style.height = 16;
                    errorIcon.style.marginRight = 5;
                    var icon = EditorGUIUtility.IconContent("console.erroricon.sml").image as Texture2D;
                    errorIcon.style.backgroundImage = icon;
                    errorBanner.Add(errorIcon);

                    var errorLabel = new Label();
                    errorLabel.name = "validation-error-label";
                    errorLabel.style.whiteSpace = WhiteSpace.Normal;
                    errorLabel.style.color = new Color(1f, 0.6f, 0.6f);
                    errorLabel.style.fontSize = 11;
                    errorLabel.style.flexShrink = 1;
                    errorBanner.Add(errorLabel);

                    mainContainer.Add(errorBanner);
                }
                
                string errorMsg = string.Join("\n", logs.Select(l => l.Message.Replace("ValidateInput: ", "")));
                var label = errorBanner.Q<Label>("validation-error-label");
                if (label != null)
                {
                    label.text = errorMsg;
                }
            }
            else
            {
                if (errorBanner != null)
                {
                    errorBanner.RemoveFromHierarchy();
                }
            }
        }

        protected Port CreatePort(Orientation orientation, Direction direction, Port.Capacity capacity, Type type)
        {
            var port = InstantiatePort(orientation, direction, capacity, type);
            port.AddManipulator(new EdgeConnector<Edge>(new DialogueEdgeConnectorListener(GraphView)));
            return port;
        }

        protected void MergePortToHeader(Port port, bool isInput)
        {
            port.AddToClassList("merged-port");
            if (isInput) titleContainer.Insert(0, port);
            else titleContainer.Add(port);
        }

        protected void BeautifyField(VisualElement field, int fontSize = 13, bool forceTransparent = true)
        {
            field.AddToClassList("beautified-field");
            if (fontSize >= 18) field.AddToClassList("beautified-field-large");
            else if (fontSize <= 12) field.AddToClassList("beautified-field-small");
            else field.AddToClassList("beautified-field-normal");

            if (forceTransparent) field.AddToClassList("beautified-field-transparent");
        }
    }
}