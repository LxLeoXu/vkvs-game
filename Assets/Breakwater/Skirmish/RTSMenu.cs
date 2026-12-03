using UnityEngine;
using UnityEngine.SceneManagement;
namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        enum MenuPage { None,Main,NewGame,Settings,Pause }
        MenuPage menu=MenuPage.Main,menuReturn=MenuPage.Main;
        static bool launchMatch;
        bool matchStarted,edgeScrolling=true,fullscreen;
        float panSpeed=1,wheelSensitivity=4,masterVolume=1;
        int difficulty=1,creditChoice=1,pendingDifficulty=1,pendingCredits=1;
        readonly int[] startingCredits={600,1200,2400};
        void LoadMenuSettings()
        {
            panSpeed=Mathf.Clamp(PlayerPrefs.GetFloat("RTS.PanSpeed",1),.5f,2);
            wheelSensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("RTS.ZoomSpeed",4),.25f,4);
            masterVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("RTS.Volume",1));
            edgeScrolling=PlayerPrefs.GetInt("RTS.EdgeScroll",1)==1;
            difficulty=Mathf.Clamp(PlayerPrefs.GetInt("RTS.Difficulty",1),0,2);
            creditChoice=Mathf.Clamp(PlayerPrefs.GetInt("RTS.StartCredits",1),0,2);
            fullscreen=PlayerPrefs.GetInt("RTS.Fullscreen",Screen.fullScreen?1:0)==1;
            AudioListener.volume=masterVolume;
            if(!Application.isEditor)Screen.fullScreen=fullscreen;
            foreach(var team in teams)team.credits=startingCredits[creditChoice];
            nextAttack=difficulty==0?100:difficulty==2?40:65;
        }
        void SaveSettings()
        {
            PlayerPrefs.SetFloat("RTS.PanSpeed",panSpeed);PlayerPrefs.SetFloat("RTS.ZoomSpeed",wheelSensitivity);
            PlayerPrefs.SetFloat("RTS.Volume",masterVolume);PlayerPrefs.SetInt("RTS.EdgeScroll",edgeScrolling?1:0);
            PlayerPrefs.SetInt("RTS.Fullscreen",fullscreen?1:0);PlayerPrefs.Save();
            AudioListener.volume=masterVolume;if(!Application.isEditor)Screen.fullScreen=fullscreen;
        }
        void OpenMenu(MenuPage page)
        {
            menu=page;placing=attackMove=rallyMode=dragging=panDragging=false;
            if(placementGhost)placementGhost.SetActive(false);
        }
        void MenuBack()
        {
            if(menu==MenuPage.Pause)menu=MenuPage.None;
            else if(menu==MenuPage.Settings){SaveSettings();menu=menuReturn;}
            else if(menu==MenuPage.NewGame)menu=menuReturn;
        }
        void BeginNewGame()
        {
            PlayerPrefs.SetInt("RTS.Difficulty",pendingDifficulty);PlayerPrefs.SetInt("RTS.StartCredits",pendingCredits);PlayerPrefs.Save();
            launchMatch=true;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path,new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
#endif
        }
        void ExitGame()
        {
            SaveSettings();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
    }
}
