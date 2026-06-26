using System.Collections.Generic;
using ShapeTheState.Gameplay.Events;

namespace ShapeTheState.Gameplay.Dialogue
{
    public class DialogueHistoryService
    {
        private readonly Dictionary<DialogueSequenceSO, int> _playedSequences = new();

        public void RecordPlayed(DialogueSequenceSO sequence)
        {
            if (!_playedSequences.ContainsKey(sequence))
            {
                _playedSequences[sequence] = 0;
            }

            _playedSequences[sequence]++;
        }

        public int GetPlayCount(DialogueSequenceSO sequence)
        {
            return _playedSequences.GetValueOrDefault(sequence, 0);
        }
    }
}
