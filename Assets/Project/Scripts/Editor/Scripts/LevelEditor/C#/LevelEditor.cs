using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Editor.LevelEditor
{
    public partial class LevelEditor : EditorWindow
    {
        #region Fields
        [SerializeField] private VisualTreeAsset visualTreeAsset;
        private bool hasWarnedSettingsType;
        private string currentLevelPath;
        private int currentLevelIndex = -1;
        private ListView levelList;
        private bool suppressSelectionCallback;

        #region UI References
        private VisualElement mainContent;
        private Label levelNameLabel;
        private TextField levelField;
        private FloatField scaleField;
        private Vector2Field offsetField;
        private ObjectField textureField;
        private Image texturePreview;
        private ObjectField sandDataField;
        private Button addButton;
        private Button saveButton;
        private Button deleteButton;
        private Button bakeButton;
        private Button playButton;

        // Sand Stats UI (Read-Only)
        private VisualElement sandStatsSection;
        private Label totalParticlesLabel;
        private ScrollView colorStatsRoot;

        // Validation UI
        private HelpBox validationWarning;
        private ToolbarSearchField searchLevelField;

        // Tray Layout UI
        private ObjectField trayLayoutDataField;
        private FloatField trayLayoutScaleField;
        private ScriptableObject colorProfileAsset;
        private IntegerField maxColumnsField;
        private IntegerField ballsPerRowField;
        private VisualElement trayColumnsRoot;
        private VisualElement gatesRoot;

        private Button createTrayLayoutButton;
        private Button syncTrayLayoutButton;
        private Button autoGenerateTrayButton;
        private Button addColumnButton;
        private Button addGateButton;

        // State Caching for UX
        private Dictionary<string, bool> foldoutStates = new Dictionary<string, bool>();
        #endregion
        #endregion

        #region Unity Lifecycle / Entry
        [MenuItem("Window/Level Editor")]
        public static void GetWindow() => GetWindow<global::Editor.LevelEditor.LevelEditor>("Level Editor");

        private VisualElement CreateContent()
        {
            var template = visualTreeAsset.Instantiate();

            template.style.flexGrow = 1;
            template.name = "main-content";
            template.style.display = DisplayStyle.None;

            CacheUI(template);
            BindControls(template);

            return template;
        }

        private void CacheUI(VisualElement root)
        {
            mainContent = root.Q<VisualElement>("main-content");
            levelNameLabel = root.Q<Label>("level-name");
            levelField = root.Q<TextField>("level-field");
            scaleField = root.Q<FloatField>("scale-field");
            offsetField = root.Q<Vector2Field>("offset-field");
            textureField = root.Q<ObjectField>("texture-field");
            texturePreview = root.Q<Image>("texture-preview");
            sandDataField = root.Q<ObjectField>("sand-data-field");

            // Stats UI
            sandStatsSection = root.Q<VisualElement>("sand-stats-section");
            totalParticlesLabel = root.Q<Label>("total-particles-label");
            colorStatsRoot = root.Q<ScrollView>("color-stats-root");

            addButton = root.Q<Button>("btn-add");
            saveButton = root.Q<Button>("btn-save");
            deleteButton = root.Q<Button>("btn-delete");
            bakeButton = root.Q<Button>("btn-bake");
            playButton = root.Q<Button>("btn-play");

            levelList = root.Q<ListView>("level-list");
            searchLevelField = root.Q<ToolbarSearchField>("search-level-field");

            validationWarning = root.Q<HelpBox>("validation-warning");

            trayLayoutDataField = root.Q<ObjectField>("tray-layout-data-field");
            trayLayoutScaleField = root.Q<FloatField>("tray-layout-scale-field");
            maxColumnsField = root.Q<IntegerField>("max-columns-field");
            ballsPerRowField = root.Q<IntegerField>("balls-per-row-field");
            trayColumnsRoot = root.Q<VisualElement>("tray-columns-root");

            gatesRoot = root.Q<VisualElement>("gates-root");
            addGateButton = root.Q<Button>("btn-add-gate");

            createTrayLayoutButton = root.Q<Button>("btn-create-tray-layout");
            syncTrayLayoutButton = root.Q<Button>("btn-sync-tray-layout");
            autoGenerateTrayButton = root.Q<Button>("btn-auto-generate-tray");
            addColumnButton = root.Q<Button>("btn-add-column");

        }

        #endregion

        #region UI Setup

        #endregion

        #region UI <-> Data Sync


        #endregion

        #region Internal Helpers

        #endregion

    }
}