#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Breakwater.Skirmish;
[InitializeOnLoad]
public static class SkirmishValidation
{
    const string Key="Breakwater.SkirmishValidation";
    static SkirmishValidation(){EditorApplication.playModeStateChanged+=Changed;}
    public static void Run()
    {
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Breakwater/Skirmish/Breakwater_Skirmish.unity");EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))EditorApplication.delayCall+=Verify;
    }
    static void Verify()
    {
        int result=0;
        try{Object.FindFirstObjectByType<NavalRTS>().ValidateSkirmish();}
        catch(System.Exception e){Debug.LogException(e);result=1;}
        SessionState.SetBool(Key,false);EditorApplication.Exit(result);
    }
}
#endif
