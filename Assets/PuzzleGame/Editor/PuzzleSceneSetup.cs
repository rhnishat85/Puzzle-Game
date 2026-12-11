using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Unity menu: Tools > Puzzle Game > Setup Scene
// Adds the LevelManager to the scene. The levels are built automatically when you press Play.
public static class PuzzleSceneSetup
{
    [MenuItem("Tools/Puzzle Game/Setup Scene")]
    public static void Setup()
    {
        // Remove the level from the old version of this game, if it is still in the scene.
        var old = GameObject.Find("PuzzleLevel");
        if (old != null) Undo.DestroyObjectImmediate(old);

#if UNITY_2023_1_OR_NEWER
        var existing = Object.FindFirstObjectByType<LevelManager>();
#else
        var existing = Object.FindObjectOfType<LevelManager>();
#endif
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            Debug.Log("Box Quest is already set up. Press Play!");
            return;
        }

        var go = new GameObject("Game");
        go.AddComponent<LevelManager>();
        Undo.RegisterCreatedObjectUndo(go, "Setup Box Quest");
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Box Quest is ready! Save the scene (Ctrl+S) and press Play.");
    }
}
