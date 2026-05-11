using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Editor
{
    [InitializeOnLoad]
    public class PlayFromEntry
    {
        private const string MENU_NAME = "Tools/始终从 GameEntry 启动";
        private const string ENTRY_SCENE_PATH = "Assets/Scenes/GameEntry.unity";
        private const string SETTING_KEY = "PlayFromEntry_Enabled";

        static PlayFromEntry()
        {
            // 等待编辑器完成初始化后同步状态
            EditorApplication.delayCall += () =>
            {
                ApplyStartScene(IsEnabled);
            };
        }

        private static bool IsEnabled
        {
            get => EditorPrefs.GetBool(SETTING_KEY, false);
            set => EditorPrefs.SetBool(SETTING_KEY, value);
        }

        [MenuItem(MENU_NAME)]
        private static void ToggleAction()
        {
            IsEnabled = !IsEnabled;
            ApplyStartScene(IsEnabled);
            
            Debug.Log($"[PlayFromEntry] 强制启动场景功能已 {(IsEnabled ? "开启" : "关闭")}");
        }

        [MenuItem(MENU_NAME, true)]
        private static bool ToggleActionValidate()
        {
            Menu.SetChecked(MENU_NAME, IsEnabled);
            return true;
        }

        private static void ApplyStartScene(bool enabled)
        {
            if (enabled)
            {
                var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ENTRY_SCENE_PATH);
                if (sceneAsset != null)
                {
                    EditorSceneManager.playModeStartScene = sceneAsset;
                }
                else
                {
                    Debug.LogWarning($"未找到场景文件: {ENTRY_SCENE_PATH}，请检查路径是否正确。");
                    IsEnabled = false;
                    EditorSceneManager.playModeStartScene = null;
                }
            }
            else
            {
                EditorSceneManager.playModeStartScene = null;
            }
        }
    }
}
