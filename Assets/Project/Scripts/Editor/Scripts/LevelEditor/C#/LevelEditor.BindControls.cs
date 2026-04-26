using System.Collections.Generic;
using System.IO;
using System.Linq;
using SandJob.Data;
using SandJob.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Editor.LevelEditor
{
    public partial class LevelEditor
    {
        private SerializedObject settingSO;

        private void BindControls(VisualElement root)
        {

        }

        private void BindDataFields(VisualElement root)
        {

        }

        // ==========================================
        // REALTIME VALIDATION & STATS
        // ==========================================

        private bool ValidateLayoutData()
        {
            return true;
        }



    }

    // Helper extension class to easily chain class addition
    public static class UIHelpers
    {
        public static VisualElement WithClasses(this VisualElement ve, params string[] classes)
        {
            foreach (var c in classes) ve.AddToClassList(c);
            return ve;
        }
    }

}