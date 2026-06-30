using System;

namespace ShapeTheState.Gameplay.Dialogue.Attributes
{
    public enum GraphPortDirection
    {
        Input,
        Output
    }
    

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class GraphPortAttribute : Attribute
    {
        public GraphPortDirection Direction { get; }
        public bool MergeToHeader { get; set; }

        public GraphPortAttribute(GraphPortDirection direction)
        {
            Direction = direction;
        }
    }

    /// <summary>
    /// Indicates that the list of nodes connected to this port should be arranged and evaluated sequentially.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class GraphSequenceAttribute : Attribute { }

    /// <summary>
    /// Indicates that the list of nodes connected to this port should be arranged and evaluated as parallel branches.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class GraphBranchAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface)]
    public class GraphNodeColorAttribute : Attribute
    {
        public string HexColor { get; }
        public GraphNodeColorAttribute(string hexColor)
        {
            HexColor = hexColor;
        }
    }
}
