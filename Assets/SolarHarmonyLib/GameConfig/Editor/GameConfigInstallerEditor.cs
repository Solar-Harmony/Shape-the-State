using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArtificeToolkit.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace SolarHarmony.Config
{
    [CustomEditor(typeof(GameConfigInstaller))]
    public class GameConfigInstallerEditor : UnityEditor.Editor
    {
        private const string RecentKeyPrefix = "GameConfig.Recent.";

        private const float MinBoxWidth = 300f;
        private const float MaxBoxWidth = 760f;
        private const float BoxGap = 8f;
        private const float ContainerPadding = 2f;

        private static readonly Color BoxBackground = new(0.16f, 0.16f, 0.18f, 1f);
        private static readonly Color BoxBorder = new(0.29f, 0.29f, 0.32f, 1f);
        private static readonly Color ChipIdle = new(0.22f, 0.22f, 0.25f, 1f);
        private static readonly Color ChipActive = new(0.36f, 0.56f, 0.86f, 1f);

        private VisualElement _contentContainer;
        private VisualElement _root;
        private VisualElement _categoryBar;
        private readonly List<ConfigUIElement> _configElements = new();
        private ArtificeDrawer _drawer;
        private string _lastSignature = "";
        private string _lastRecencyOrder = "";
        private string _searchQuery = "";
        private string _activeCategory;
        private float _lastContainerWidth;
        private readonly HashSet<int> _dirtyInstances = new();
        private readonly HashSet<VisualElement> _fixedFields = new();

        // Stone-masonry layout state (measured variable widths + skyline packing).
        private enum LayoutStep { Idle, MeasureNatural, AssignWidths, Pack }
        private LayoutStep _layoutStep = LayoutStep.Idle;
        private bool _layoutDirty;
        private bool _stepScheduled;

        private class ConfigUIElement
        {
            public ScriptableObject Config;
            public SerializedObject SerializedObject;
            public GroupBox Box;
            public string Category;
            public int Order;
            public float AssignedWidth;
            public float AssignedHeight;
            public bool NeedsWidthRemap = true;
            public readonly List<PropertyUIElement> Properties = new();
        }

        private class PropertyUIElement
        {
            public VisualElement Container;
            public string Name;
        }

        public override VisualElement CreateInspectorGUI()
        {
            _drawer?.Dispose();
            _drawer = new ArtificeDrawer();

            var root = new VisualElement();
            _root = root;

            var header = new VisualElement
            {
                style =
                {
                    backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f)),
                    paddingTop = 5,
                    paddingBottom = 8,
                    paddingLeft = 20,
                    paddingRight = 20,
                    marginLeft = -20,
                    marginRight = -20,
                    marginTop = -5,
                    marginBottom = 8
                }
            };

            var searchField = new ToolbarSearchField();
            searchField.style.flexGrow = 1;
            searchField.RegisterValueChangedCallback(evt =>
            {
                _searchQuery = evt.newValue;
                ApplyFilters();
            });
            header.Add(searchField);

            _categoryBar = new VisualElement
            {
                style =
                {
                    flexDirection = FlexDirection.Row,
                    flexWrap = UnityEngine.UIElements.Wrap.Wrap,
                    marginTop = 6,
                }
            };
            header.Add(_categoryBar);

            root.Add(header);

            _contentContainer = new VisualElement
            {
                style =
                {
                    position = Position.Relative,
                    width = Length.Percent(100),
                    overflow = Overflow.Visible,
                    paddingLeft = ContainerPadding,
                    paddingRight = ContainerPadding
                }
            };
            _contentContainer.RegisterCallback<GeometryChangedEvent>(OnContainerGeometry);
            root.Add(_contentContainer);

            BuildConfigs();

            // Fix field layout once the tree is attached/laid out (PropertyField internals
            // are created lazily on bind, so they only exist after the first layout pass).
            root.schedule.Execute(() => FixFieldLayouts()).ExecuteLater(0);

            // Keep in sync when GameConfigSync adds/removes references without touching
            // this inspector, and repack when recency order changes after an edit.
            root.schedule.Execute(() =>
            {
                string signature = ConfigSignature();
                if (signature != _lastSignature)
                {
                    _lastSignature = signature;
                    BuildConfigs();
                    return;
                }
                DetectUsage();
                if (RecencyOrderChanged() && !IsAnyInputFocused())
                    RequestLayout();
                // Fallback driver in case a scheduled step was dropped.
                if (_layoutDirty)
                    StepLayout();
            }).Every(500);

            return root;
        }

        private string ConfigSignature()
        {
            var configs = (target as GameConfigInstaller)?.Configs;
            if (configs == null)
                return "";
            return string.Join(",", configs.Select(c =>
            {
                if (c == null)
                    return "null";
                return AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(c));
            }));
        }

        private bool IsAnyInputFocused()
        {
            return _contentContainer?.focusController?.focusedElement != null;
        }

        // ---- Recency -------------------------------------------------------------

        private static long GetRecentTicks(ScriptableObject config)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(config));
            if (string.IsNullOrEmpty(guid))
                return 0;
            return long.TryParse(EditorPrefs.GetString(RecentKeyPrefix + guid, ""), out var ticks) ? ticks : 0;
        }

        private static void MarkUsed(ScriptableObject config)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(config));
            if (string.IsNullOrEmpty(guid))
                return;
            EditorPrefs.SetString(RecentKeyPrefix + guid, DateTime.UtcNow.Ticks.ToString());
        }

        private void DetectUsage()
        {
            foreach (var e in _configElements)
            {
                bool dirty = EditorUtility.IsDirty(e.Config);
                int id = e.Config.GetInstanceID();
                if (dirty && !_dirtyInstances.Contains(id))
                    MarkUsed(e.Config);
                if (dirty)
                    _dirtyInstances.Add(id);
                else
                    _dirtyInstances.Remove(id);
            }
        }

        private bool RecencyOrderChanged()
        {
            string order = string.Join(",", _configElements
                .OrderByDescending(e => GetRecentTicks(e.Config))
                .ThenBy(e => e.Order)
                .Select(e => e.Order));
            if (order != _lastRecencyOrder)
            {
                _lastRecencyOrder = order;
                return true;
            }
            return false;
        }

        // ---- Stone-masonry layout -----------------------------------------------
        //
        // Each config box is measured at its natural (shrink-to-fit) width, clamped to
        // [MinBoxWidth, MaxBoxWidth], then packed with a bottom-left skyline algorithm so
        // boxes of very different widths sit together as tightly as possible. Layout runs
        // in small frame-stepped phases (measure natural width -> assign widths -> pack)
        // driven by EditorApplication.delayCall so resolved sizes are always fresh.

        private void OnContainerGeometry(GeometryChangedEvent evt)
        {
            FixFieldLayouts();

            float width = evt.newRect.width;
            if (Mathf.Abs(width - _lastContainerWidth) > 1f)
            {
                _lastContainerWidth = width;
                foreach (var e in _configElements)
                    e.NeedsWidthRemap = true;
                RequestLayout();
            }
        }

        private void RequestLayout()
        {
            if (_layoutDirty || target == null)
                return;
            _layoutDirty = true;
            _layoutStep = LayoutStep.MeasureNatural;
            ScheduleStep();
        }

        private void ScheduleStep()
        {
            if (_stepScheduled || _root == null)
                return;
            _stepScheduled = true;
            // A frame between steps lets the panel lay out the previous step's changes,
            // so resolved sizes are always fresh when read.
            _root.schedule.Execute(StepLayout).ExecuteLater(16);
        }

        private void StepLayout()
        {
            _stepScheduled = false;
            if (!_layoutDirty || target == null)
            {
                _layoutDirty = false;
                _layoutStep = LayoutStep.Idle;
                return;
            }

            switch (_layoutStep)
            {
                case LayoutStep.MeasureNatural:
                    foreach (var e in _configElements)
                    {
                        if (e.Box != null && e.NeedsWidthRemap)
                            e.Box.style.width = StyleKeyword.Null;
                    }
                    _layoutStep = LayoutStep.AssignWidths;
                    ScheduleStep();
                    break;

                case LayoutStep.AssignWidths:
                    foreach (var e in _configElements)
                    {
                        if (e.Box == null)
                            continue;
                        if (e.NeedsWidthRemap)
                        {
                            float natural = e.Box.resolvedStyle.width;
                            if (natural <= 0)
                                natural = MinBoxWidth;
                            e.AssignedWidth = Mathf.Clamp(natural, MinBoxWidth, MaxBoxWidth);
                            e.Box.style.width = e.AssignedWidth;
                            e.NeedsWidthRemap = false;
                        }
                    }
                    _layoutStep = LayoutStep.Pack;
                    ScheduleStep();
                    break;

                case LayoutStep.Pack:
                    Pack();
                    _layoutDirty = false;
                    _layoutStep = LayoutStep.Idle;
                    break;
            }
        }

        private void Pack()
        {
            if (_contentContainer == null)
                return;

            float containerW = _contentContainer.resolvedStyle.width;
            if (containerW <= 0)
                return;

            var visible = _configElements
                .Where(e => e.Box != null && e.Box.style.display != DisplayStyle.None)
                .OrderByDescending(e => GetRecentTicks(e.Config))
                .ThenBy(e => e.Order)
                .ToList();

            float availW = Mathf.Max(containerW - ContainerPadding * 2f, 0f);
            if (availW <= 0 || visible.Count == 0)
            {
                _contentContainer.style.height = 0;
                return;
            }

            var skyline = new List<(float x0, float x1, float y)>();
            skyline.Add((0f, availW, 0f));
            float maxY = 0f;

            foreach (var e in visible)
            {
                float w = Mathf.Min(e.AssignedWidth, availW);
                float h = e.Box.resolvedStyle.height;
                if (h <= 0)
                    h = 40f;

                float placeW = Mathf.Min(w + BoxGap, availW);
                float placeH = h + BoxGap;

                (float x, float y) = FindPosition(skyline, placeW, availW);
                e.AssignedHeight = h;
                InsertIntoSkyline(skyline, x, placeW, y + placeH, availW);

                e.Box.style.position = Position.Absolute;
                e.Box.style.left = x;
                e.Box.style.top = y;
                e.Box.style.width = w;
                maxY = Mathf.Max(maxY, y + h);
            }

            _contentContainer.style.height = maxY;
        }

        private static (float x, float y) FindPosition(
            List<(float x0, float x1, float y)> skyline, float w, float limit)
        {
            float bestX = 0f, bestY = float.MaxValue;

            for (int i = 0; i < skyline.Count; i++)
            {
                float x0 = skyline[i].x0;
                if (x0 + w > limit + 0.01f)
                    continue;

                float endX = x0 + w;
                float maxY = 0f;
                for (int j = i; j < skyline.Count && skyline[j].x0 < endX - 0.01f; j++)
                    maxY = Mathf.Max(maxY, skyline[j].y);

                if (maxY < bestY || (Mathf.Abs(maxY - bestY) < 0.01f && x0 < bestX))
                {
                    bestY = maxY;
                    bestX = x0;
                }
            }

            if (bestY == float.MaxValue)
            {
                // Wider than the container: drop it at the current bottom.
                bestX = 0f;
                bestY = skyline.Max(s => s.y);
            }

            return (bestX, bestY);
        }

        private static void InsertIntoSkyline(
            List<(float x0, float x1, float y)> skyline, float x, float w, float newY, float limit)
        {
            float endX = x + w;
            int startIdx = -1, endIdx = -1;
            for (int i = 0; i < skyline.Count; i++)
            {
                var s = skyline[i];
                if (s.x1 > x && s.x0 < endX)
                {
                    if (startIdx < 0)
                        startIdx = i;
                    endIdx = i;
                }
            }
            if (startIdx < 0)
                return;

            var result = new List<(float x0, float x1, float y)>();
            for (int i = 0; i < startIdx; i++)
                result.Add(skyline[i]);

            var first = skyline[startIdx];
            if (first.x0 < x - 0.01f)
                result.Add((first.x0, x, first.y));

            result.Add((x, Mathf.Min(endX, limit), newY));

            var last = skyline[endIdx];
            if (last.x1 > endX + 0.01f)
                result.Add((endX, Mathf.Min(last.x1, limit), last.y));

            for (int i = endIdx + 1; i < skyline.Count; i++)
                result.Add(skyline[i]);

            skyline.Clear();
            foreach (var s in result)
            {
                if (skyline.Count > 0
                    && Mathf.Abs(skyline[^1].y - s.y) < 0.01f
                    && Mathf.Abs(skyline[^1].x1 - s.x0) < 0.01f)
                {
                    skyline[^1] = (skyline[^1].x0, s.x1, skyline[^1].y);
                }
                else
                {
                    skyline.Add(s);
                }
            }
        }

        private void OnBoxGeometryChanged(ConfigUIElement element, GroupBox box)
        {
            FixTree(box);
            if (_layoutDirty)
                return;

            float h = box.resolvedStyle.height;
            if (h > 0 && Mathf.Abs(h - element.AssignedHeight) > 0.5f)
            {
                // Content grew/shrunk (e.g. a list expanded): re-derive this box's
                // natural width so sub-inspectors take the space they need.
                element.NeedsWidthRemap = true;
                RequestLayout();
            }
        }

        // ---- Field layout fix ---------------------------------------------------
        //
        // Unity's default base-field styles are tuned for full-width inspectors and
        // misbehave in constrained boxes. Inline styles are applied deterministically
        // here; dynamic fields created later (list rows) are picked up by the box
        // geometry events. Nothing is styled from the periodic tick.

        private void FixFieldLayouts()
        {
            foreach (var element in _configElements)
                FixTree(element.Box);
        }

        private void FixTree(VisualElement root)
        {
            var stack = new Stack<VisualElement>();
            foreach (var child in root.Children())
                stack.Push(child);

            while (stack.Count > 0)
            {
                var element = stack.Pop();

                // Artifice range drawer wraps Label + Slider + value field in a
                // "main-container"; constrain it so the slider cannot overflow the box.
                if (element.name == "RangeField" && !_fixedFields.Contains(element))
                {
                    element.style.flexShrink = 1;
                    element.style.minWidth = 0;
                    element.style.maxWidth = Length.Percent(100);
                    _fixedFields.Add(element);
                }

                // Only touch fields that have not been styled yet. PropertyField internals
                // are created lazily on bind, so a field may be visited before they exist;
                // it is retried on the next geometry change until it can be styled.
                if (element.ClassListContains("unity-base-field") && !_fixedFields.Contains(element))
                {
                    if (FixBaseField(element))
                        _fixedFields.Add(element);
                }

                foreach (var child in element.Children())
                    stack.Push(child);
            }
        }

        private static bool FixBaseField(VisualElement field)
        {
            bool fixedSomething = false;
            bool isToggle = field.ClassListContains("unity-toggle");

            // The field row itself must fit its container (sliders have intrinsic widths
            // that overflow narrow boxes otherwise).
            field.style.flexShrink = 1;
            field.style.minWidth = 0;
            field.style.maxWidth = Length.Percent(100);

            var input = DirectChildOfClass(field, "unity-base-field__input");
            // Numeric text inputs (FloatField/IntegerField/...) expose an inner text
            // element; sliders must be excluded (their nested value TextField trips the
            // heuristic) so their track keeps filling the row.
            bool isNumeric = input != null &&
                !field.ClassListContains("unity-base-slider") &&
                FirstOfClass(input, "unity-text-element--inner-input-field-component") != null;

            var label = DirectChildOfClass(field, "unity-base-field__label");
            if (label != null)
            {
                label.style.flexShrink = 1;
                label.style.minWidth = 0;
                label.style.textOverflow = TextOverflow.Ellipsis;
                label.style.overflow = Overflow.Hidden;
                label.style.whiteSpace = WhiteSpace.NoWrap;

                if (isToggle)
                {
                    // Toggle keeps a natural-width label.
                    label.style.flexGrow = 0;
                    label.style.width = StyleKeyword.Null;
                    label.style.maxWidth = StyleKeyword.Null;
                }
                else
                {
                    // Everything else: the label grows to fill the row so it stays
                    // readable; only the control is sized.
                    label.style.flexGrow = 1;
                    label.style.flexBasis = 0;
                    label.style.width = StyleKeyword.Null;
                    label.style.maxWidth = StyleKeyword.Null;
                }
                fixedSomething = true;
            }

            if (input != null)
            {
                if (isToggle)
                {
                    // Toggle checkboxes must not stretch to fill the row.
                    input.style.flexGrow = 0;
                    input.style.flexShrink = 1;
                    input.style.flexBasis = StyleKeyword.Null;
                    input.style.maxWidth = StyleKeyword.Null;
                }
                else if (isNumeric)
                {
                    // Small, capped numeric input; the label keeps the rest of the row.
                    // Fixed width also makes hover content-sizing unable to shift it.
                    input.style.flexGrow = 0;
                    input.style.flexShrink = 1;
                    input.style.flexBasis = new Length(90, LengthUnit.Pixel);
                    input.style.maxWidth = new Length(130, LengthUnit.Pixel);
                    input.style.minWidth = 60;
                }
                else
                {
                    // Sliders / object fields: the control fills the remaining width.
                    input.style.flexGrow = 1;
                    input.style.flexShrink = 1;
                    input.style.flexBasis = new Length(0, LengthUnit.Pixel);
                    input.style.minWidth = 100;
                }
                fixedSomething = true;
            }

            // The internal <input>-like text element must not dictate the input's width
            // (it defaults to content min-width, which Unity's hover state exposes).
            var text = FirstOfClass(field, "unity-text-element--inner-input-field-component");
            if (text != null)
            {
                text.style.flexGrow = 1;
                text.style.flexShrink = 1;
                text.style.flexBasis = new Length(0, LengthUnit.Pixel);
                text.style.minWidth = 0;
                text.style.overflow = Overflow.Hidden;
                text.style.whiteSpace = WhiteSpace.NoWrap;
                fixedSomething = true;
            }

            return fixedSomething;
        }

        private static VisualElement FirstOfClass(VisualElement root, string className)
        {
            if (root.ClassListContains(className))
                return root;

            var stack = new Stack<VisualElement>();
            foreach (var child in root.Children())
                stack.Push(child);

            while (stack.Count > 0)
            {
                var element = stack.Pop();
                if (element.ClassListContains(className))
                    return element;
                foreach (var child in element.Children())
                    stack.Push(child);
            }

            return null;
        }

        private static VisualElement DirectChildOfClass(VisualElement root, string className)
        {
            foreach (var child in root.Children())
            {
                if (child.ClassListContains(className))
                    return child;
            }
            return null;
        }

        // ---- Build --------------------------------------------------------------

        private void BuildConfigs()
        {
            _configElements.Clear();
            _lastRecencyOrder = "";

            var configs = (target as GameConfigInstaller)?.Configs;
            if (configs != null)
            {
                int order = 0;
                foreach (var config in configs)
                {
                    if (config == null)
                        continue;

                    var element = new ConfigUIElement
                    {
                        Config = config,
                        Category = GetCategory(config.GetType()),
                        Order = order++
                    };
                    BuildBox(element);
                    _contentContainer.Add(element.Box);
                    _configElements.Add(element);
                }
            }

            BuildCategoryBar();
            ApplyFilters();
            RequestLayout();
        }

        private static string GetCategory(Type type)
        {
            return type.GetCustomAttribute<GameConfigAttribute>()?.Category;
        }

        private static string DisplayName(Type type)
        {
            string nice = ObjectNames.NicifyVariableName(type.Name);
            const string suffix = "Config";
            if (nice.EndsWith(suffix))
                nice = nice[..^suffix.Length].TrimEnd();
            return nice;
        }

        private void BuildBox(ConfigUIElement element)
        {
            var config = element.Config;

            var box = new GroupBox { text = DisplayName(config.GetType()) };
            box.AddToClassList("gameconfig-box");
            box.style.position = Position.Absolute;
            box.style.left = 0;
            box.style.top = 0;
            box.style.backgroundColor = new StyleColor(BoxBackground);
            box.style.borderTopLeftRadius = 8;
            box.style.borderTopRightRadius = 8;
            box.style.borderBottomLeftRadius = 8;
            box.style.borderBottomRightRadius = 8;
            box.style.borderTopColor = new StyleColor(BoxBorder);
            box.style.borderBottomColor = new StyleColor(BoxBorder);
            box.style.borderLeftColor = new StyleColor(BoxBorder);
            box.style.borderRightColor = new StyleColor(BoxBorder);
            box.style.borderTopWidth = 1;
            box.style.borderBottomWidth = 1;
            box.style.borderLeftWidth = 1;
            box.style.borderRightWidth = 1;
            box.style.paddingTop = 10;
            box.style.paddingBottom = 10;
            box.style.paddingLeft = 12;
            box.style.paddingRight = 12;

            box.Q<Label>().style.unityFontStyleAndWeight = FontStyle.Bold;
            box.Q<Label>().style.marginBottom = 6;
            box.RegisterCallback<MouseDownEvent>(_ =>
            {
                MarkUsed(config);
                if (!IsAnyInputFocused())
                    RequestLayout();
                EditorGUIUtility.PingObject(config);
            });

            element.Box = box;

            // Fix field layout whenever the box lays out (idempotent) and repack when the
            // box's own content size changes (e.g. an Artifice list is expanded).
            box.RegisterCallback<GeometryChangedEvent>(_ => OnBoxGeometryChanged(element, box));

            var configSo = new SerializedObject(config);
            element.SerializedObject = configSo;
            var it = configSo.GetIterator();

            // Advance past m_Script (depth 1) to reach the serialized fields.
            if (!it.NextVisible(true))
                return;

            while (it.NextVisible(false))
            {
                var propContainer = _drawer.CreatePropertyGUI(it.Copy());
                if (propContainer == null)
                    continue;

                box.Add(propContainer);
                element.Properties.Add(new PropertyUIElement
                {
                    Container = propContainer,
                    Name = it.displayName.ToLower()
                });
            }
        }

        // ---- Category badges ----------------------------------------------------

        private void BuildCategoryBar()
        {
            _categoryBar.Clear();

            var categories = _configElements
                .Select(e => e.Category)
                .Where(c => !string.IsNullOrEmpty(c))
                .Distinct()
                .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                .ToList();

            AddCategoryChip("All", null);
            foreach (var category in categories)
                AddCategoryChip(category, category);
        }

        private void AddCategoryChip(string label, string category)
        {
            var button = new Button(() =>
            {
                _activeCategory = category;
                BuildCategoryBar();
                ApplyFilters();
            })
            {
                text = label
            };

            bool active = _activeCategory == category;
            button.style.backgroundColor = new StyleColor(active ? ChipActive : ChipIdle);
            button.style.borderTopLeftRadius = 12;
            button.style.borderTopRightRadius = 12;
            button.style.borderBottomLeftRadius = 12;
            button.style.borderBottomRightRadius = 12;
            button.style.borderTopWidth = 0;
            button.style.borderBottomWidth = 0;
            button.style.borderLeftWidth = 0;
            button.style.borderRightWidth = 0;
            button.style.paddingLeft = 12;
            button.style.paddingRight = 12;
            button.style.paddingTop = 3;
            button.style.paddingBottom = 3;
            button.style.marginRight = 5;
            button.style.marginBottom = 2;
            button.style.unityFontStyleAndWeight = active ? FontStyle.Bold : FontStyle.Normal;
            button.style.color = new StyleColor(active ? Color.white : new Color(0.8f, 0.8f, 0.82f));

            _categoryBar.Add(button);
        }

        // ---- Filtering ----------------------------------------------------------

        private void ApplyFilters()
        {
            string query = _searchQuery?.ToLower() ?? "";

            foreach (var config in _configElements)
            {
                bool categoryMatch = string.IsNullOrEmpty(_activeCategory) || config.Category == _activeCategory;
                bool titleMatch = config.Box.text.ToLower().Contains(query);
                bool anyPropVisible = false;

                foreach (var prop in config.Properties)
                {
                    bool searchMatch = titleMatch || (query.Length > 0 && prop.Name.Contains(query));
                    bool visible = categoryMatch && searchMatch;
                    prop.Container.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                    if (visible)
                        anyPropVisible = true;
                }

                config.Box.style.display = categoryMatch && anyPropVisible ? DisplayStyle.Flex : DisplayStyle.None;
            }

            RequestLayout();
        }

        private void OnDisable()
        {
            _layoutDirty = false;
            _drawer?.Dispose();
            _drawer = null;
        }
    }
}
