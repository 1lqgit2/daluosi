using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Micosmo.SensorToolkit;

namespace Micosmo.SensorToolkit.Editors {

    [CustomPropertyDrawer(typeof(NavMeshMaskAttribute))]
    public class NavMeshMaskDrawer : PropertyDrawer {
        public override void OnGUI(Rect position, SerializedProperty serializedProperty, GUIContent label) {

            using (new GUILayout.HorizontalScope()) {

                position = EditorGUI.PrefixLabel(position, label);

                EditorGUI.BeginChangeCheck();

                // Unity 6 renamed this API to NavMesh.GetAreaNames(). On older versions
                // (2020.x - 2022.x) use the editor-only GameObjectUtility API instead.
#if UNITY_6000_0_OR_NEWER
                string[] areaNames = UnityEngine.AI.NavMesh.GetAreaNames();
#else
                string[] areaNames = UnityEditor.GameObjectUtility.GetNavMeshAreaNames();
#endif
                string[] completeAreaNames = new string[areaNames.Length];
                for (int i = 0; i < completeAreaNames.Length; i++) {
                    completeAreaNames[i] = string.Empty;
                }

                foreach (string name in areaNames) {
                    if (string.IsNullOrEmpty(name)) { continue; }
                    int areaIndex = UnityEngine.AI.NavMesh.GetAreaFromName(name);
                    if (areaIndex >= 0 && areaIndex < completeAreaNames.Length) {
                        completeAreaNames[areaIndex] = name;
                    }
                }

                int mask = serializedProperty.intValue;

                mask = EditorGUI.MaskField(position, mask, completeAreaNames);
                if (EditorGUI.EndChangeCheck()) {
                    serializedProperty.intValue = mask;
                }
            }
        }
    }

}