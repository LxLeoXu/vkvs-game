using UnityEditor;
using UnityEditor.SceneManagement;
public static class NavalBaseMenu {
 [MenuItem("Breakwater/Open Naval Base",false,2)] public static void Open(){if(EditorApplication.isPlaying)return;if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/Breakwater/NavalBase/Breakwater_Naval_Base.unity");}
}
