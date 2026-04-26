using UnityEngine;
using UnityEditor;
using MCP.SandFramework.Runtime.Core;
using MCP.SandFramework.Runtime;
using System.IO;

namespace MCP.SandFramework.Editor.Setup
{
    [CustomEditor(typeof(SandSimulationController))]
    public class SandSimulationAutoSetup : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            SandSimulationController controller = (SandSimulationController)target;

            bool isValid = SandSimulationValidator.Validate(controller, out string errorMessage);

            if (!isValid)
            {
                EditorGUILayout.HelpBox(errorMessage, MessageType.Error);

                if (GUILayout.Button("Full Setup Simulation", GUILayout.Height(30)))
                {
                    AutoSetup(controller);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Simulation Setup is Valid.", MessageType.Info);
            }

            EditorGUILayout.Space();

            // Draw default inspector
            DrawDefaultInspector();
        }

        private void AutoSetup(SandSimulationController controller)
        {
            Undo.RecordObject(controller.gameObject, "Auto Setup Sand Simulation");

            // 1. Add MeshCollider if missing
            MeshCollider mc = controller.GetComponent<MeshCollider>();
            if (mc == null)
            {
                mc = Undo.AddComponent<MeshCollider>(controller.gameObject);
            }

            // 2. Assign Display Renderer if missing
            if (controller.DisplayRenderer == null)
            {
                MeshRenderer mr = controller.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    SerializedObject so = new SerializedObject(controller);
                    so.FindProperty("displayRenderer").objectReferenceValue = mr;
                    so.ApplyModifiedProperties();
                }
            }

            // 3. Assign Default Settings if missing
            if (controller.Settings == null)
            {
                string settingsPath = "Assets/MCP/SandFramework/Resources/DefaultSimulationSettings.asset";
                SimulationSettings defaultSettings = AssetDatabase.LoadAssetAtPath<SimulationSettings>(settingsPath);
                
                if (defaultSettings == null)
                {
                    if (!Directory.Exists("Assets/MCP/SandFramework/Resources"))
                    {
                        Directory.CreateDirectory("Assets/MCP/SandFramework/Resources");
                    }
                    defaultSettings = ScriptableObject.CreateInstance<SimulationSettings>();
                    AssetDatabase.CreateAsset(defaultSettings, settingsPath);
                    AssetDatabase.SaveAssets();
                }

                SerializedObject so = new SerializedObject(controller);
                so.FindProperty("settings").objectReferenceValue = defaultSettings;
                so.ApplyModifiedProperties();
            }

            // 4. Force Mesh Readable if possible
            if (controller.DisplayRenderer != null)
            {
                MeshFilter mf = controller.DisplayRenderer.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && !mf.sharedMesh.isReadable)
                {
                    string assetPath = AssetDatabase.GetAssetPath(mf.sharedMesh);
                    if (!string.IsNullOrEmpty(assetPath))
                    {
                        ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                        if (importer != null)
                        {
                            importer.isReadable = true;
                            importer.SaveAndReimport();
                        }
                    }
                }
            }

            // Add Runtime Stats Provider if missing
            if (controller.GetComponent<SandRuntimeStatsProvider>() == null)
            {
                Undo.AddComponent<SandRuntimeStatsProvider>(controller.gameObject);
            }

            EditorUtility.SetDirty(controller.gameObject);
            Debug.Log("[SandSimulationAutoSetup] Auto Setup Complete!");
        }
    }
}
