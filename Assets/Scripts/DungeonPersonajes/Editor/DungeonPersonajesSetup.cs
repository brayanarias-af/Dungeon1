#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public class DungeonPersonajesSetup : EditorWindow
{
    const string Salida="Assets/DungeonPersonajesGenerados";
    DefaultAsset origen;
    float ppu=32;
    static readonly string[] Clases={"caballero","mago","paladin","asesino"};
    static readonly string[] Hojas={"IDLE","WALK","RUN","ATTACK 1","ATTACK 2","ATTACK 3","BLOCK","HURT","DEATH","JUMP-START","JUMP-TRANSITION","JUMP-FALL"};
    static readonly int[] Frames={14,8,8,8,9,11,6,8,15,3,3,3};
    [MenuItem("Tools/Dungeon/Configurar personajes")]
    static void Abrir() { GetWindow<DungeonPersonajesSetup>("Personajes Dungeon"); }
    void OnGUI()
    {
        EditorGUILayout.HelpBox("Selecciona la carpeta que contiene las cuatro carpetas caballero, mago, paladin y asesino (pueden contener Sprites). Se crean copias; los originales no se modifican.",MessageType.Info);
        origen=(DefaultAsset)EditorGUILayout.ObjectField("Carpeta sprites",origen,typeof(DefaultAsset),false);
        ppu=EditorGUILayout.FloatField("Pixels Per Unit",ppu);
        if(GUILayout.Button("Generar 4 personajes y 48 animaciones")) Generar();
    }
    static string Normal(string s) { return s.ToLowerInvariant().Replace("í","i"); }
    static void Carpeta(string path)
    {
        if(AssetDatabase.IsValidFolder(path)) return;
        string parent=Path.GetDirectoryName(path).Replace('\\','/');
        Carpeta(parent); AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
    }
    void Generar()
    {
        string root=AssetDatabase.GetAssetPath(origen);
        if(string.IsNullOrEmpty(root)||!AssetDatabase.IsValidFolder(root)||ppu<=0||float.IsNaN(ppu)||float.IsInfinity(ppu)) { Debug.LogError("Selecciona una carpeta de sprites y PPU positivo."); return; }
        if(AssetDatabase.IsValidFolder(Salida)) { Debug.LogError("Ya existe "+Salida+". No se sobrescribe. Renombra o respalda esa carpeta antes de generar otra vez."); return; }
        if(LayerMask.NameToLayer("Jugador")<0 || LayerMask.NameToLayer("Suelo")<0 || LayerMask.NameToLayer("Enemigo")<0) { Debug.LogError("Crea las capas Jugador, Suelo y Enemigo antes de generar."); return; }
        var paths=AssetDatabase.FindAssets("t:Texture2D",new[]{root}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".png",StringComparison.OrdinalIgnoreCase)).ToArray();
        var fuentes=new string[4,12];
        for(int c=0;c<4;c++) for(int a=0;a<12;a++)
        {
            string nombre=Hojas[a];
            var matches=paths.Where(p=>string.Equals(Path.GetFileNameWithoutExtension(p),nombre,StringComparison.OrdinalIgnoreCase) && p.Substring(0,p.LastIndexOf('/')).Split('/').Any(f=>Normal(f)==Clases[c])).ToArray();
            if(matches.Length!=1) { Debug.LogError("Se esperaba exactamente una hoja "+Clases[c]+"/"+nombre+". Encontradas: "+matches.Length); return; }
            var ti=AssetImporter.GetAtPath(matches[0]) as TextureImporter;
            if(ti==null) { Debug.LogError("No se pudo leer "+matches[0]); return; }
            ti.GetSourceTextureWidthAndHeight(out int w,out int h);
            if(w!=Frames[a]*112 || h!=96) { Debug.LogError("Dimensiones inesperadas: "+matches[0]); return; }
            fuentes[c,a]=matches[0];
        }
        try
        {
            for(int c=0;c<4;c++)
            {
                string nombre=char.ToUpperInvariant(Clases[c][0])+Clases[c].Substring(1);
                string dir=Salida+"/"+nombre; Carpeta(dir+"/Sprites"); Carpeta(dir+"/Animations");
                var tipo=(DungeonJugador.Clase)c;
                var controller=AnimatorController.CreateAnimatorControllerAtPath(dir+"/"+nombre+"Controller.controller");
                var sm=controller.layers[0].stateMachine;
                Sprite idle=null;
                for(int a=0;a<12;a++)
                {
                    string state=Hojas[a].Replace(' ','_').Replace('-','_');
                    string dest=dir+"/Sprites/"+state+".png";
                    if(!AssetDatabase.CopyAsset(fuentes[c,a],dest)) throw new Exception("No se pudo copiar "+fuentes[c,a]);
                    var sprites=Recortar(dest,state,Frames[a]);
                    if(a==0) idle=sprites[0];
                    bool loop=a<=2;
                    int fps=a==0?12:a==1?12:a==2?14:a>=3&&a<=5?DungeonJugador.FpsAtaque(tipo,a-3):a==6?12:a==7?14:a==8?12:12;
                    var clip=new AnimationClip{ name=state, frameRate=fps };
                    var keys=new List<ObjectReferenceKeyframe>();
                    for(int i=0;i<sprites.Length;i++) keys.Add(new ObjectReferenceKeyframe{time=i/(float)fps,value=sprites[i]});
                    keys.Add(new ObjectReferenceKeyframe{time=sprites.Length/(float)fps,value=sprites[loop?0:sprites.Length-1]});
                    AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys.ToArray());
                    var settings=AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime=loop; AnimationUtility.SetAnimationClipSettings(clip,settings);
                    if(a>=3&&a<=5) AnimationUtility.SetAnimationEvents(clip,new[]{new AnimationEvent{functionName="ImpactoJugador",time=DungeonJugador.FrameImpacto(tipo,a-3)/(float)fps}});
                    AssetDatabase.CreateAsset(clip,dir+"/Animations/"+state+".anim");
                    var s=sm.AddState(state,new Vector3(60+(a%3)*210,60+(a/3)*75)); s.motion=clip;
                    if(a==0) sm.defaultState=s;
                }
                var go=new GameObject(nombre+"Prefab");
                try
                {
                    go.tag="Player"; go.layer=LayerMask.NameToLayer("Jugador");
                    var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=idle; sr.sortingOrder=10;
                    var rb=go.AddComponent<Rigidbody2D>(); rb.gravityScale=3; rb.freezeRotation=true; rb.interpolation=RigidbodyInterpolation2D.Interpolate; rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
                    var col=go.AddComponent<CapsuleCollider2D>(); col.direction=CapsuleDirection2D.Vertical; col.size=new Vector2(14/ppu,34/ppu); col.offset=new Vector2(0,17/ppu);
                    var animator=go.AddComponent<Animator>(); animator.runtimeAnimatorController=controller; animator.applyRootMotion=false; animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                    var jugador=go.AddComponent<DungeonJugador>(); jugador.ConfigurarClase(tipo); jugador.pixelsPorUnidad=ppu; jugador.capaSuelo=LayerMask.GetMask("Suelo"); jugador.capaEnemigo=LayerMask.GetMask("Enemigo");
                    PrefabUtility.SaveAsPrefabAsset(go,dir+"/"+nombre+"Prefab.prefab");
                }
                finally { DestroyImmediate(go); }
            }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh(); Debug.Log("[Dungeon] 48 animaciones, 4 controladores y 4 prefabs generados en "+Salida);
        }
        catch(Exception e) { Debug.LogError("[Dungeon] Generacion incompleta. Revisa el error y respalda/elimina solo la carpeta generada antes de reintentar. "+e); }
    }
    Sprite[] Recortar(string path,string state,int cantidad)
    {
        var ti=(TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType=TextureImporterType.Sprite; ti.spriteImportMode=SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit=ppu; ti.filterMode=FilterMode.Point; ti.textureCompression=TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled=false; ti.alphaIsTransparency=true; ti.npotScale=TextureImporterNPOTScale.None; ti.maxTextureSize=2048;
        var settings=new TextureImporterSettings(); ti.ReadTextureSettings(settings); settings.spriteMeshType=SpriteMeshType.FullRect; ti.SetTextureSettings(settings); ti.SaveAndReimport();
        var factory=new SpriteDataProviderFactories(); factory.Init();
        var provider=factory.GetSpriteEditorDataProviderFromObject(ti); provider.InitSpriteEditorDataProvider();
        var rects=new SpriteRect[cantidad];
        for(int i=0;i<cantidad;i++) rects[i]=new SpriteRect{name=state+"_"+i,spriteID=GUID.Generate(),rect=new Rect(i*112,0,112,96),alignment=SpriteAlignment.Custom,pivot=new Vector2(54f/112f,12f/96f)};
        provider.SetSpriteRects(rects);
        var ids=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if(ids!=null) ids.SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply(); ti.SaveAndReimport();
        var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.rect.x).ToArray();
        if(sprites.Length!=cantidad) throw new Exception("Cantidad de sprites incorrecta: "+path);
        return sprites;
    }
}
#endif
