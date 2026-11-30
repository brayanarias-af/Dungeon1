using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using System.IO;
using UnityEngine;

public static class DungeonAudioEnemigosSetup
{
    private const string Funcion = "ReproducirAudioDungeon";
    private const string Audio = "Assets/Audio/Efectos/";
    private class Tarea
    {
        public AnimationClip clip;
        public AudioClip audio;
        public float[] tiempos;
    }

    [MenuItem("Tools/Dungeon/Configurar audio de Malakar y esqueletos")]
    private static void Configurar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var seleccionado = Selection.activeGameObject;
        var boss = seleccionado != null ? seleccionado.GetComponent<MalakarBoss>() : null;
        if (boss == null || EditorUtility.IsPersistent(boss))
        {
            Debug.LogError("[Dungeon Audio] Selecciona Malakar en la Hierarchy de SegundaEscena.");
            return;
        }
        var errores = new List<string>();
        var tareas = new List<Tarea>();
        string esqueletoRuta = boss.esqueletoPrefab != null
            ? AssetDatabase.GetAssetPath(boss.esqueletoPrefab.gameObject) : "";
        var esqueleto = AssetDatabase.LoadAssetAtPath<GameObject>(esqueletoRuta);
        if (esqueleto == null || !esqueletoRuta.EndsWith(".prefab"))
            errores.Add("Esqueleto Prefab debe apuntar a un prefab de Project.");
        var animBoss = boss.GetComponent<Animator>();
        var animEsqueleto = esqueleto != null ? esqueleto.GetComponent<Animator>() : null;
        Agregar(animBoss, "Malakar_ATTACK_ESPADA", "Malakar/Espada_Pesada", "ImpactoAnimacion", tareas, errores, 0.4f);
        Agregar(animBoss, "Malakar_ATTACK_MAGIA", "Malakar/Orbe_Oscuro", "ImpactoAnimacion", tareas, errores, 0.5f);
        Agregar(animBoss, "Malakar_INVOCAR", "Malakar/Invocacion", "ImpactoAnimacion", tareas, errores, 0.5f);
        Agregar(animBoss, "Malakar_HURT", "Impactos/Golpe_Metal", null, tareas, errores, 0.08f);
        Agregar(animBoss, "Malakar_DEATH", "Malakar/Muerte", null, tareas, errores, 0.02f);
        Agregar(animEsqueleto, "GuerreroEsqueleto_SPAWN", "Esqueletos/Aparicion", null, tareas, errores, 0.02f);
        Agregar(animEsqueleto, "GuerreroEsqueleto_WALK", "Esqueletos/Paso", null, tareas, errores, 0.125f, 0.625f);
        Agregar(animEsqueleto, "GuerreroEsqueleto_ATTACK", "Esqueletos/Ataque", "ImpactoEsqueleto", tareas, errores, 0.35f);
        Agregar(animEsqueleto, "GuerreroEsqueleto_HURT", "Impactos/Golpe_Cuerpo", null, tareas, errores, 0.08f);
        Agregar(animEsqueleto, "GuerreroEsqueleto_DEATH", "Esqueletos/Muerte", null, tareas, errores, 0.02f);
        var fase = CargarAudio("Malakar/Cambio_Fase", errores);
        var embestida = CargarAudio("Malakar/Embestida", errores);
        var impacto = CargarAudio("Malakar/Impacto_Orbe", errores);
        var impactos = new HashSet<string>();
        foreach (var proyectil in new[] { boss.proyectilOscuro, boss.ondaOscura })
        {
            if (proyectil == null || proyectil.efectoImpacto == null) continue;
            string ruta = AssetDatabase.GetAssetPath(proyectil.efectoImpacto);
            if (!string.IsNullOrEmpty(ruta) && ruta.EndsWith(".prefab")) impactos.Add(ruta);
            else Debug.LogWarning("[Dungeon Audio] El efecto de impacto no es un prefab de Project; se omitira.");
        }
        if (errores.Count > 0)
        {
            Debug.LogError("[Dungeon Audio] No se modifico nada. Revisa:\n" + string.Join("\n", errores.Distinct()));
            return;
        }
        if (!EditorUtility.DisplayDialog("Audio de enemigos", "Se modificaran el Malakar seleccionado, el prefab de esqueleto y 10 clips existentes. Se conservaran los eventos de combate. Guarda un commit antes de continuar.", "Configurar", "Cancelar")) return;
        ConfigurarFuente(boss.gameObject, 0.85f);
        ObtenerODar<DungeonAudioPersonaje>(boss.gameObject);
        var extra = ObtenerODar<DungeonAudioMalakar>(boss.gameObject);
        Undo.RecordObject(extra, "Audio Malakar");
        extra.cambioFase = fase;
        extra.embestida = embestida;
        extra.reproducirImpactoAlAparecer = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(extra);
        EditorUtility.SetDirty(extra);
        EditarPrefab(esqueletoRuta, go => {
            ConfigurarFuente(go, 0.6f);
            ObtenerODar<DungeonAudioPersonaje>(go);
        });
        foreach (string ruta in impactos)
            EditarPrefab(ruta, go => {
                ConfigurarFuente(go, 0.65f);
                var sonido = ObtenerODar<DungeonAudioMalakar>(go);
                sonido.impactoOrbe = impacto;
                sonido.reproducirImpactoAlAparecer = true;
                EditorUtility.SetDirty(sonido);
            });
        int eventos = 0, omitidos = 0;
        foreach (var tarea in tareas)
        {
            var anteriores = AnimationUtility.GetAnimationEvents(tarea.clip);
            if (anteriores.Any(e => e.functionName == "ReproducirSonido"))
            { omitidos++; continue; }
            var nuevos = anteriores.Where(e => e.functionName != Funcion).ToList();
            foreach (float tiempo in tarea.tiempos)
            {
                nuevos.Add(new AnimationEvent { functionName = Funcion, objectReferenceParameter = tarea.audio,
                    time = Mathf.Clamp(tiempo, 0.001f, Mathf.Max(0.001f, tarea.clip.length - 0.001f)) });
                eventos++;
            }
            Undo.RecordObject(tarea.clip, "Audio enemigos");
            AnimationUtility.SetAnimationEvents(tarea.clip, nuevos.OrderBy(e => e.time).ToArray());
            EditorUtility.SetDirty(tarea.clip);
        }
        EditorSceneManager.MarkSceneDirty(boss.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Dungeon Audio] Malakar y esqueleto configurados: {eventos} eventos; {omitidos} clips con audio manual omitidos; {impactos.Count} prefabs de impacto. Guarda la escena.");
        if (impactos.Count == 0) Debug.LogWarning("[Dungeon Audio] No se encontro un prefab de impacto asignado; el sonido de impacto queda pendiente.");
    }

    private static AudioClip CargarAudio(string nombre, List<string> errores)
    {
        string ruta = Audio + nombre + ".wav";
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
        if (clip == null) errores.Add(ruta);
        return clip;
    }

    private static void Agregar(Animator anim, string nombre, string sonido, string evento,
        List<Tarea> tareas, List<string> errores, params float[] fracciones)
    {
        var audio = CargarAudio(sonido, errores);
        var clip = BuscarClip(anim, nombre, errores);
        if (clip == null) return;
        if (audio == null) return;
        if (!AssetDatabase.GetAssetPath(clip).EndsWith(".anim"))
        { errores.Add("Se requiere clip .anim editable: " + nombre); return; }
        var impacto = evento == null ? null : AnimationUtility.GetAnimationEvents(clip).FirstOrDefault(e => e.functionName == evento);
        float[] tiempos = impacto != null ? new[] { Mathf.Max(0f, impacto.time - 1f / Mathf.Max(1f, clip.frameRate)) }
            : fracciones.Select(f => f * clip.length).ToArray();
        tareas.Add(new Tarea { clip = clip, audio = audio, tiempos = tiempos });
    }

    // Los estados del generador original se llaman ATTACK_ESPADA, HURT, etc.
    // El nombre interno del clip no siempre coincide con el nombre del archivo.
    private static AnimationClip BuscarClip(Animator anim, string nombre, List<string> errores)
    {
        if (anim == null || anim.runtimeAnimatorController == null)
        {
            errores.Add("Animator o Controller sin asignar para: " + nombre);
            return null;
        }

        var runtime = anim.runtimeAnimatorController;
        string prefijo = nombre.StartsWith("Malakar_", StringComparison.Ordinal)
            ? "Malakar_" : "GuerreroEsqueleto_";
        string estado = nombre.StartsWith(prefijo, StringComparison.Ordinal)
            ? nombre.Substring(prefijo.Length) : nombre;

        var clips = runtime.animationClips.Where(c => c != null).Distinct().ToArray();
        var baseController = runtime;
        var overrides = new List<AnimatorOverrideController>();
        while (baseController is AnimatorOverrideController o)
        {
            overrides.Add(o);
            baseController = o.runtimeAnimatorController;
        }

        if (baseController is AnimatorController controller)
        {
            var porEstado = new List<AnimationClip>();
            foreach (var layer in controller.layers)
                BuscarEstado(layer.stateMachine, estado, porEstado);

            // Resolver los clips sustituidos por un Animator Override Controller.
            for (int i = overrides.Count - 1; i >= 0; i--)
            {
                var pares = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                overrides[i].GetOverrides(pares);
                for (int j = 0; j < porEstado.Count; j++)
                {
                    var original = porEstado[j];
                    var par = pares.FirstOrDefault(p => p.Key == original);
                    if (par.Value != null) porEstado[j] = par.Value;
                }
            }
            var encontrados = porEstado.Where(c => c != null && clips.Contains(c)).Distinct().ToArray();
            if (encontrados.Length == 1) return encontrados[0];
            if (encontrados.Length > 1)
            {
                errores.Add("Estado ambiguo: " + estado + " en " + anim.gameObject.name);
                return null;
            }
        }

        var exactos = clips.Where(c => Igual(c.name, nombre) ||
            Igual(Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(c)), nombre)).ToArray();
        if (exactos.Length == 1) return exactos[0];
        if (exactos.Length == 0)
        {
            var cortos = clips.Where(c => Igual(c.name, estado) ||
                Igual(Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(c)), estado)).ToArray();
            if (cortos.Length == 1) return cortos[0];
        }
        errores.Add("Animacion no encontrada o ambigua: " + nombre +
            " | Animator: " + anim.gameObject.name + " | Controller: " + runtime.name +
            " | Clips disponibles: " + string.Join(", ", clips.Select(c =>
                c.name + " [" + AssetDatabase.GetAssetPath(c) + "]")));
        return null;
    }

    private static bool Igual(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    private static void BuscarEstado(AnimatorStateMachine maquina, string nombre, List<AnimationClip> resultado)
    {
        if (maquina == null) return;
        foreach (var hijo in maquina.states)
        {
            if (hijo.state != null && Igual(hijo.state.name, nombre) &&
                hijo.state.motion is AnimationClip clip)
                resultado.Add(clip);
        }
        foreach (var hijo in maquina.stateMachines)
            BuscarEstado(hijo.stateMachine, nombre, resultado);
    }

    private static T ObtenerODar<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }
    private static void ConfigurarFuente(GameObject go, float volumen)
    {
        if (go.GetComponent<AudioSource>() != null) return;
        var fuente = ObtenerODar<AudioSource>(go);
        fuente.playOnAwake = false;
        fuente.loop = false;
        fuente.spatialBlend = 0f;
        fuente.volume = volumen;
        fuente.reverbZoneMix = 0f;
        EditorUtility.SetDirty(fuente);
    }
    private static void EditarPrefab(string ruta, Action<GameObject> accion)
    {
        var go = PrefabUtility.LoadPrefabContents(ruta);
        try { accion(go); PrefabUtility.SaveAsPrefabAsset(go, ruta); }
        finally { PrefabUtility.UnloadPrefabContents(go); }
    }
}
