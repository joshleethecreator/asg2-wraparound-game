using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level01Builder
{
    private static Sprite square;
    private static Transform room;
    private static Color cyan = new Color(.18f, .86f, .89f);

    [MenuItem("Team/Level 1/Generate review scenes")]
    public static void Create()
    {
        if (Application.unityVersion != "2022.3.62f1")
            throw new Exception("Use the team's exact Unity version: 2022.3.62f1.");
        square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/PrototypeSquare.png");
        if (square == null) throw new Exception("Shared PrototypeSquare sprite missing.");
        CreateScene(false);
        CreateScene(true);
        AssetDatabase.SaveAssets();
        Debug.Log("LEVEL01_SCENES_CREATED " + Application.unityVersion);
    }

    private static void CreateScene(bool demo)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5.625f;
        camera.backgroundColor = new Color(.018f, .037f, .065f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.transform.position = new Vector3(0, 0, -10);
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<CalibrationRoom>();
        if (!demo) cameraObject.AddComponent<Loopbound>();
        room = new GameObject("Level 01 - Calibration Room").transform;
        var navy = new Color(.035f, .075f, .11f);
        var panel = new Color(.047f, .104f, .145f);
        Rect("Research station back wall", 0, 3.375f, 20, 18.0f, navy, -20);
        for (int i = 0; i < 7; i++)
        {
            float x = -8.7f + i * 2.9f;
            Rect("Wall panel " + i, x, 3.4f, 2.7f, 14.8f, panel, -19);
            Rect("Panel lower seam " + i, x, -2.35f, 2.5f, .035f, new Color(.09f,.17f,.21f), -18);
            Rect("Panel header " + i, x, 10.6f, 2.5f, .05f, new Color(.09f,.18f,.22f), -18);
            for (int b = 0; b < 2; b++)
                Rect("Panel bolt", x - 1.05f + b*2.1f, 10.33f, .055f, .055f, new Color(.18f,.28f,.31f), -17);
        }
        Rect("Rear horizontal pipe", 0, 9.6f, 19.6f, .16f, new Color(.025f,.055f,.08f), -16);
        Rect("Rear pipe highlight", 0, 9.67f, 19.6f, .025f, new Color(.08f,.17f,.21f), -15);
        foreach (float x in new[] {-7f, -2f, 3f, 8f})
        {
            Rect("Ceiling lamp housing", x, 10.9f, 1.65f, .25f, new Color(.025f,.05f,.07f), -14);
            Rect("Cyan work light", x, 10.74f, 1.2f, .065f, cyan, -13);
        }

        // 11 sequential platforms across 1.6 screens (CamMinY=0, CamMaxY=6.75).
        Platform("Calib 01", -7.25f, -4.60f, 5.5f, .80f);
        Platform("Calib 02",  7.25f, -4.60f, 5.5f, .80f);
        Platform("Calib 03",  2.10f, -3.02f, 3.2f, .24f);
        Platform("Calib 04", -2.00f, -1.72f, 3.2f, .24f);
        Platform("Calib 05", -7.80f, -0.42f, 4.4f, .24f);
        Platform("Calib 06",  7.25f,  0.38f, 5.5f, .24f);
        Platform("Calib 07",  0.15f,  1.73f, 3.5f, .24f);
        Platform("Calib 08", -7.10f,  3.08f, 5.8f, .24f);
        Platform("Calib 09",  7.25f,  3.88f, 5.5f, .24f);
        Platform("Calib 10",  0.35f,  5.23f, 5.3f, .24f);
        Platform("Calib 11", -6.80f,  6.58f, 4.8f, .24f);

        foreach (float x in new[]{-9.9f,9.9f})
        {
            for(int i=0;i<28;i++) Rect("Connected boundary dash",x,-4.1f+i*.43f,.035f,.23f,cyan,3);
            Arrow(x < 0 ? -9.55f : 9.55f, -3.45f, -1);
            Arrow(x < 0 ? -9.55f : 9.55f,  0.55f, -1);
            Arrow(x < 0 ? -9.55f : 9.55f,  4.05f, -1);
        }
        Label("CALIBRATION  /  01", -8.9f, 9.65f, .085f, new Color(.17f,.32f,.39f));
        Label("KEY ACCESS", 0.7f, -2.45f, .045f, new Color(.86f,.67f,.3f));
        Label("EXIT", -8.45f, 8.05f, .06f, cyan);

        var h1 = InstantiatePath("Assets/Loopbound/Hazards/ElectrifiedFloor.prefab", new Vector2(-7.10f, -4.20f));
        h1.name = "H1 ElectrifiedFloor";
        h1.transform.localScale = new Vector3(0.91f, 1f, 1f);
        var h1Comp = h1.GetComponent<LoopHazard>();
        h1Comp.activation = LoopHazard.Power.Always;

        var h2 = InstantiatePath("Assets/Loopbound/Hazards/SecurityScanner.prefab", new Vector2(0.35f, 5.35f));
        h2.name = "H2 SecurityScanner";
        h2.transform.localScale = new Vector3(0.90f, 0.90f, 1f);
        var h2Comp = h2.GetComponent<LoopHazard>();
        h2Comp.activation = LoopHazard.Power.AfterKey;
        h2Comp.safeDuration = 3.0f;
        h2Comp.warningDuration = 1.0f;
        h2Comp.dangerDuration = 1.2f;
        h2Comp.phaseOffset = 0f;

        var player = Instantiate("PrototypePlayer", new Vector2(-5.00f, -3.725f));
        var controller = player.GetComponent<PlayerController2D>();
        var visual = player.transform.Find("Visual");
        var image = visual.GetComponent<SpriteRenderer>();
        var idle = Frames("idle"); var run = Frames("run"); var jump = Frames("jump");
        if (idle.Length > 0)
        {
            image.sprite = idle[0];
            image.color = Color.white;
            Vector2 fit = RobotFit(idle[0]);
            float scale = fit.x;
            visual.localScale = new Vector3(scale,scale,1);
            visual.localPosition = new Vector3(0,fit.y,0);
            var animation = visual.gameObject.AddComponent<Level01RobotVisual>();
            animation.idle=idle; animation.run=run; animation.jump=jump;
        }
        var level = Instantiate("LevelFlow", Vector2.zero).GetComponent<LevelFlow>();
        var serialized = new SerializedObject(level);
        serialized.FindProperty("nextSceneName").stringValue = demo ? "" : "Level02";
        serialized.FindProperty("player").objectReferenceValue = controller;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Instantiate("LevelKey", new Vector2(1.55f, -2.27f));
        Instantiate("LevelExit", new Vector2(-7.40f, 7.44f));
        var feedback = new GameObject("Level 01 boundary and key feedback").AddComponent<Level01Feedback>();
        feedback.player=controller.GetComponent<Rigidbody2D>();feedback.level=level;
        feedback.boundaryMarks=room.GetComponentsInChildren<SpriteRenderer>()
            .Where(imagePart=>imagePart.name=="Connected boundary dash").ToArray();
        if(demo)
        {
            var harness = new GameObject("Standalone demo HUD - not shared team UI").AddComponent<Level01Demo>();
            harness.player=controller; harness.level=level;
            harness.gameObject.AddComponent<Level01AutomatedPlaytest>();
        }
        string path = demo ? "Assets/Level01/Level01Demo.unity" : "Assets/Scenes/Level01.unity";
        if(!EditorSceneManager.SaveScene(scene,path)) throw new Exception("Could not save " + path);
    }

    private static Sprite[] Frames(string state)
    {
        string folder="Assets/Sprites/Player/"+state;
        if(!AssetDatabase.IsValidFolder(folder)) return new Sprite[0];
        return AssetDatabase.FindAssets("t:Sprite",new[]{folder}).Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(p=>p,StringComparer.Ordinal).Select(p=>AssetDatabase.LoadAssetAtPath<Sprite>(p)).ToArray();
    }

    private static Vector2 RobotFit(Sprite sprite)
    {
        // Fit the opaque character, not the PNG's transparent padding, to its feet.
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
        texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite)));
        var pixels=texture.GetPixels32();int minY=texture.height,maxY=-1;
        for(int y=0;y<texture.height;y++) for(int x=0;x<texture.width;x++)
            if(pixels[y*texture.width+x].a>20){minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
        if(maxY<minY) throw new Exception("Robot sprite has no visible pixels");
        float scale=.98f/((maxY-minY+1)/sprite.pixelsPerUnit);
        float offset=-.475f-((minY-sprite.pivot.y)/sprite.pixelsPerUnit)*scale;
        UnityEngine.Object.DestroyImmediate(texture);
        return new Vector2(scale,offset);
    }

    private static GameObject Instantiate(string name,Vector2 position)
    {
        return InstantiatePath("Assets/Prefabs/"+name+".prefab", position);
    }

    private static GameObject InstantiatePath(string assetPath, Vector2 position)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if(prefab==null) throw new Exception("Missing shared prefab: "+assetPath);
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.position=position;
        return instance;
    }

    private static GameObject Rect(string name,float x,float y,float w,float h,Color color,int order)
    {
        var obj=new GameObject(name);obj.transform.SetParent(room);
        obj.transform.position=new Vector3(x,y,0);obj.transform.localScale=new Vector3(w,h,1);
        var image=obj.AddComponent<SpriteRenderer>();image.sprite=square;image.color=color;image.sortingOrder=order;
        return obj;
    }

    private static void Platform(string name,float x,float y,float width,float height)
    {
        var obj=Rect(name,x,y,width,height,new Color(.18f,.30f,.37f),0);
        obj.AddComponent<BoxCollider2D>();
        Rect(name+" lit top",x,y+height/2-.035f,width,.07f,new Color(.48f,.65f,.69f),1);
        Rect(name+" lower trim",x,y-height/2+.045f,width,.06f,new Color(.075f,.14f,.18f),1);
        for(float tile=x-width/2+.8f;tile<x+width/2;tile+=1.1f)
            Rect(name+" joint",tile,y,.025f,height*.72f,new Color(.11f,.21f,.27f),1);
    }

    private static void Arrow(float x,float y,int direction)
    {
        for(int i=0;i<2;i++)
        {
            var a=Rect("Wrap direction arrow",x-i*direction*.18f,y+.1f,.24f,.045f,cyan,4);
            a.transform.rotation=Quaternion.Euler(0,0,-direction*45);
            var b=Rect("Wrap direction arrow",x-i*direction*.18f,y-.1f,.24f,.045f,cyan,4);
            b.transform.rotation=Quaternion.Euler(0,0,direction*45);
        }
    }

    private static void Label(string text,float x,float y,float size,Color color)
    {
        var obj=new GameObject(text);obj.transform.SetParent(room);obj.transform.position=new Vector3(x,y,0);
        var label=obj.AddComponent<TextMesh>();label.text=text;label.fontSize=48;label.characterSize=size;
        label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.color=color;label.anchor=TextAnchor.MiddleLeft;
        obj.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;
        obj.GetComponent<MeshRenderer>().sortingOrder=2;
    }

    [MenuItem("Team/Level 1/Build Windows demo")]
    public static void BuildDemo()
    {
        if(Application.unityVersion!="2022.3.62f1") throw new Exception("Wrong Unity Editor version");
        string output=Environment.GetEnvironmentVariable("LEVEL01_BUILD_PATH");
        if(string.IsNullOrEmpty(output)) output="Builds/Level01Demo/Level01Demo.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        PlayerSettings.productName="Observation Room - Level 1 Demo";
        PlayerSettings.companyName="SWE305 Team";
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=false;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{"Assets/Level01/Level01Demo.unity"},locationPathName=output,
            target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Demo build failed: "+report.summary.result);
        Debug.Log("LEVEL01_BUILD_SUCCEEDED "+output);
    }
}
