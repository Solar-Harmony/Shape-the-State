using System;

namespace SolarHarmony.Config
{
    [AttributeUsage(AttributeTargets.Class)]
    public class GameConfigAttribute : Attribute
    {
        /// <summary>
        /// Optional grouping label shown as a filter badge in the GameConfig inspector.
        /// </summary>
        public string Category { get; }

        public GameConfigAttribute(string category = null)
        {
            Category = category;
        }
    }
}
