using System;

namespace SolarHarmony.Config
{
    [AttributeUsage(AttributeTargets.Class)]
    public class ServiceConfig : Attribute
    {
        public string Category { get; } 
        public bool EditorOnly { get; }

        public ServiceConfig(string category = null, bool editorOnly = false)
        {
            Category = category;
            EditorOnly = editorOnly;
        }
    }
}
