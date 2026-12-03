#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Breakwater.Combat;
[InitializeOnLoad]
public static class BreakwaterCampaignValidation
{
    const string Key="BreakwaterCampaignValidation.Running";
    static BreakwaterCampaignValidation(){EditorApplication.playModeStateChanged+=Changed;}
    public static void Run()
    {
        // Every verification starts fresh and never reads the player's campaign.
        string path=System.IO.Path.GetFullPath("Logs/campaign-validation-save.json");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        if(System.IO.File.Exists(path))System.IO.File.Delete(path);
        SessionState.SetBool(Key,true);
        EditorSceneManager.OpenScene("Assets/Breakwater/Breakwater_Campaign.unity");
        EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.ExitingEditMode||state==PlayModeStateChange.EnteredPlayMode)
            CombatGameManager.ValidationSavePath=System.IO.Path.GetFullPath("Logs/campaign-validation-save.json");
        if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=Verify;
    }
    static void Verify()
    {
        int result=0;
        try{UnityEngine.Object.FindFirstObjectByType<CombatGameManager>().ValidateCampaign();}
        catch(Exception e){Debug.LogException(e);result=1;}
        SessionState.SetBool(Key,false);EditorApplication.Exit(result);
    }
}
#endif
