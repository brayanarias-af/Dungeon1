// Pon esta carpeta "Editor" dentro de Assets. Menu: Tools > Tercera Escena > Configurar altar sagrado
// Configura todas las imagenes del escenario (Point, sin compresion, PPU, pivotes),
// corta el tileset en 16x16, corta las hojas animadas y crea sus AnimationClip.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;

public static class TerceraEscenaSetup
{
    // Usa el MISMO Pixels Per Unit que tu PJ y que los sprites de Malakar.
    const float PPU = 32f;
    const string NombreMapa = "AltarSagrado_Generado";

    struct E
    {
        public string path, kind; public int w, h, frames, fps; public Vector2 pivot; public bool loop;
        public E(string p, string k, int w, int h, int f, int fps, Vector2 pv, bool loop)
        { path = p; kind = k; this.w = w; this.h = h; frames = f; this.fps = fps; pivot = pv; this.loop = loop; }
    }

    static readonly E[] Tabla =
    {
        new E("Fondos/Pared_Lisa.png", "single", 768, 360, 1, 0, new Vector2(0.0000f, 0.0000f), false),
        new E("Props/Columna.png", "single", 46, 254, 1, 0, new Vector2(0.5000f, 0.0039f), false),
        new E("Props/Nicho_Gotico.png", "single", 208, 278, 1, 0, new Vector2(0.5000f, 0.0036f), false),
        new E("Props/Pedestal_Altar.png", "single", 206, 44, 1, 0, new Vector2(0.5000f, 0.0227f), false),
        new E("Props/Caliz_Sagrado.png", "single", 126, 114, 1, 0, new Vector2(0.5000f, 0.0088f), false),
        new E("Props/Caliz_Sagrado_Activo.png", "single", 126, 114, 1, 0, new Vector2(0.5000f, 0.0088f), false),
        new E("Props/Animados/Luz_Sagrada.png", "anim", 140, 110, 6, 10, new Vector2(0.5000f, 0.0000f), true),
        new E("Props/Animados/Resplandor_Suelo.png", "anim", 220, 18, 4, 6, new Vector2(0.5000f, 0.5000f), true),
        new E("Tileset/Tileset_Suelo_16px.png", "tiles", 16, 16, 24, 0, new Vector2(0.5000f, 0.5000f), false),
        new E("Tileset/Suelo_Completo_768.png", "single", 768, 48, 1, 0, new Vector2(0.0000f, 0.0000f), false),
        new E("Props/Reutilizados/Antorcha_Pared.png", "anim", 18, 44, 6, 10, new Vector2(0.5000f, 0.1000f), true),
        new E("Props/Reutilizados/Escombros_3.png", "single", 28, 14, 1, 0, new Vector2(0.5000f, 0.0714f), false),
        new E("Props/Reutilizados/Huesos.png", "single", 32, 14, 1, 0, new Vector2(0.5000f, 0.0714f), false),
    };

    static string ObtenerRaiz()
    {
        var candidatos = AssetDatabase.FindAssets("TerceraEscenaSetup t:MonoScript")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith("/Editor/TerceraEscenaSetup.cs"))
            .Select(p => p.Substring(0, p.Length - "/Editor/TerceraEscenaSetup.cs".Length))
            .Where(p => AssetDatabase.LoadAssetAtPath<Texture2D>(p + "/Fondos/Pared_Lisa.png") != null)
            .Distinct().ToArray();
        if (candidatos.Length != 1)
            throw new System.Exception("Debe existir una sola carpeta del altar con Editor/TerceraEscenaSetup.cs y Fondos/Pared_Lisa.png. Coincidencias: " + candidatos.Length);
        return candidatos[0];
    }

    static string Configurar()
    {
        string raiz = ObtenerRaiz();
        var faltan = Tabla.Where(e => AssetDatabase.LoadAssetAtPath<Texture2D>(raiz + "/" + e.path) == null).Select(e => e.path).ToArray();
        if (faltan.Length > 0)
            throw new System.Exception("Faltan archivos en " + raiz + ":\n" + string.Join("\n", faltan));
        foreach (var e in Tabla) Setup(raiz + "/" + e.path, e);
        AssetDatabase.SaveAssets();
        Debug.Log("[TerceraEscena] Imagenes configuradas: " + Tabla.Length + " | Raiz: " + raiz);
        return raiz;
    }

    [MenuItem("Tools/Tercera Escena/Configurar altar sagrado")]
    public static void Run()
    {
        try { Configurar(); }
        catch (System.Exception ex) { Debug.LogError("[TerceraEscena] " + ex); }
    }

    [MenuItem("Tools/Tercera Escena/Construir escenario base")]
    public static void Construir()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var escena = SceneManager.GetActiveScene();
        if (escena.name != "TerceraEscena")
        { Debug.LogError("Abre y guarda TerceraEscena antes de construir."); return; }
        if (escena.GetRootGameObjects().Any(o => o.name == NombreMapa))
        { Debug.LogWarning("El escenario base ya existe. No se crearon duplicados."); return; }
        var cam = escena.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Camera>(true)).FirstOrDefault(c => c.CompareTag("MainCamera"));
        if (cam == null)
        { Debug.LogError("Falta una camara con tag MainCamera en TerceraEscena."); return; }
        if (LayerMask.NameToLayer("Suelo") < 0)
        { Debug.LogError("Crea primero la Layer Suelo, usada por los personajes."); return; }
        int grupo = -1;
        try
        {
            string raiz = Configurar();
            Undo.IncrementCurrentGroup(); grupo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Construir altar sagrado");
            var mapa = Nuevo(NombreMapa, null);
            var fondo = Nuevo("Fondo", mapa.transform);
            var props = Nuevo("Decoracion", mapa.transform);
            var altar = Nuevo("AltarSagrado", mapa.transform);
            Poner(raiz, "Fondos/Pared_Lisa.png", "Pared", fondo.transform, 0, 0, -20);
            Poner(raiz, "Props/Nicho_Gotico.png", "NichoGotico", props.transform, 320, 48, -10);
            foreach (int x in new[] {70,190,450,570})
                Poner(raiz, "Props/Columna.png", "Columna_" + x, props.transform, x, 48, -8);
            foreach (int x in new[] {130,510})
                Animado(raiz, "Props/Reutilizados/Antorcha_Pared.png", "Antorcha_" + x, props.transform, x, 160, -5);
            var suelo = Poner(raiz, "Tileset/Suelo_Completo_768.png", "Suelo", mapa.transform, 0, 0, 0);
            Collider(suelo, new Vector2(320,24)/PPU, new Vector2(640,48)/PPU);
            Poner(raiz, "Props/Pedestal_Altar.png", "Pedestal", altar.transform, 320, 48, 1);
            Poner(raiz, "Props/Caliz_Sagrado.png", "CalizSagrado", altar.transform, 320, 90, 2);
            var activo = Poner(raiz, "Props/Caliz_Sagrado_Activo.png", "CalizSagradoActivo", altar.transform, 320, 90, 2);
            activo.SetActive(false);
            var luz = Animado(raiz, "Props/Animados/Luz_Sagrada.png", "LuzSagrada", altar.transform, 320, 190, 3);
            luz.SetActive(false);
            var brillo = Animado(raiz, "Props/Animados/Resplandor_Suelo.png", "ResplandorSuelo", altar.transform, 320, 52, 3);
            brillo.SetActive(false);
            Poner(raiz, "Props/Reutilizados/Escombros_3.png", "Escombros", props.transform, 254, 49, 2);
            Poner(raiz, "Props/Reutilizados/Huesos.png", "Huesos", props.transform, 439, 49, 2);
            var paredes = Nuevo("LimitesFisicos", mapa.transform);
            foreach (int x in new[] {-8,648})
            {
                var pared = Nuevo(x < 0 ? "ParedIzquierda" : "ParedDerecha", paredes.transform);
                pared.transform.position = Pos(x,180);
                Collider(pared, Vector2.zero, new Vector2(16,360)/PPU);
            }
            var punto = Nuevo("PuntoJugador", mapa.transform);
            punto.transform.position = Pos(60,49);
            var zona = Nuevo("ZonaActivacion", altar.transform);
            zona.transform.position = Pos(205,78);
            var trigger = zona.AddComponent<BoxCollider2D>();
            trigger.size = new Vector2(30,60)/PPU; trigger.isTrigger = true;
            Undo.RecordObject(cam, "Configurar camara"); Undo.RecordObject(cam.transform, "Posicionar camara");
            cam.orthographic = true; cam.orthographicSize = 180f/PPU;
            cam.transform.position = new Vector3(0,180f/PPU,-10);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            EditorSceneManager.MarkSceneDirty(escena);
            Undo.CollapseUndoOperations(grupo);
            Selection.activeGameObject = mapa;
            Debug.Log("[TerceraEscena] Escenario base creado. Falta conectar el generador del jugador y el evento de encendido. Guarda la escena.");
        }
        catch (System.Exception ex)
        {
            if (grupo >= 0) Undo.RevertAllDownToGroup(grupo);
            Debug.LogError("[TerceraEscena] " + ex);
        }
    }

    static Vector3 Pos(float x, float y) => new Vector3((x-320f)/PPU,y/PPU,0f);
    static GameObject Nuevo(string nombre, Transform padre)
    {
        var go = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(go,"Crear " + nombre);
        if (padre != null) go.transform.SetParent(padre,false);
        return go;
    }
    static string Ruta(string raiz, string relativa)
    {
        // Algunos props estaticos se encuentran en Reutilizados en el ZIP original.
        string p = raiz + "/" + relativa;
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(p) != null) return p;
        return raiz + "/" + relativa.Replace("Props/", "Props/Reutilizados/");
    }
    static GameObject Poner(string raiz,string relativa,string nombre,Transform padre,float x,float y,int orden)
    {
        string p = Ruta(raiz,relativa);
        var sprite = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().OrderBy(sp => sp.rect.x).FirstOrDefault();
        if (sprite == null) throw new System.Exception("No se pudo cargar sprite: " + p);
        var go = Nuevo(nombre,padre); go.transform.position = Pos(x,y);
        var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sortingOrder = orden;
        return go;
    }
    static GameObject Animado(string raiz,string relativa,string nombre,Transform padre,float x,float y,int orden)
    {
        var go = Poner(raiz,relativa,nombre,padre,x,y,orden);
        string p = Ruta(raiz,relativa);
        string dir = Path.GetDirectoryName(p).Replace('\\','/');
        string n = Path.GetFileNameWithoutExtension(p);
        string carpeta = dir + "/Animations";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(carpeta + "/" + n + ".anim");
        if (clip == null) throw new System.Exception("Falta clip: " + n);
        string ruta = carpeta + "/" + n + "_Altar.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(ruta,clip);
        go.AddComponent<Animator>().runtimeAnimatorController = controller;
        return go;
    }
    static void Collider(GameObject go,Vector2 offset,Vector2 size)
    {
        go.layer = LayerMask.NameToLayer("Suelo");
        var col = go.AddComponent<BoxCollider2D>(); col.offset = offset; col.size = size;
    }

    static void Setup(string path, E e)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spritePixelsPerUnit = PPU;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = 4096;
        ti.wrapMode = e.kind == "bg" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        string baseName = Path.GetFileNameWithoutExtension(path);

        if (e.kind == "bg" || e.kind == "single")
        {
            ti.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = e.pivot;
            s.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
            return;
        }

        ti.spriteImportMode = SpriteImportMode.Multiple;
        var metas = new List<SpriteMetaData>();
        if (e.kind == "tiles" || e.kind == "tiles2" || e.kind == "tiles3")
        {
            int cols = e.kind == "tiles2" ? 5 : 8, rows = e.kind == "tiles2" ? 2 : (e.kind == "tiles3" ? 1 : 3);
            int maxI = e.kind == "tiles2" ? 10 : (e.kind == "tiles3" ? 8 : 21);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int i = r * cols + c;
                    if (i >= maxI) continue; // celdas vacias
                    metas.Add(new SpriteMetaData
                    {
                        name = baseName + "_" + i,
                        rect = new Rect(c * e.w, (rows - 1 - r) * e.h, e.w, e.h),
                        alignment = (int)SpriteAlignment.Center
                    });
                }
        }
        else
        {
            for (int i = 0; i < e.frames; i++)
                metas.Add(new SpriteMetaData
                {
                    name = baseName + "_" + i,
                    rect = new Rect(i * e.w, 0, e.w, e.h),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = e.pivot
                });
        }
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(settings); ti.SaveAndReimport();
        var factory = new SpriteDataProviderFactories(); factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(ti);
        provider.InitSpriteEditorDataProvider();
        var anteriores = provider.GetSpriteRects();
        var rects = metas.Select(m => {
            var anterior = anteriores.FirstOrDefault(r => r.name == m.name);
            return new SpriteRect { name = m.name, rect = m.rect,
                alignment = (SpriteAlignment)m.alignment, pivot = m.pivot,
                spriteID = anterior != null ? anterior.spriteID : GUID.Generate() };
        }).ToArray();
        provider.SetSpriteRects(rects);
        var ids = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (ids != null) ids.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply(); ti.SaveAndReimport();
        int cantidad = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count();
        if (cantidad != rects.Length) throw new System.Exception("Cortes incorrectos en " + path + ": " + cantidad);

        if (e.kind != "anim") return;
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(s => s.rect.x).ToArray();
        var clip = new AnimationClip { name = baseName, frameRate = e.fps };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < sprites.Length; i++)
            keys.Add(new ObjectReferenceKeyframe { time = i / (float)e.fps, value = sprites[i] });
        keys.Add(new ObjectReferenceKeyframe { time = sprites.Length / (float)e.fps, value = sprites[e.loop ? 0 : sprites.Length - 1] });
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        var st = AnimationUtility.GetAnimationClipSettings(clip);
        st.loopTime = e.loop;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        string dir = Path.GetDirectoryName(path).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(dir + "/Animations")) AssetDatabase.CreateFolder(dir, "Animations");
        string clipPath = dir + "/Animations/" + baseName + ".anim";
        var anteriorClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (anteriorClip == null) AssetDatabase.CreateAsset(clip, clipPath);
        else { anteriorClip.frameRate = e.fps; AnimationUtility.SetObjectReferenceCurve(anteriorClip, binding, keys.ToArray()); var prev = AnimationUtility.GetAnimationClipSettings(anteriorClip); prev.loopTime = e.loop; AnimationUtility.SetAnimationClipSettings(anteriorClip, prev); EditorUtility.SetDirty(anteriorClip); UnityEngine.Object.DestroyImmediate(clip); }
    }
}
#endif
