using UnityEditor;
using UnityEngine;

namespace MCP.SandFramework.Editor
{
    public static class SandBakePathSelector
    {
        public static string SelectFolder(string currentPath)
        {
            string startFolder = "Assets";
            if (!string.IsNullOrEmpty(currentPath) && AssetDatabase.IsValidFolder(currentPath))
            {
                startFolder = currentPath;
            }

            string path = EditorUtility.OpenFolderPanel("Select Output Folder", startFolder, "");
            
            if (string.IsNullOrEmpty(path))
                return currentPath;

            // Convert absolute path to relative Asset path
            if (path.StartsWith(Application.dataPath))
            {
                path = "Assets" + path.Substring(Application.dataPath.Length);
            }
            else
            {
                EditorUtility.DisplayDialog("Invalid Path", "Please select a folder inside the project's Assets directory.", "OK");
                return currentPath;
            }

            return path;
        }

        public static string ResolveOutputPath(string desiredPath)
        {
            if (!AssetDatabase.LoadMainAssetAtPath(desiredPath))
            {
                return desiredPath;
            }

            int choice = EditorUtility.DisplayDialogComplex(
                "SandDataAsset already exists",
                $"Asset already exists at:\n{desiredPath}\n\nChoose what you want to do:",
                "Replace",
                "Cancel",
                "Create New");

            if (choice == 0)
            {
                AssetDatabase.DeleteAsset(desiredPath);
                return desiredPath;
            }

            if (choice == 2)
            {
                return AssetDatabase.GenerateUniqueAssetPath(desiredPath);
            }

            return string.Empty;
        }
    }
}


