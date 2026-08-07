using System;

namespace SolarHarmony.Config
{
    [AttributeUsage(AttributeTargets.Class)]
    public class ServiceConfig : Attribute
    {
        /// <summary>
        /// Optional grouping label shown as a filter badge in the GameConfig inspector.
        /// </summary>
        public string Category { get; }

        public ServiceConfig(string category = null)
        {
            Category = category;
        }
    }
}
