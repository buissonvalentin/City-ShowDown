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

    /// <summary>Photo affichée dans le menu de construction pour chaque bâtiment (reprise de l'interface de 2019).</summary>
    static readonly string[,] PhotosDesBatiments =
    {
        { "Assets/Prefabs/Routes/RouteOrigine.prefab", "" },
        { "Assets/Prefabs/Logements/Ouvriere/Maison ouvrier niv 1.prefab", "Assets/Images/PhotoBatiment/Logements/Ouvrier/LogementOuvrier niv1.png" },
        { "Assets/Prefabs/Logements/Ouvriere/Résidence ouvrier niv 2.prefab", "Assets/Images/PhotoBatiment/Logements/Ouvrier/LogementOuvrier niv2.png" },
        { "Assets/Prefabs/Logements/Ouvriere/Immeuble ouvrier niv 3.prefab", "Assets/Images/PhotoBatiment/Logements/Ouvrier/LogementOuvrier niv3.png" },
        { "Assets/Prefabs/Logements/Moyenne/maison moyenne 1 niv 1.prefab", "Assets/Images/PhotoBatiment/Logements/Moyen/LogementMoyen1 niv1.png" },
        { "Assets/Prefabs/Logements/Moyenne/maison moyenne 2 niv 1.prefab", "Assets/Images/PhotoBatiment/Logements/Moyen/LogementMoyen2 niv1.png" },
        { "Assets/Prefabs/Logements/Moyenne/Résidence moyenne niv 2.prefab", "Assets/Images/PhotoBatiment/Logements/Moyen/ResidenceMoyen niv2.png" },
        { "Assets/Prefabs/Logements/Moyenne/Immeuble moyenne niv 3.prefab", "Assets/Images/PhotoBatiment/Logements/Moyen/ImmeubleMoyen niv3.png" },
        { "Assets/Prefabs/Logements/Aisee/Maison riche niv 1.prefab", "Assets/Images/PhotoBatiment/Logements/Aise/LogementRiche niv1.png" },
        { "Assets/Prefabs/Logements/Aisee/Immeuble riche niv 3.prefab", "Assets/Images/PhotoBatiment/Logements/Aise/ImmeubleRiche niv3.png" },
        { "Assets/Prefabs/Primaire/Ferme niv 1.prefab", "Assets/Images/PhotoBatiment/Primaire/FermePetite.png" },
        { "Assets/Prefabs/Primaire/Ferme niv 2.prefab", "Assets/Images/PhotoBatiment/Primaire/FermeMoyen.png" },
        { "Assets/Prefabs/Primaire/Ferme niv 3.prefab", "Assets/Images/PhotoBatiment/Primaire/FermeGrande.png" },
        { "Assets/Prefabs/Secondaire/CompagnieEau/CompagnieEau niv 1.prefab", "Assets/Images/PhotoBatiment/Secondaire/CompagnieEau/CompagnieEau.png" },
        { "Assets/Prefabs/Secondaire/CompagnieEau/Chateau d'eau.prefab", "Assets/Images/PhotoBatiment/Secondaire/CompagnieEau/ChateauDeau.png" },
        { "Assets/Prefabs/Secondaire/CompagnieElectricite/Parc Eolienne niv 1.prefab", "Assets/Images/PhotoBatiment/Secondaire/CompagnieElectricite/ParcEolienne.png" },
        { "Assets/Prefabs/Secondaire/CompagnieElectricite/CentraleElectrique.prefab", "Assets/Images/PhotoBatiment/Secondaire/CompagnieElectricite/CentraleElectrique.png" },
        { "Assets/Prefabs/Secondaire/CompagnieElectricite/Centrale Nucléaire niv 3.prefab", "Assets/Images/PhotoBatiment/Secondaire/CompagnieElectricite/CentraleNucleaire.png" },
        { "Assets/Prefabs/Secondaire/CompagnieTransport/Compagnie de transport niv 1.prefab", "Assets/Images/PhotoBatiment/Secondaire/CompagnieTransport/CompagnieTransport.png" },
        { "Assets/Prefabs/Secondaire/Usine/Usine niv 1.prefab", "Assets/Images/PhotoBatiment/Secondaire/Usine/UsineNiv1.png" },
        { "Assets/Prefabs/Secondaire/Usine/Usine niv 2.prefab", "Assets/Images/PhotoBatiment/Secondaire/Usine/UsineNiv2.png" },
        { "Assets/Prefabs/Secondaire/Usine/Usine niv 3.prefab", "Assets/Images/PhotoBatiment/Secondaire/Usine/UsineNiv3.png" },
        { "Assets/Prefabs/Secondaire/Commerce/Building_CoffeeShop.prefab", "Assets/Images/PhotoBatiment/Secondaire/Commerce/Coffee_Shaupe.png" },
        { "Assets/Prefabs/Secondaire/Commerce/Building_Store_Drug.prefab", "Assets/Images/PhotoBatiment/Secondaire/Commerce/Pharmacie.png" },
        { "Assets/Prefabs/Secondaire/Commerce/Building_Mall.prefab", "Assets/Images/PhotoBatiment/Secondaire/Commerce/CommerceNiv2.png" },
        { "Assets/Prefabs/Tertiaire/Culture/Building_StripClub.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Culture/Paur-neauX.png" },
        { "Assets/Prefabs/Tertiaire/Culture/Building_Gym.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Culture/GymCultureNiv1.png" },
        { "Assets/Prefabs/Tertiaire/Culture/Building_Cinema.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Culture/Cinema.png" },
        { "Assets/Prefabs/Tertiaire/Culture/PompeAEssence.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Culture/StationService.png" },
        { "Assets/Prefabs/Tertiaire/Culture/Ecole.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Culture/Ecole.png" },
        { "Assets/Prefabs/Tertiaire/Culture/Eglise.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Culture/Eglise.png" },
        { "Assets/Prefabs/Tertiaire/Bureau/Building_OfficeSmall_Blue.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Bureau/bureauPetit.png" },
        { "Assets/Prefabs/Tertiaire/Bureau/Building_OfficeMedium_Blue.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Bureau/bureauMoyen.png" },
        { "Assets/Prefabs/Tertiaire/Bureau/Building_OfficeLarge_Blue.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Bureau/bureauGrand.png" },
        { "Assets/Prefabs/Tertiaire/Tourisme/MaisonRomaine.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Tourisme/MaisonRomaine.png" },
        { "Assets/Prefabs/Tertiaire/Tourisme/PetitParc.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Tourisme/PetitParc.png" },
        { "Assets/Prefabs/Tertiaire/Tourisme/CentreSeminaire.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Tourisme/CentreSeminaire.png" },
        { "Assets/Prefabs/Tertiaire/Tourisme/Foret.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Tourisme/Foret.png" },
        { "Assets/Prefabs/Tertiaire/Tourisme/GratteCiel.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Tourisme/GratteCiel.png" },
        { "Assets/Prefabs/Tertiaire/Tourisme/MausoleeRoques.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Tourisme/MausoleeRoques.png" },
        { "Assets/Prefabs/Tertiaire/Tourisme/MausoleeBuisson.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Tourisme/MausoleeBuisson.png" },
        { "Assets/Prefabs/Tertiaire/Tourisme/Stade.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Tourisme/Stade.png" },
        { "Assets/Prefabs/Tertiaire/Tourisme/Chateau.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Tourisme/Chateau.png" },
        { "Assets/Prefabs/Tertiaire/Administratif/Mairie.prefab", "Assets/Images/PhotoBatiment/Tertiaire/Administratif/Mairie.png" },
        { "Assets/Prefabs/Tertiaire/Administratif/Caserne.prefab", "" },
        { "Assets/Prefabs/Tertiaire/Administratif/Hopital.prefab", "" },
        { "Assets/Prefabs/Tertiaire/Administratif/GareRoutiere.prefab", "" },
        { "Assets/Prefabs/Tertiaire/Administratif/Banque.prefab", "" },
        { "Assets/Prefabs/Tertiaire/Administratif/StationEpuration.prefab", "" },
        { "Assets/Prefabs/Tertiaire/Tourisme/Hotel.prefab", "" },
        { "Assets/Prefabs/Tertiaire/Tourisme/TapageHotel.prefab", "" },
        { "Assets/Prefabs/Tertiaire/Culture/Mediatheque.prefab", "" },
        { "Assets/Prefabs/Secondaire/Commerce/MarcheCouvert.prefab", "" },
        { "Assets/Prefabs/Secondaire/CompagnieElectricite/FermeSolaire.prefab", "" },
        { "Assets/Prefabs/Logements/Ouvriere/PoorDream.prefab", "" },
        { "Assets/Prefabs/Logements/Moyenne/ClosDesTilleuls.prefab", "" },
        { "Assets/Prefabs/Logements/Aisee/PoolResidence.prefab", "" },
        { "Assets/Prefabs/Tertiaire/Tourisme/GareFerroviaire.prefab", "" },
        { "Assets/Prefabs/Tertiaire/Tourisme/Aeroport.prefab", "" },
    };

    /// <summary>Éléments de l'interface de 2019, remplacés par celle construite par le code (InterfaceJeu).</summary>
    static readonly string[] AncienneInterface =
    {
        "BarreNavigation", "InfoBoxVilleContainer", "Timer", "NewsBox", "BoxLois", "BoxBonus", "EndBox", "AmenagementSelectionMenu",
        "MenuSelectionLogement", "MenuSelectionPrimaire", "MenuSelectionSecondaire", "MenuSelectionTertiaire",
        "InfoBoxAmenagement", "InfoBoxAmenagement1Para", "InfoBoxAmenagementMultiPara",
    };

    static void AjouterIcones(BanqueInterface banque, string dossier, string prefixe)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { dossier }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            // Pas les sous-dossiers : seulement les images du dossier demandé.
            if (Path.GetDirectoryName(chemin).Replace(Path.DirectorySeparatorChar, '/') != dossier) continue;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(chemin);
            if (sprite == null) continue;
            string nom = Path.GetFileNameWithoutExtension(chemin);
            if (prefixe != "" && nom.StartsWith(prefixe)) nom = nom.Substring(prefixe.Length);
            if (banque.icones.Exists(i => i.nom == nom)) continue;
            banque.icones.Add(new BanqueInterface.Icone { nom = nom, sprite = sprite });
        }
    }

    /// <summary>Remplit la banque de ressources de l'interface : police, icônes, photos des bâtiments, voitures.</summary>
    static void RemplirBanque(GameObject jeu)
    {
        GameManager gm = jeu.GetComponentInChildren<GameManager>(true);
        if (gm == null) { Debug.LogError("GameManager introuvable dans « Game »."); return; }
        BanqueInterface banque = gm.GetComponent<BanqueInterface>();
        if (banque == null) banque = gm.gameObject.AddComponent<BanqueInterface>();

        banque.police = AssetDatabase.LoadAssetAtPath<Font>("Assets/Simple UI/Fonts/FredokaOne-Regular.ttf");

        banque.icones.Clear();
        // Les pictogrammes blancs d'abord : à nom égal, ce sont eux que l'interface attend.
        AjouterIcones(banque, "Assets/Simple UI/Simple Vector Icons/128px", "UI_Icon_");
        AjouterIcones(banque, "Assets/Images/Logos", "");
        AjouterIcones(banque, "Assets/Images/LogoTypeBatiment", "");
        AjouterIcones(banque, "Assets/Images", "");

        banque.batiments.Clear();
        for (int i = 0; i < PhotosDesBatiments.GetLength(0); i++)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PhotosDesBatiments[i, 0]);
            if (prefab == null) { Debug.LogWarning("Prefab introuvable : " + PhotosDesBatiments[i, 0]); continue; }
            Sprite photo = PhotosDesBatiments[i, 1] != "" ? AssetDatabase.LoadAssetAtPath<Sprite>(PhotosDesBatiments[i, 1]) : null;
            banque.batiments.Add(new BanqueInterface.Batiment { prefab = prefab, photo = photo });
        }

        banque.voitures.Clear();
        CarGenerator ancien = gm.GetComponent<CarGenerator>();
        if (ancien != null && ancien.cars != null)
            foreach (GameObject voiture in ancien.cars)
                if (voiture != null) banque.voitures.Add(voiture);

        banque.arbres.Clear();
        foreach (string chemin in new[] { "Assets/SimplePoly World/Prefab/Natures/Tree/SPW_Natures_Tree_01.prefab", "Assets/SimplePoly World/Prefab/Natures/Tree/SPW_Natures_Tree_02.prefab" })
        {
            GameObject arbre = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (arbre != null) banque.arbres.Add(arbre);
        }

        EditorUtility.SetDirty(banque);
        Debug.Log("Banque : " + banque.icones.Count + " icônes, " + banque.batiments.Count + " bâtiments, " + banque.voitures.Count + " voitures, " + banque.arbres.Count + " arbres, police " + (banque.police != null ? banque.police.name : "absente"));
    }

    /// <summary>Retire de la scène l'interface de jeu de 2019 ; le menu de pause et les réglages sont gardés.</summary>
    static void RetirerAncienneInterface(GameObject jeu)
    {
        Menu menu = jeu.GetComponentInChildren<Menu>(true);
        if (menu == null) return;
        int retires = 0;
        foreach (string nom in AncienneInterface)
        {
            Transform t = menu.transform.Find(nom);
            if (t == null) continue;
            Object.DestroyImmediate(t.gameObject);
            retires++;
        }
        if (retires > 0) Debug.Log("Ancienne interface : " + retires + " éléments retirés de la scène.");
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

        // Brume légère au loin, pour donner de la profondeur aux montagnes.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.74f, 0.84f, 0.94f);
        RenderSettings.fogStartDistance = 700f;
        RenderSettings.fogEndDistance = 4200f;

        RemplirBanque(jeu);
        RetirerAncienneInterface(jeu);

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

    /// <summary>
    /// Unifie les matériaux des bâtiments et des voitures, qui viennent de plusieurs packs : tous mats
    /// (plus de reflets plastiques) et couleurs unies trop vives ramenées à une saturation raisonnable.
    /// L'opération peut être relancée sans effet supplémentaire.
    /// </summary>
    [MenuItem("City ShowDown/Harmoniser les matériaux des bâtiments")]
    public static void HarmoniserMateriaux()
    {
        const float SaturationMax = 0.62f;
        HashSet<Material> materiaux = new HashSet<Material>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            if (chemin.Contains("/Alentour/")) continue;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (prefab == null) continue;
            foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                    if (m != null && !AssetDatabase.GetAssetPath(m).StartsWith("Resources/")) materiaux.Add(m);
        }

        int mats = 0, adoucis = 0;
        System.Text.StringBuilder journal = new System.Text.StringBuilder();
        foreach (Material m in materiaux)
        {
            bool change = false;
            if (m.HasProperty("_Glossiness") && m.GetFloat("_Glossiness") > 0.05f) { m.SetFloat("_Glossiness", 0.05f); change = true; }
            if (m.HasProperty("_Metallic") && m.GetFloat("_Metallic") > 0f) { m.SetFloat("_Metallic", 0f); change = true; }
            if (change) mats++;

            // Seules les couleurs unies sont retouchées : un matériau texturé garde sa teinte blanche.
            if (m.HasProperty("_Color") && (!m.HasProperty("_MainTex") || m.mainTexture == null))
            {
                Color c = m.color;
                float h, sat, val;
                Color.RGBToHSV(c, out h, out sat, out val);
                // Les matériaux translucides sont des aides visuelles (aperçu, contour) : leur couleur vive est voulue.
                if (c.a >= 1f && sat > SaturationMax && val > 0.5f)
                {
                    Color adouci = Color.HSVToRGB(h, SaturationMax, Mathf.Min(val, 0.85f));
                    adouci.a = c.a;
                    journal.AppendLine("  " + m.name + " : " + c + " -> " + adouci);
                    m.color = adouci;
                    adoucis++;
                    change = true;
                }
            }
            if (change) EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Matériaux : " + materiaux.Count + " examinés, " + mats + " rendus mats, " + adoucis + " couleurs adoucies.\n" + journal);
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
