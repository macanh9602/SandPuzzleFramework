using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using MCP.SandFramework.Editor;
using System.Collections.Generic;
using MCP.SandFramework.Runtime;
using System.IO;

namespace MCP.SandFramework.Editor
{
    public class SandBakeEditorWindow : EditorWindow
    {
        [SerializeField] private VisualTreeAsset visualTreeAsset;
        [SerializeField] private StyleSheet styleSheetAsset;

        private SandBakeStatsViewModel viewModel;
        private SandBakePreviewController previewController;
        private SandBakeImportHelper importHelper;

        // UI Elements
        private Image previewImage;
        private ObjectField sourceTextureField;
        private ObjectField presetField;
        private TextField outputFolderField;
        private TextField outputNameField;

        private VisualElement validationSection;
        private VisualElement warningsContainer;
        private Button btnAutoFix;

        private Label statParticles;
        private Label statMemory;
        private Label statGrid;
        private ScrollView colorStatsList;

        private Button btnBake;
        private Button btnCreatePreset;
        private Button btnBrowseFolder;

        // Zoom/Scroll
        private ScrollView previewScroll;
        private float currentZoom = 1f;

        private ResourceAsset<SandBakePresetProfile> defaultPresetAsset = new ResourceAsset<SandBakePresetProfile>("DefaultBakePreset");

        [MenuItem("Tools/SandJob/Sand Bake Tool (UI Toolkit)")]
        public static void ShowWindow()
        {
            SandBakeEditorWindow wnd = GetWindow<SandBakeEditorWindow>("Sand Bake Tool");
            wnd.minSize = new Vector2(800, 600);
        }

        private void OnEnable()
        {
            viewModel = new SandBakeStatsViewModel();
            previewController = new SandBakePreviewController(viewModel);
            importHelper = new SandBakeImportHelper();

            EnsureDefaultPresetExists();
        }

        private void EnsureDefaultPresetExists()
        {
            if (defaultPresetAsset.Value == null)
            {
                string resourcesPath = "Assets/MCP/SandFramework/Resources";
                if (!Directory.Exists(resourcesPath))
                {
                    Directory.CreateDirectory(resourcesPath);
                }

                SandBakePresetProfile defaultProfile = ScriptableObject.CreateInstance<SandBakePresetProfile>();
                AssetDatabase.CreateAsset(defaultProfile, $"{resourcesPath}/DefaultBakePreset.asset");
                AssetDatabase.SaveAssets();
                Debug.Log("[Sand Bake Tool] Created missing DefaultBakePreset in Resources folder.");
            }
        }

        private void OnDisable()
        {
            if (previewController != null)
            {
                previewController.Dispose();
            }
        }

        public void CreateGUI()
        {
            VisualElement root = rootVisualElement;

            // Use hardcoded path if asset fields aren't set in Inspector
            if (visualTreeAsset == null)
            {
                visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/MCP/SandFramework/Editor/BakeTool/UXML/SandBakeEditorWindow.uxml");
            }
            if (styleSheetAsset == null)
            {
                styleSheetAsset = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/MCP/SandFramework/Editor/BakeTool/USS/SandBakeEditorWindow.uss");
            }

            if (visualTreeAsset != null)
            {
                visualTreeAsset.CloneTree(root);
            }
            else
            {
                root.Add(new Label("Failed to load UXML. Check paths."));
                return;
            }

            if (styleSheetAsset != null)
            {
                root.styleSheets.Add(styleSheetAsset);
            }

            BindElements(root);
            RegisterCallbacks();

            if (presetField.value == null)
            {
                presetField.value = defaultPresetAsset.Value;
            }

            RefreshPreview();
        }

        private void BindElements(VisualElement root)
        {
            previewImage = root.Q<Image>("texture-preview");
            previewScroll = root.Q<ScrollView>("preview-scroll");

            sourceTextureField = root.Q<ObjectField>("source-texture-field");
            presetField = root.Q<ObjectField>("preset-field");

            outputFolderField = root.Q<TextField>("output-folder-field");
            outputNameField = root.Q<TextField>("output-name-field");

            validationSection = root.Q<VisualElement>("validation-section");
            warningsContainer = root.Q<VisualElement>("warnings-container");
            btnAutoFix = root.Q<Button>("btn-auto-fix");

            statParticles = root.Q<Label>("stat-particles");
            statMemory = root.Q<Label>("stat-memory");
            statGrid = root.Q<Label>("stat-grid");
            colorStatsList = root.Q<ScrollView>("color-stats-list");

            btnBake = root.Q<Button>("btn-bake");
            btnCreatePreset = root.Q<Button>("btn-create-preset");
            btnBrowseFolder = root.Q<Button>("btn-browse-folder");

            var btnZoomIn = root.Q<Button>("btn-zoom-in");
            var btnZoomOut = root.Q<Button>("btn-zoom-out");
            var btnFit = root.Q<Button>("btn-fit");

            btnZoomIn.clicked += () => { currentZoom *= 1.2f; ApplyZoom(); };
            btnZoomOut.clicked += () => { currentZoom /= 1.2f; ApplyZoom(); };
            btnFit.clicked += () => { currentZoom = 1f; ApplyZoom(); };

            // Set defaults
            outputFolderField.value = "Assets/MCP/SandFramework/Samples/Data";
            outputNameField.value = "Test";
        }

        private void RegisterCallbacks()
        {
            sourceTextureField.RegisterValueChangedCallback(evt =>
            {
                OnSettingsChanged();
            });

            presetField.RegisterValueChangedCallback(evt =>
            {
                OnSettingsChanged();
            });

            btnCreatePreset.clicked += CreateDefaultPreset;
            btnAutoFix.clicked += OnAutoFixClicked;
            btnBrowseFolder.clicked += OnBrowseFolder;
            btnBake.clicked += OnBakeClicked;

            // Detect changes in Preset fields if user selects the preset in project
            Undo.undoRedoPerformed += RefreshPreview;
        }

        private void OnSettingsChanged()
        {
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            Texture2D source = sourceTextureField.value as Texture2D;
            SandBakePresetProfile preset = presetField.value as SandBakePresetProfile;

            previewController.UpdatePreview(source, preset);
            UpdateUIFromViewModel();
        }

        private void UpdateUIFromViewModel()
        {
            // Update Stats
            statParticles.text = $"Total Particles: {viewModel.TotalParticles}";
            statMemory.text = $"Est. Memory: {viewModel.MemoryEstimatedKB} KB";
            statGrid.text = $"Grid Size: {viewModel.DimensionsWidth} x {viewModel.DimensionsHeight}";

            // Update Validation
            warningsContainer.Clear();
            if (viewModel.Warnings.Count > 0)
            {
                validationSection.RemoveFromClassList("hidden-element");
                bool hasFixable = false;
                foreach (var w in viewModel.Warnings)
                {
                    Label l = new Label("- " + w.Message);
                    l.style.color = w.Type == MessageType.Error ? Color.red : new Color(1f, 0.8f, 0f);
                    warningsContainer.Add(l);
                    if (w.IsFixable) hasFixable = true;
                }

                btnAutoFix.style.display = hasFixable ? DisplayStyle.Flex : DisplayStyle.None;
            }
            else
            {
                validationSection.AddToClassList("hidden-element");
            }

            // Update Color Stats List
            colorStatsList.Clear();
            foreach (var stat in viewModel.ColorStats)
            {
                VisualElement row = new VisualElement();
                row.AddToClassList("color-row");

                VisualElement swatch = new VisualElement();
                swatch.AddToClassList("color-swatch");
                swatch.style.backgroundColor = new StyleColor((Color)stat.color);
                Label label = new Label($"{stat.HexCode} | Count: {stat.count} | {stat.percentage:F1}%");

                row.Add(swatch);
                row.Add(label);
                colorStatsList.Add(row);
            }

            // Update Preview Image
            if (viewModel.PreviewTexture != null)
            {
                previewImage.image = viewModel.PreviewTexture;
            }
            else
            {
                previewImage.image = viewModel.SourceTexture; // fallback to raw
            }

            ApplyZoom();
        }

        private void ApplyZoom()
        {
            if (previewImage.image == null) return;

            // Set explicit width/height to enable zooming inside ScrollView
            float w = previewImage.image.width * currentZoom;
            float h = previewImage.image.height * currentZoom;

            // Minimum size so it fits to screen if zoom is 1
            if (currentZoom <= 1f)
            {
                previewImage.style.width = StyleKeyword.Null;
                previewImage.style.height = StyleKeyword.Null;
                previewImage.style.minWidth = new StyleLength(new Length(100, LengthUnit.Percent));
                previewImage.style.minHeight = new StyleLength(new Length(100, LengthUnit.Percent));
            }
            else
            {
                previewImage.style.width = w;
                previewImage.style.height = h;
                previewImage.style.minWidth = w;
                previewImage.style.minHeight = h;
            }
        }

        private void OnAutoFixClicked()
        {
            Texture2D source = sourceTextureField.value as Texture2D;
            if (source != null && importHelper.Attach(source))
            {
                // We use persistent=true here because the user explicitly asked to fix it.
                // We don't rollback after bake if they clicked Auto Fix.
                importHelper.ApplyFixes(true);
                RefreshPreview();
            }
        }

        private void OnBrowseFolder()
        {
            string newPath = SandBakePathSelector.SelectFolder(outputFolderField.value);
            outputFolderField.value = newPath;
        }

        private void CreateDefaultPreset()
        {
            string path = EditorUtility.SaveFilePanelInProject("Create Preset Profile", "NewBakePreset", "asset", "Save preset");
            if (!string.IsNullOrEmpty(path))
            {
                var profile = ScriptableObject.CreateInstance<SandBakePresetProfile>();
                AssetDatabase.CreateAsset(profile, path);
                AssetDatabase.SaveAssets();

                presetField.value = profile;
                EditorGUIUtility.PingObject(profile);
            }
        }

        private void OnBakeClicked()
        {
            Texture2D source = sourceTextureField.value as Texture2D;
            SandBakePresetProfile preset = presetField.value as SandBakePresetProfile;

            if (source == null || preset == null)
            {
                EditorUtility.DisplayDialog("Error", "Missing Texture or Preset.", "OK");
                return;
            }

            SandBakePipeline.BakeContext ctx = new SandBakePipeline.BakeContext
            {
                sourceTexture = source,
                preset = preset,
                outputFolder = outputFolderField.value,
                outputAssetName = outputNameField.value,
                focusCreatedAsset = true
            };

            // Temporary fix for texture readable status if not persistently fixed
            bool didTemporaryFix = false;
            if (importHelper.Attach(source) && !source.isReadable)
            {
                importHelper.ApplyFixes(false); // temporary
                didTemporaryFix = true;
            }

            try
            {
                var result = SandBakePipeline.Bake(ctx);
                if (!result.Success)
                {
                    EditorUtility.DisplayDialog("Bake Failed", result.ErrorMessage, "OK");
                }
            }
            finally
            {
                if (didTemporaryFix)
                {
                    importHelper.Rollback();
                }
            }
        }
    }
}



