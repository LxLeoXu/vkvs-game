using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BreakwaterTools {
 const string ScenePath="Assets/Breakwater/Skirmish/Breakwater_Skirmish.unity";
 [MenuItem("Breakwater/Open Game",false,1)]
 public static void OpenGame(){if(EditorApplication.isPlaying){Debug.LogWarning("Stop Play mode before changing scenes.");return;}if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
 [MenuItem("Breakwater/Build Windows",false,20)]
 public static void BuildWindows(){
  if(EditorApplication.isPlaying){Debug.LogWarning("Stop Play mode before building.");return;}
  string dir=Path.GetFullPath("Builds/Breakwater-Windows");Directory.CreateDirectory(dir);
  // Referenced assets keep the custom shaders; explicitly retain procedural material shaders.
  var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
  var included=settings.FindProperty("m_AlwaysIncludedShaders");
  foreach(string name in new[]{"Universal Render Pipeline/Lit","Universal Render Pipeline/Unlit","Universal Render Pipeline/Particles/Unlit"}){var shader=Shader.Find(name);bool present=false;for(int i=0;i<included.arraySize;i++)if(included.GetArrayElementAtIndex(i).objectReferenceValue==shader)present=true;if(shader&&!present){included.InsertArrayElementAtIndex(included.arraySize);included.GetArrayElementAtIndex(included.arraySize-1).objectReferenceValue=shader;}}
  settings.ApplyModifiedProperties();
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=Path.Combine(dir,"Breakwater.exe"),target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
  Directory.CreateDirectory("Logs");File.WriteAllText("Logs/Breakwater-build-result.txt",report.summary.result+"\nErrors: "+report.summary.totalErrors+"\n"+dir);
  Debug.Log("BREAKWATER BUILD: "+report.summary.result+" - "+dir);
 }
 [MenuItem("Breakwater/Validate Integration",false,30)]
 public static void Validate(){
  string[] shaders={"Breakwater/OceanURP","Breakwater/TerrainURP","Universal Render Pipeline/Lit","Universal Render Pipeline/Unlit","Universal Render Pipeline/Particles/Unlit"};
  bool success=File.Exists(ScenePath);string result="Scene: "+success+"\n";
  foreach(string name in shaders){Shader s=Shader.Find(name);bool ok=s&&!ShaderUtil.ShaderHasError(s);success&=ok;result+=name+": "+ok+"\n";}
  var assembly=typeof(NavalGame).Assembly;result+="Game assembly: "+assembly.GetName().Name+"\n";
  Directory.CreateDirectory("Logs");File.WriteAllText("Logs/Breakwater-validation.txt",result+"PASS: "+success);Debug.Log("BREAKWATER VALIDATION\n"+result+"PASS: "+success);
 }
 [MenuItem("Breakwater/Capture Game Screenshot",false,40)]
 public static void Capture(){if(!EditorApplication.isPlaying)return;Directory.CreateDirectory("Screenshots");ScreenCapture.CaptureScreenshot(Path.GetFullPath("Screenshots/Breakwater.png"));}
}
