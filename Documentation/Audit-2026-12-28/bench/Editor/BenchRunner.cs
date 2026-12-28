using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class BenchRunner {
  static T A<T>(string p) where T:Object { var a=AssetDatabase.LoadAssetAtPath<T>(p); if(a==null) Debug.LogError("BENCH missing "+p); return a; }
  public static void Run() {
    EditorSettings.enterPlayModeOptionsEnabled=false;
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    var cam=new GameObject("Cam",typeof(Camera)); cam.tag="MainCamera"; cam.transform.position=new Vector3(0,0,-10); cam.GetComponent<Camera>().orthographic=true;
    var d=new GameObject("Bench").AddComponent<BenchDriver>(); const string P="Assets/_Project/";
    d.energy=A<GameObject>(P+"Prefabs/Managers/Energy&Tick.prefab"); d.pool=A<GameObject>(P+"Prefabs/Managers/BallPoolManager.prefab");
    d.zone=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("ZONE t:Prefab")[0]));
    d.save=A<GameObject>(P+"Prefabs/Managers/SaveManager.prefab"); d.craft=A<GameObject>(P+"Prefabs/Managers/CraftingManager.prefab");
    d.gen=A<GameObject>(P+"Prefabs/Machines/GeneratorMachine.prefab"); d.click=A<GameObject>(P+"Prefabs/Machines/ClickMachine.prefab");
    d.red=A<BallDataSO>(P+"Scripts/Entities/Balls/SO_Datas/RedBallSO.asset"); d.yellow=A<BallDataSO>(P+"Scripts/Entities/Balls/SO_Datas/YellowBallSO.asset");
    d.blue=A<BallDataSO>(P+"Scripts/Entities/Balls/SO_Datas/BlueBallSO.asset");
    d.bumper=A<GameObject>(P+"Prefabs/Machines/Bumper.prefab"); d.bumperRecipe=A<CraftRecipeSO>(P+"Scripts/Data/CraftData/Bumper.asset");
    Debug.Log("BENCH codeOptimization "+UnityEditor.Compilation.CompilationPipeline.codeOptimization);
    EditorApplication.EnterPlaymode();
  }
}
