using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class DungeonAudioSetup
{
    private const string Personajes = "Assets/DungeonPersonajesGenerados";
    private const string Audio = "Assets/Audio/Efectos";
    private const string Funcion = "ReproducirAudioDungeon";

    [MenuItem("Tools/Dungeon/Configurar audio de personajes")]
    private static void Configurar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Sal del modo Play antes de configurar el audio.");
            return;
        }

        string[] clases = { "Caballero", "Mago", "Paladin", "Asesino" };
        string[] armas = { "Espada", "Magia", "Martillo", "Daga" };
        var prefabs = new List<string>();
        var clips = new List<(AnimationClip animacion, AudioClip sonido, float[] tiempos)>();
        var errores = new List<string>();

        // Validar todas las referencias antes de modificar los assets.
        for (int i = 0; i < clases.Length; i++)
        {
            string nombre = clases[i];
            string ruta = Personajes + "/" + nombre;
            string prefab = ruta + "/" + nombre + "Prefab.prefab";
            var objeto = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
            if (objeto == null || objeto.GetComponent<Animator>() == null)
                errores.Add(prefab);
            else
                prefabs.Add(prefab);

            for (int a = 1; a <= 3; a++)
            {
                var clip = Cargar(ruta, "ATTACK_" + a, errores);
                if (clip == null) continue;
                var impacto = AnimationUtility.GetAnimationEvents(clip)
                    .FirstOrDefault(e => e.functionName == "ImpactoJugador");
                float tiempo = impacto != null
                    ? Mathf.Max(0f, impacto.time - 1f / Mathf.Max(1f, clip.frameRate))
                    : clip.length * 0.3f;
                Preparar(clip, Audio + "/" + nombre + "/" + armas[i] + "_" + a + ".wav", new[] { tiempo }, clips, errores);
            }
            Agregar(ruta, "WALK", "Paso_Piedra_1", new[] { 0.125f, 0.625f }, clips, errores);
            Agregar(ruta, "RUN", "Paso_Piedra_2", new[] { 0.125f, 0.625f }, clips, errores);
            Agregar(ruta, "JUMP_START", "Salto", new[] { 0.05f }, clips, errores);
            Agregar(ruta, "HURT", "Danio", new[] { 0.05f }, clips, errores);
            Agregar(ruta, "DEATH", "Muerte", new[] { 0.05f }, clips, errores);
        }

        if (errores.Count > 0)
        {
            Debug.LogError("[Dungeon Audio] Faltan assets. No se modifico nada:\n" + string.Join("\n", errores.Distinct()));
            return;
        }

        if (!EditorUtility.DisplayDialog("Audio Dungeon", "Se agregaran sonidos a 4 prefabs y 32 animaciones existentes. No se regeneraran personajes. Guarda una copia o commit antes de continuar.", "Configurar", "Cancelar")) return;

        int eventos = 0;
        int omitidas = 0;
        foreach (string ruta in prefabs)
        {
            GameObject go = PrefabUtility.LoadPrefabContents(ruta);
            try
            {
                var fuente = go.GetComponent<AudioSource>();
                if (fuente == null)
                {
                    fuente = go.AddComponent<AudioSource>();
                    fuente.playOnAwake = false;
                    fuente.loop = false;
                    fuente.spatialBlend = 0f;
                    fuente.volume = 0.8f;
                    fuente.reverbZoneMix = 0f;
                }
                if (go.GetComponent<DungeonAudioPersonaje>() == null)
                    go.AddComponent<DungeonAudioPersonaje>();
                PrefabUtility.SaveAsPrefabAsset(go, ruta);
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }

        foreach (var tarea in clips)
        {
            var existentes = AnimationUtility.GetAnimationEvents(tarea.animacion);
            // No duplicar sonidos agregados manualmente con el script anterior.
            if (existentes.Any(e => e.functionName == "ReproducirSonido"))
            {
                omitidas++;
                continue;
            }
            var nuevos = existentes.Where(e => e.functionName != Funcion).ToList();
            foreach (float tiempo in tarea.tiempos)
            {
                nuevos.Add(new AnimationEvent
                {
                    functionName = Funcion,
                    objectReferenceParameter = tarea.sonido,
                    time = Mathf.Clamp(tiempo, 0.001f, Mathf.Max(0.001f, tarea.animacion.length - 0.001f))
                });
                eventos++;
            }
            Undo.RecordObject(tarea.animacion, "Configurar audio Dungeon");
            AnimationUtility.SetAnimationEvents(tarea.animacion, nuevos.OrderBy(e => e.time).ToArray());
            EditorUtility.SetDirty(tarea.animacion);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Dungeon Audio] 4 prefabs configurados. {eventos} eventos de sonido configurados; {omitidas} animaciones omitidas por tener sonido manual. Se conservaron los eventos de impacto.");
    }

    private static AnimationClip Cargar(string ruta, string nombre, List<string> errores)
    {
        string path = ruta + "/Animations/" + nombre + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) errores.Add(path);
        return clip;
    }

    private static void Agregar(string ruta, string animacion, string sonido, float[] fracciones,
        List<(AnimationClip animacion, AudioClip sonido, float[] tiempos)> clips, List<string> errores)
    {
        var clip = Cargar(ruta, animacion, errores);
        if (clip == null) return;
        Preparar(clip, Audio + "/Jugador/" + sonido + ".wav", fracciones.Select(f => f * clip.length).ToArray(), clips, errores);
    }

    private static void Preparar(AnimationClip clip, string rutaSonido, float[] tiempos,
        List<(AnimationClip animacion, AudioClip sonido, float[] tiempos)> clips, List<string> errores)
    {
        var sonido = AssetDatabase.LoadAssetAtPath<AudioClip>(rutaSonido);
        if (sonido == null) errores.Add(rutaSonido);
        else clips.Add((clip, sonido, tiempos));
    }
}
