using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace SolarHarmony.Config.Editor
{
    /// <summary>
    /// One-time migration that lifts [GameConfig] data out of the legacy monolithic
    /// [SerializeReference] list (keyed by type name) and into one ScriptableObject
    /// asset per config (keyed by script meta-GUID, robust to renames).
    ///
    /// Reads the legacy GameConfig.asset YAML directly because once the config classes
    /// become ScriptableObjects the [SerializeReference] list can no longer hold them.
    /// Run via "Solar Harmony/Game Config/Migrate Legacy Config Data".
    /// </summary>
    public static class GameConfigMigration
    {
        public const string DefaultConfigsFolder = "Assets/_ShapeTheStateAssets/Settings/Configs";

        // Absolute path to a sidecar copy of the legacy monolithic asset. If present,
        // the migration reads from here instead of the live master (whose data Unity
        // drops the moment the config classes become ScriptableObjects).
        private const string LegacySourcePath = "C:/tmp/opencode/GameConfig.legacy.asset";

        // Maps the legacy nested type name (as stored in the YAML 'class' field) to the
        // new top-level config class name.
        private static readonly Dictionary<string, string> LegacyClassToConfigName = new()
        {
            { "PlayerSkillsService/Config", "PlayerSkillsServiceConfig" },
            { "SpeechBubbleView/TypewriteConfig", "SpeechBubbleTypewriteConfig" },
            { "GameplayLoopController/Config", "GameplayLoopControllerConfig" },
            { "DailyAttributeBonusService/Config", "DailyAttributeBonusServiceConfig" },
            { "GameOutcomeManager/Config", "GameOutcomeManagerConfig" },
            { "WorldAttributesService/Config", "WorldAttributesServiceConfig" },
            { "DialogueSequencePool/Config", "DialogueSequencePoolConfig" },
            { "TimeOfDayTweenService/Config", "TimeOfDayTweenServiceConfig" }
        };

        private class LegacyNode
        {
            public string ClassName;
            public string Namespace;
            public string Assembly;
            public readonly List<string> DataLines = new();
        }

        private class FieldData
        {
            public string Name;
            public string Scalar;
            public bool IsEmptyList;
            public readonly List<Dictionary<string, string>> ListItems = new();
        }

        [MenuItem("Solar Harmony/Game Config/Migrate Legacy Config Data")]
        public static void Migrate()
        {
            var guids = AssetDatabase.FindAssets("t:GameConfigInstaller");
            if (guids.Length == 0)
            {
                Debug.LogWarning("[GameConfigMigration] No GameConfigInstaller asset found.");
                return;
            }

            EnsureFolder(DefaultConfigsFolder);

            int created = 0;
            var report = new List<string>();

            string legacySource = System.IO.File.Exists(LegacySourcePath)
                ? LegacySourcePath
                : AssetDatabase.GUIDToAssetPath(guids[0]);

            var nodes = ParseLegacy(legacySource);
            if (nodes.Count == 0)
            {
                Debug.LogWarning("[GameConfigMigration] No legacy config nodes found. Nothing to migrate.");
                return;
            }

            foreach (var node in nodes)
                {
                    if (!LegacyClassToConfigName.TryGetValue(node.ClassName, out var configName))
                    {
                        report.Add($"  - {node.ClassName}: no mapping to a [GameConfig] SO type, skipped");
                        continue;
                    }

                    var configType = FindConfigType(configName);
                    if (configType == null)
                    {
                        report.Add($"  - {node.ClassName}: no [GameConfig] type named '{configName}' found, skipped");
                        continue;
                    }

                    string assetPath = $"{DefaultConfigsFolder}/{configName}.asset";
                    if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath) != null)
                    {
                        report.Add($"  - {configName}: asset already exists, skipped");
                        continue;
                    }

                    ScriptableObject instance;
                    try
                    {
                        instance = ScriptableObject.CreateInstance(configType);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[GameConfigMigration] Failed to create instance of {configType}: {e.Message}");
                        continue;
                    }

                    int fieldsApplied = ApplyData(instance, node.DataLines);
                    AssetDatabase.CreateAsset(instance, assetPath);
                    report.Add($"  - {configName}: created {assetPath} ({fieldsApplied} field(s) applied)");
                    created++;
                }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[GameConfigMigration] Done. Created {created} config asset(s).\n" + string.Join("\n", report));
        }
        private static Type FindConfigType(string typeName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                foreach (var type in assembly.GetTypes())
                {
                    if (type.Name != typeName || type.IsAbstract)
                        continue;
                    if (type.GetCustomAttribute<GameConfigAttribute>() != null)
                        return type;
                }
            }
            return null;
        }

        private static List<LegacyNode> ParseLegacy(string assetPath)
        {
            var nodes = new List<LegacyNode>();
            var lines = System.IO.File.ReadAllLines(assetPath);

            int refIdx = Array.FindIndex(lines, l => l.Trim() == "references:");
            if (refIdx < 0) return nodes;
            int ridIdx = Array.FindIndex(lines, refIdx, l => l.Trim() == "RefIds:");
            if (ridIdx < 0) return nodes;

            LegacyNode current = null;
            for (int i = ridIdx + 1; i < lines.Length; i++)
            {
                var line = lines[i];
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.TrimStart().StartsWith("- rid:"))
                {
                    current = new LegacyNode();
                    nodes.Add(current);
                }
                else if (current != null)
                {
                    var trimmed = line.TrimStart();
                    if (trimmed.StartsWith("type: {"))
                    {
                        ParseTypeHeader(current, trimmed);
                    }
                    else if (trimmed == "data:")
                    {
                        // nothing; subsequent lines are data content
                    }
                    else
                    {
                        current.DataLines.Add(line);
                    }
                }
            }

            return nodes;
        }

        private static void ParseTypeHeader(LegacyNode node, string line)
        {
            var inner = line.Substring("type: {".Length).TrimEnd('}');
            foreach (var kv in inner.Split(','))
            {
                var parts = kv.Split(new[] { ':' }, 2);
                if (parts.Length != 2) continue;
                var key = parts[0].Trim();
                var value = parts[1].Trim();
                switch (key)
                {
                    case "class": node.ClassName = value; break;
                    case "ns": node.Namespace = value; break;
                    case "asm": node.Assembly = value; break;
                }
            }
        }

        private static int ApplyData(ScriptableObject instance, List<string> dataLines)
        {
            var fields = ParseDataLines(dataLines);
            int applied = 0;
            var type = instance.GetType();

            foreach (var fd in fields)
            {
                var field = type.GetField(fd.Name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (field == null)
                {
                    Debug.LogWarning($"[GameConfigMigration] Field '{type.Name}.{fd.Name}' not found, skipped");
                    continue;
                }

                try
                {
                    if (fd.IsEmptyList)
                    {
                        applied++;
                        continue;
                    }

                    if (fd.Scalar != null)
                    {
                        field.SetValue(instance, ConvertValue(field.FieldType, fd.Scalar));
                        applied++;
                        continue;
                    }

                    if (fd.ListItems.Count > 0)
                    {
                        var list = field.GetValue(instance) as IList;
                        if (list == null)
                        {
                            list = (IList)Activator.CreateInstance(field.FieldType);
                            field.SetValue(instance, list);
                        }

                        var elementType = list.GetType().GetGenericArguments()[0];
                        foreach (var item in fd.ListItems)
                        {
                            var element = Activator.CreateInstance(elementType);
                            foreach (var kv in item)
                            {
                                var elementField = elementType.GetField(kv.Key, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                                if (elementField == null) continue;

                                var value = kv.Value;
                                if (value.StartsWith("{fileID:"))
                                {
                                    var guid = Regex.Match(value, @"guid: ([0-9a-fA-F]+)").Groups[1].Value;
                                    if (string.IsNullOrEmpty(guid))
                                        continue;
                                    var objectPath = AssetDatabase.GUIDToAssetPath(guid);
                                    var obj = AssetDatabase.LoadAssetAtPath(objectPath, elementField.FieldType);
                                    elementField.SetValue(element, obj);
                                }
                                else
                                {
                                    elementField.SetValue(element, ConvertValue(elementField.FieldType, value));
                                }
                            }
                            list.Add(element);
                        }
                        applied++;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[GameConfigMigration] Failed to apply field {type.Name}.{fd.Name}: {e.Message}");
                }
            }

            return applied;
        }

        private static List<FieldData> ParseDataLines(List<string> dataLines)
        {
            var fields = new List<FieldData>();
            var scalarPattern = new Regex(@"^\s{8}([A-Za-z_]\w*):\s?(.*)$");
            var listItemPattern = new Regex(@"^\s{8}-\s?(.*)$");
            var continuationPattern = new Regex(@"^\s{10}(.+)$");

            FieldData currentField = null;
            Dictionary<string, string> currentItem = null;

            foreach (var line in dataLines)
            {
                var scalarMatch = scalarPattern.Match(line);
                var itemMatch = listItemPattern.Match(line);
                var continuationMatch = continuationPattern.Match(line);

                if (scalarMatch.Success)
                {
                    var name = scalarMatch.Groups[1].Value;
                    var payload = scalarMatch.Groups[2].Value;
                    if (payload == "[]")
                    {
                        currentField = new FieldData { Name = name, IsEmptyList = true };
                        currentItem = null;
                        fields.Add(currentField);
                    }
                    else if (payload.Length == 0)
                    {
                        currentField = new FieldData { Name = name };
                        currentItem = null;
                        fields.Add(currentField);
                    }
                    else
                    {
                        currentField = new FieldData { Name = name, Scalar = payload };
                        currentItem = null;
                        fields.Add(currentField);
                    }
                }
                else if (itemMatch.Success)
                {
                    if (currentField == null)
                        currentField = new FieldData { Name = "?" };
                    currentItem = new Dictionary<string, string>();
                    currentField.ListItems.Add(currentItem);
                    AddKeyValue(currentItem, itemMatch.Groups[1].Value);
                }
                else if (continuationMatch.Success && currentItem != null)
                {
                    AddKeyValue(currentItem, continuationMatch.Groups[1].Value);
                }
            }

            return fields;
        }

        private static void AddKeyValue(Dictionary<string, string> item, string raw)
        {
            var parts = raw.Split(new[] { ':' }, 2);
            if (parts.Length != 2) return;
            item[parts[0].Trim()] = parts[1].Trim();
        }

        private static object ConvertValue(Type targetType, string raw)
        {
            if (targetType == typeof(bool))
                return raw == "1" || raw.Equals("true", StringComparison.OrdinalIgnoreCase);
            if (targetType == typeof(int))
                return int.Parse(raw, CultureInfo.InvariantCulture);
            if (targetType == typeof(float))
                return float.Parse(raw, CultureInfo.InvariantCulture);
            if (targetType == typeof(string))
                return raw;
            if (targetType.IsEnum)
                return Enum.Parse(targetType, raw);
            return Convert.ChangeType(raw, targetType, CultureInfo.InvariantCulture);
        }

        internal static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            int lastSlash = folderPath.LastIndexOf('/');
            string parent = folderPath.Substring(0, lastSlash);
            string leaf = folderPath.Substring(lastSlash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
