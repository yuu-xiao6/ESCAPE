using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ProtagonistSpriteSetup
{
    private const string SpriteRoot = "Assets/Art/Characters/protagonist_sprites";
    private const string AppliedPreference = "ESCAPE.ProtagonistSpriteSetup.Level01Playable.Applied";

    static ProtagonistSpriteSetup()
    {
        EditorApplication.delayCall += ApplyOnceWhenPlayableSceneIsOpen;
    }

    private static void ApplyOnceWhenPlayableSceneIsOpen()
    {
        if (EditorPrefs.GetBool(AppliedPreference, false))
            return;

        if (EditorApplication.isCompiling ||
            EditorSceneManager.GetActiveScene().path != "Assets/Scenes/Level01_Playable.unity")
            return;

        ApplyToPlayableScene();
    }

    [MenuItem("ESCAPE/角色/替换灰盒为主角序列图")]
    private static void ApplyToPlayableScene()
    {
        if (EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += ApplyToPlayableScene;
            return;
        }

        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("主角替换失败。当前场景中没有名为 Player 的对象，请先打开 Level01_Playable。");
            return;
        }

        string[] actionNames = { "idle", "walk", "run", "jump", "crouch" };
        foreach (string action in actionNames)
        {
            string folder = SpriteRoot + "/" + action;
            foreach (string path in AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                         .Select(AssetDatabase.GUIDToAssetPath)
                         .Where(path => string.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase)))
            {
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 512f;
                importer.spritePivot = new Vector2(0.5f, 0f);
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                importer.SetTextureSettings(settings);
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        Sprite[] idle = LoadFrames("idle", "idle_");
        Sprite[] walk = LoadFrames("walk", "walk_");
        Sprite[] run = LoadFrames("run", "run_");
        Sprite[] jump = LoadFrames("jump", "jump_");
        Sprite[] crouch = LoadFrames("crouch", "crouch_");
        if (idle.Length == 0 || walk.Length == 0 || run.Length == 0 || jump.Length == 0 || crouch.Length == 0)
        {
            Debug.LogError("主角替换失败。一个或多个动作目录没有正确导入的 PNG 帧。");
            return;
        }

        Transform visual = player.transform.Find("Visual");
        if (visual == null)
        {
            Debug.LogError("主角替换失败。Player 对象下找不到 Visual 子对象。");
            return;
        }

        SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
        if (renderer == null)
        {
            Debug.LogError("主角替换失败。Visual 子对象没有 SpriteRenderer。");
            return;
        }

        Undo.RecordObject(visual, "Place Protagonist Sprite");
        Undo.RecordObject(renderer, "Replace Graybox Sprite");
        visual.localScale = Vector3.one * 1.3f;
        BoxCollider2D bodyCollider = player.GetComponent<BoxCollider2D>();
        if (bodyCollider != null)
            visual.localPosition = new Vector3(0f, bodyCollider.offset.y - bodyCollider.size.y * 0.5f, 0f);

        renderer.sprite = idle[0];
        renderer.color = Color.white;
        renderer.flipX = false;

        ProtagonistSpriteSequence sequence = visual.GetComponent<ProtagonistSpriteSequence>();
        if (sequence == null)
            sequence = Undo.AddComponent<ProtagonistSpriteSequence>(visual.gameObject);

        SerializedObject serializedSequence = new SerializedObject(sequence);
        serializedSequence.FindProperty("targetRenderer").objectReferenceValue = renderer;
        SetFrames(serializedSequence, "idleFrames", idle);
        SetFrames(serializedSequence, "walkFrames", walk);
        SetFrames(serializedSequence, "runFrames", run);
        SetFrames(serializedSequence, "jumpFrames", jump);
        SetFrames(serializedSequence, "crouchFrames", crouch);
        serializedSequence.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(player.scene);
        EditorSceneManager.SaveScene(player.scene);
        EditorPrefs.SetBool(AppliedPreference, true);
        Selection.activeGameObject = visual.gameObject;
        EditorGUIUtility.PingObject(visual.gameObject);
        Debug.Log("主角已替换并保存。方向键控制移动，速度达到奔跑阈值时播放跑步，空中播放跳跃，Left Ctrl 蹲伏。");
    }

    private static Sprite[] LoadFrames(string action, string prefix)
    {
        string folder = SpriteRoot + "/" + action;
        return AssetDatabase.FindAssets("t:Sprite", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => Path.GetFileNameWithoutExtension(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
            .Where(sprite => sprite != null)
            .ToArray();
    }

    private static void SetFrames(SerializedObject target, string propertyName, Sprite[] frames)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        property.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
    }
}
