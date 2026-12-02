using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Breakwater.Combat;
public static class BreakwaterCombatMenu
{
    [MenuItem("Breakwater/Open Combat Prototype",false,3)]
    public static void Open()
    {
        if(EditorApplication.isPlaying){Debug.Log("Stop Play before opening the combat scene.");return;}
        if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/Breakwater/Combat/Breakwater_Combat_Prototype.unity");
    }
    [MenuItem("Breakwater/Test Combat Systems",false,4)]
    public static void Test()
    {
        var game=Object.FindFirstObjectByType<CombatGameManager>();
        if(!EditorApplication.isPlaying||!game||game.campaignMode){Debug.LogWarning("Open Combat Prototype and press Play first. Tests cannot run in the campaign.");return;}
        if(!game.Testing)game.StartCoroutine(game.SmokeTests());
    }
}
