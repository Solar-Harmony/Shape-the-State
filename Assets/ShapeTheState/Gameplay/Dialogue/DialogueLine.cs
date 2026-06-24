using System;
using ArtificeToolkit.Attributes;

namespace ShapeTheState.Gameplay.Events
{
    [Serializable]
    public record DialogueLine
    {
        [Required]
        public SpeakerSO SpeakerSO;
        
        [ValidateInput(nameof(HasPrompt), "Prompt must not be empty.")]
        public string Prompt;
        public bool HasPrompt => !string.IsNullOrEmpty(Prompt);
    }
}