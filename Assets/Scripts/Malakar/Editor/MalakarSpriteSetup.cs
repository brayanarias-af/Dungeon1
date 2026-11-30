// Coloca esta carpeta "Editor" dentro de Assets (puede ir junto a los sprites).
// Menu: Tools > Malakar > Configurar sprites y animaciones
// Corta cada hoja, genera clips, eventos y Animator Controllers.
// Requiere el paquete 2D Sprite.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class MalakarSpriteSetup
{
    // IMPORTANTE: usa el MISMO Pixels Per Unit que tienen los sprites de tu PJ.
    // Asi el jefe queda automaticamente 3 veces mas alto y el esqueleto del mismo tamano.
    const float PPU = 32f;

    struct Cfg
    {
        public int w, h, frames, fps; public Vector2 pivot; public bool loop;
        public Cfg(int w, int h, int frames, int fps, Vector2 pivot, bool loop)
        { this.w = w; this.h = h; this.frames = frames; this.fps = fps; this.pivot = pivot; this.loop = loop; }
    }

    static readonly Vector2 PivotJefe = new Vector2(150f / 320f, 11f / 192f);
    static readonly Vector2 PivotEsqueleto = new Vector2(54f / 112f, 12f / 96f);
    static readonly Vector2 Centro = new Vector2(0.5f, 0.5f);

    static readonly Dictionary<string, Cfg> Tabla = new Dictionary<string, Cfg>
    {
        { "Malakar/IDLE",              new Cfg(320, 192, 8, 8, PivotJefe, true) },
        { "Malakar/WALK",              new Cfg(320, 192, 8, 8, PivotJefe, true) },
        { "Malakar/ATTACK_ESPADA",     new Cfg(320, 192, 10, 10, PivotJefe, false) },
        { "Malakar/ATTACK_MAGIA",      new Cfg(320, 192, 9, 10, PivotJefe, false) },
        { "Malakar/INVOCAR",           new Cfg(320, 192, 11, 9, PivotJefe, false) },
        { "Malakar/HURT",              new Cfg(320, 192, 4, 10, PivotJefe, false) },
        { "Malakar/DEATH",             new Cfg(320, 192, 14, 8, PivotJefe, false) },
        { "FX/ORBE_PROYECTIL",         new Cfg(48, 48, 6, 12, Centro, true) },
        { "FX/ORBE_IMPACTO",           new Cfg(64, 64, 7, 14, Centro, false) },
        { "GuerreroEsqueleto/SPAWN",   new Cfg(112, 96, 10, 10, PivotEsqueleto, false) },
        { "GuerreroEsqueleto/IDLE",    new Cfg(112, 96, 6, 8, PivotEsqueleto, true) },
        { "GuerreroEsqueleto/WALK",    new Cfg(112, 96, 8, 10, PivotEsqueleto, true) },
        { "GuerreroEsqueleto/ATTACK",  new Cfg(112, 96, 8, 12, PivotEsqueleto, false) },
        { "GuerreroEsqueleto/HURT",    new Cfg(112, 96, 4, 12, PivotEsqueleto, false) },
        { "GuerreroEsqueleto/DEATH",   new Cfg(112, 96, 10, 10, PivotEsqueleto, false) },
    };

    [MenuItem("Tools/Malakar/Configurar sprites y animaciones")]
    public static void Run()
    {
        int done = 0;
        var grupos = new Dictionary<string, Dictionary<string, AnimationClip>>();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
            if (!path.EndsWith(".png")) continue;
            string folder = Path.GetFileName(Path.GetDirectoryName(path));
            string key = folder + "/" + Path.GetFileNameWithoutExtension(path);
            if (!Tabla.TryGetValue(key, out var cfg)) continue;
            var clip = Setup(path, folder, cfg);
            if (clip == null) continue;
            string dir = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!grupos.ContainsKey(dir)) grupos[dir] = new Dictionary<string, AnimationClip>();
            grupos[dir][Path.GetFileNameWithoutExtension(path)] = clip;
            done++;
        }
        foreach (var grupo in grupos)
        {
            string carpeta = Path.GetFileName(grupo.Key);
            if (carpeta == "FX")
            {
                foreach (var par in grupo.Value)
                    CrearController(grupo.Key + "/Animations/" + par.Key + ".controller",
                        new Dictionary<string, AnimationClip> { { par.Key, par.Value } }, par.Key);
            }
            else CrearController(grupo.Key + "/Animations/" + carpeta + "Controller.controller",
                grupo.Value, "IDLE");
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[Malakar] Hojas configuradas: {done}");
    }

    static AnimationClip Setup(string path, string folder, Cfg cfg)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        string baseName = folder + "_" + Path.GetFileNameWithoutExtension(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = PPU;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = 8192;

        ti.npotScale = TextureImporterNPOTScale.None;
        ti.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(ti);
        provider.InitSpriteEditorDataProvider();
        var existentes = provider.GetSpriteRects().GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First().spriteID);
        var metas = new SpriteRect[cfg.frames];
        for (int i = 0; i < cfg.frames; i++)
        {
            string nombre = baseName + "_" + i;
            metas[i] = new SpriteRect
            {
                name = nombre,
                spriteID = existentes.TryGetValue(nombre, out var id) ? id : GUID.Generate(),
                rect = new Rect(i * cfg.w, 0, cfg.w, cfg.h),
                alignment = SpriteAlignment.Custom,
                pivot = cfg.pivot
            };
        }
        provider.SetSpriteRects(metas);
        var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names != null)
            names.SetNameFileIdPairs(metas.Select(m => new SpriteNameFileIdPair(m.name, m.spriteID)));
        provider.Apply();
        ti.SaveAndReimport();

        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();
        if (sprites.Length != cfg.frames) { Debug.LogError("No se importaron todos los sprites: " + path); return null; }

        var clip = new AnimationClip { frameRate = cfg.fps };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < sprites.Length; i++)
            keys.Add(new ObjectReferenceKeyframe { time = i / (float)cfg.fps, value = sprites[i] });
        // mantener el ultimo frame su duracion completa
        keys.Add(new ObjectReferenceKeyframe { time = sprites.Length / (float)cfg.fps, value = sprites[sprites.Length - 1] });
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = cfg.loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string animDir = Path.GetDirectoryName(path).Replace('\\', '/') + "/Animations";
        if (!AssetDatabase.IsValidFolder(animDir))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), "Animations");
        string clipPath = animDir + "/" + baseName + ".anim";
        string evento = null;
        float tiempo = 0;
        switch (baseName)
        {
            case "Malakar_ATTACK_ESPADA": evento = "ImpactoAnimacion"; tiempo = 5f / 10f; break;
            case "Malakar_ATTACK_MAGIA": evento = "ImpactoAnimacion"; tiempo = 6f / 10f; break;
            case "Malakar_INVOCAR": evento = "ImpactoAnimacion"; tiempo = 7f / 9f; break;
            case "GuerreroEsqueleto_ATTACK": evento = "ImpactoEsqueleto"; tiempo = 4f / 12f; break;
        }
        if (evento != null)
            AnimationUtility.SetAnimationEvents(clip, new[] { new AnimationEvent { functionName = evento, time = tiempo } });
        var anterior = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (anterior != null)
        {
            EditorUtility.CopySerialized(clip, anterior);
            EditorUtility.SetDirty(anterior);
            Object.DestroyImmediate(clip);
            return anterior;
        }
        AssetDatabase.CreateAsset(clip, clipPath);
        return clip;
    }
    static void CrearController(string path, Dictionary<string, AnimationClip> clips, string inicial)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = controller.layers[0].stateMachine;
        foreach (var par in clips)
        {
            var state = sm.states.FirstOrDefault(s => s.state.name == par.Key).state;
            if (state == null) state = sm.AddState(par.Key);
            state.motion = par.Value;
            if (par.Key == inicial) sm.defaultState = state;
            EditorUtility.SetDirty(state);
        }
        EditorUtility.SetDirty(sm);
        EditorUtility.SetDirty(controller);
    }
}
#endif
