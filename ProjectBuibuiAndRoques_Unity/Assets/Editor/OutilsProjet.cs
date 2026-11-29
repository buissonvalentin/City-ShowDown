using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Outils de maintenance du projet, accessibles depuis le menu « City ShowDown » de l'éditeur
/// ou en ligne de commande (-executeMethod OutilsProjet.NomDeLaMethode).
/// </summary>
public static class OutilsProjet
{
    const string CheminDecor = "Assets/Prefabs/Alentour/Alentour.prefab";
    const string CheminScene = "Assets/Scenes/MainScene.unity";
    /// <summary>Distance minimale entre deux arbres conservés, en unités du monde (une case de la carte en fait 10).</summary>
    const float EcartMinimalArbres = 18f;
    /// <summary>Calque « Ignore Raycast » : le décor ne doit ni intercepter la souris ni entrer dans le calcul de navigation.</summary>
    const int CalqueDecor = 2;

    static bool EstUnArbreDeForet(string nom)
    {
        return nom.StartsWith("SPW_Natures_Tree_01") || nom.StartsWith("SPW_Natures_Tree_02");
    }

    /// <summary>
    /// Éclaircit les forêts du décor : on ne garde un arbre que s'il est à bonne distance de ceux déjà gardés.
    /// Les zones clairsemées restent intactes, les zones saturées sont ramenées à une densité raisonnable.
    /// L'opération peut être relancée sans effet supplémentaire.
    /// </summary>
    [MenuItem("City ShowDown/Éclaircir les arbres du décor")]
    public static void EclaircirDecor()
    {
        GameObject racine = PrefabUtility.LoadPrefabContents(CheminDecor);
        try
        {
            Dictionary<Vector2Int, List<Vector3>> gardes = new Dictionary<Vector2Int, List<Vector3>>();
            List<GameObject> aSupprimer = new List<GameObject>();
            int arbresAvant = 0, arbresApres = 0;

            foreach (Transform enfant in racine.transform)
            {
                // Le prefab embarquait une copie du terrain de jeu, déjà présent dans la scène.
                if (enfant.name == "Terrain")
                {
                    aSupprimer.Add(enfant.gameObject);
                    continue;
                }
                // Le grand sol du décor est abaissé d'un rien pour ne pas se superposer au terrain de jeu.
                if (enfant.name == "Terrain (1)")
                {
                    Vector3 sol = enfant.localPosition;
                    enfant.localPosition = new Vector3(sol.x, -0.05f, sol.z);
                    continue;
                }
                if (!EstUnArbreDeForet(enfant.name)) continue;
                arbresAvant++;

                Vector3 p = enfant.localPosition;
                Vector2Int cellule = new Vector2Int(Mathf.FloorToInt(p.x / EcartMinimalArbres), Mathf.FloorToInt(p.z / EcartMinimalArbres));
                bool tropPres = false;
                for (int dx = -1; dx <= 1 && !tropPres; dx++)
                    for (int dz = -1; dz <= 1 && !tropPres; dz++)
                    {
                        List<Vector3> voisins;
                        if (!gardes.TryGetValue(new Vector2Int(cellule.x + dx, cellule.y + dz), out voisins)) continue;
                        foreach (Vector3 v in voisins)
                        {
                            float ex = v.x - p.x, ez = v.z - p.z;
                            if (ex * ex + ez * ez < EcartMinimalArbres * EcartMinimalArbres) { tropPres = true; break; }
                        }
                    }

                if (tropPres)
                {
                    aSupprimer.Add(enfant.gameObject);
                    continue;
                }
                List<Vector3> liste;
                if (!gardes.TryGetValue(cellule, out liste)) gardes[cellule] = liste = new List<Vector3>();
                liste.Add(p);
                arbresApres++;
            }

            foreach (GameObject go in aSupprimer) Object.DestroyImmediate(go);

            // Décor immobile : regroupé au rendu, et rangé sur un calque à part.
            foreach (Transform t in racine.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = CalqueDecor;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }

            PrefabUtility.SaveAsPrefabAsset(racine, CheminDecor);
            Debug.Log("Décor éclairci : " + arbresAvant + " arbres avant, " + arbresApres + " après, " + racine.transform.childCount + " objets au total.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(racine);
        }
    }

    /// <summary>
    /// Met la scène du jeu dans son état de départ : décor en place autour de la carte,
    /// menu principal affiché, partie masquée jusqu'au choix du mode.
    /// </summary>
    [MenuItem("City ShowDown/Préparer la scène de jeu")]
    public static void PreparerScene()
    {
        Scene scene = EditorSceneManager.OpenScene(CheminScene, OpenSceneMode.Single);
        GameObject jeu = null, menu = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.name == "Game") jeu = go;
            if (go.name == "MainMenu") menu = go;
        }
        if (jeu == null || menu == null)
        {
            Debug.LogError("Objets « Game » et « MainMenu » introuvables à la racine de la scène.");
            return;
        }

        // Décor
        Transform decor = jeu.transform.Find("Alentour");
        if (decor == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheminDecor);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.transform.SetParent(jeu.transform, true);
            decor = instance.transform;
        }

        // Le maillage de navigation des voitures ne doit pas englober le décor.
        foreach (NavMeshSurface surface in jeu.GetComponentsInChildren<NavMeshSurface>(true))
        {
            surface.layerMask &= ~(1 << CalqueDecor);
            EditorUtility.SetDirty(surface);
        }

        // Éclairage d'ambiance explicite. La scène comptait sur une ambiance calculée à partir du ciel,
        // jamais enregistrée : dans le jeu compilé elle donnait une teinte rouge à toute la vue.
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.78f);
        RenderSettings.ambientEquatorColor = new Color(0.50f, 0.52f, 0.55f);
        RenderSettings.ambientGroundColor = new Color(0.30f, 0.32f, 0.28f);
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = null;
        RenderSettings.reflectionIntensity = 0f;

        // État de départ : le menu d'abord
        menu.SetActive(true);
        jeu.SetActive(false);
        Transform canvas = menu.transform.Find("Canvas");
        if (canvas != null)
        {
            foreach (string boite in new[] { "BoxLoadSaves", "BoxGameMode", "BoxMatchMaking", "Prompt", "BoxSettings" })
            {
                Transform t = canvas.Find(boite);
                if (t != null) t.gameObject.SetActive(false);
            }
            Transform principal = canvas.Find("BoxMainMenu");
            if (principal != null) principal.gameObject.SetActive(true);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // Le jeu tient dans une seule scène.
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(CheminScene, true) };
        Debug.Log("Scène préparée : décor « " + decor.name + " » (" + decor.childCount + " objets), menu principal au démarrage.");
    }

    /// <summary>Enchaîne l'éclaircissage du décor et la préparation de la scène (pour la ligne de commande).</summary>
    public static void ToutPreparer()
    {
        EclaircirDecor();
        PreparerScene();
    }

    /// <summary>Compile le jeu pour Windows dans le dossier Build, à côté du projet.</summary>
    [MenuItem("City ShowDown/Compiler le jeu (Windows)")]
    public static void ConstruireJeu()
    {
        string dossier = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Build"));
        Directory.CreateDirectory(dossier);
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { CheminScene },
            locationPathName = Path.Combine(dossier, "CityShowdown.exe"),
            target = BuildTarget.StandaloneWindows64,
            // Build de développement : il embarque l'outil de captures automatiques.
            options = BuildOptions.Development,
        };
        UnityEditor.Build.Reporting.BuildReport rapport = BuildPipeline.BuildPlayer(options);
        Debug.Log("Compilation : " + rapport.summary.result + ", " + rapport.summary.totalErrors + " erreur(s), " + (rapport.summary.totalSize / (1024 * 1024)) + " Mo");
        if (rapport.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded && Application.isBatchMode)
            EditorApplication.Exit(1);
    }
}
