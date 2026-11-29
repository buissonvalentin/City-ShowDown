#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using Assets.Scripts.Others;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Outil de vérification, présent uniquement dans les builds de développement.
/// Lancé avec l'argument « -captures dossier », le jeu se pilote tout seul : menu, choix du mode,
/// partie, sauvegarde et rechargement, fin de partie, en prenant une capture d'écran à chaque étape.
/// Sans cet argument, il ne fait rien.
/// </summary>
public class CapturesAuto : MonoBehaviour
{
    string dossier;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Demarrer()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-captures");
        if (i < 0 || i + 1 >= args.Length) return;
        GameObject go = new GameObject("CapturesAuto");
        DontDestroyOnLoad(go);
        go.AddComponent<CapturesAuto>().dossier = args[i + 1];
    }

    IEnumerator Capturer(string nom)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dossier, nom + ".png"));
        yield return null;
        yield return null;
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(dossier);
        Application.logMessageReceived += (message, pile, type) =>
        {
            if (type == LogType.Exception || type == LogType.Error)
                File.AppendAllText(Path.Combine(dossier, "erreurs.txt"), type + " : " + message + "\n" + pile + "\n");
        };

        yield return new WaitForSecondsRealtime(2f);
        yield return Capturer("1-menu");

        MainMenu menu = FindObjectOfType<MainMenu>();
        menu.nouvellePartie.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("2-solo-ou-multi");

        menu.partieSolo.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("3-choix-du-mode");

        // Partie en sprint
        FindObjectOfType<Manager>().StartGame(ConfigPartie.Pour(ModeDeJeu.Sprint));
        yield return new WaitForSecondsRealtime(2f);
        yield return Capturer("4-debut-de-partie");
        EcrireEtatDuRendu();

        GameManager gm = FindObjectOfType<GameManager>();
        ConstruireVilleDeDemonstration(gm.ville);
        gm.Play();
        Time.timeScale = 30f;
        yield return new WaitForSecondsRealtime(6f);   // environ 12 tours
        Time.timeScale = 1f;
        gm.Pause();

        // Sauvegarde puis rechargement : les modèles 3D des bâtiments sont recréés à partir du fichier
        SavesManager.SaveGame(gm.ville);
        var saves = SavesManager.FetchSaves();
        SavesManager.LoadGame(saves[saves.Count - 1].Key);
        yield return new WaitForSecondsRealtime(1.5f);
        gm = FindObjectOfType<GameManager>();
        yield return Capturer("5-partie-rechargee");

        FindObjectOfType<HudPartie>().BasculerPanneau();
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("6-defis");
        FindObjectOfType<HudPartie>().BasculerPanneau();

        Transform canvasJeu = GameObject.Find("Canvas Menu").transform;
        canvasJeu.Find("BoxLois").gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("7-lois");
        canvasJeu.Find("BoxLois").gameObject.SetActive(false);

        gm.Play();
        Time.timeScale = 30f;
        yield return new WaitForSecondsRealtime(8f);
        Time.timeScale = 1f;
        yield return Capturer("8-en-jeu");

        // Vue d'ensemble de la carte et de son décor
        Transform cam = Camera.main.transform;
        Vector3 position = cam.position;
        Quaternion rotation = cam.rotation;
        FindObjectOfType<MouseRayCast>().enabled = false;
        cam.position = new Vector3(600f, 700f, -450f);
        cam.rotation = Quaternion.Euler(42f, 0f, 0f);
        yield return Capturer("8b-vue-d-ensemble");
        cam.position = new Vector3(330f, 60f, 330f);
        cam.rotation = Quaternion.Euler(30f, -70f, 0f);
        yield return Capturer("8c-ville");
        cam.position = position;
        cam.rotation = rotation;
        FindObjectOfType<MouseRayCast>().enabled = true;

        gm.FinDePartie();
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("9-fin-de-partie");

        File.WriteAllText(Path.Combine(dossier, "termine.txt"), "ok");
        Application.Quit();
    }

    /// <summary>Note ce qui éclaire et compose la scène, pour comprendre un rendu inattendu.</summary>
    void EcrireEtatDuRendu()
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("qualité " + QualitySettings.GetQualityLevel() + " (" + QualitySettings.names[QualitySettings.GetQualityLevel()] + ")  espace couleur " + QualitySettings.activeColorSpace);
        sb.AppendLine("ambiance " + RenderSettings.ambientMode + " " + RenderSettings.ambientLight + " intensité " + RenderSettings.ambientIntensity + "  brouillard " + RenderSettings.fog + " " + RenderSettings.fogColor);
        UnityEngine.Rendering.SphericalHarmonicsL2 sh = RenderSettings.ambientProbe;
        sb.AppendLine("sonde d'ambiance (termes constants R, V, B) " + sh[0, 0] + " " + sh[1, 0] + " " + sh[2, 0] + "  réflexions " + RenderSettings.defaultReflectionMode + " x" + RenderSettings.reflectionIntensity);
        sb.AppendLine("API graphique " + SystemInfo.graphicsDeviceType + "  " + SystemInfo.graphicsDeviceName);
        foreach (Light l in FindObjectsOfType<Light>())
            sb.AppendLine("lumière " + l.name + " " + l.type + " couleur " + l.color + " intensité " + l.intensity + " active " + l.isActiveAndEnabled);
        foreach (Camera c in Camera.allCameras)
            sb.AppendLine("caméra " + c.name + " pos " + c.transform.position + " hdr " + c.allowHDR + " fond " + c.clearFlags + " " + c.backgroundColor + " composants " + c.GetComponents<Component>().Length);
        Camera cam = Camera.main;
        if (cam != null)
        {
            foreach (Component comp in cam.GetComponents<Component>()) sb.AppendLine("  composant caméra : " + comp.GetType().Name);
            RaycastHit hit;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, 5000f))
            {
                Renderer r = hit.collider.GetComponent<Renderer>();
                sb.AppendLine("au centre de l'écran : " + hit.collider.name + " (parent " + (hit.collider.transform.parent != null ? hit.collider.transform.parent.name : "-") + ") à " + hit.distance);
                if (r != null && r.sharedMaterial != null)
                    sb.AppendLine("  matériau " + r.sharedMaterial.name + " shader " + r.sharedMaterial.shader.name + " couleur " + (r.sharedMaterial.HasProperty("_Color") ? r.sharedMaterial.color.ToString() : "?") + " supporté " + r.sharedMaterial.shader.isSupported);
            }
            Plane[] plans = GeometryUtility.CalculateFrustumPlanes(cam);
            int n = 0;
            foreach (Renderer r in FindObjectsOfType<Renderer>())
            {
                if (!r.enabled || !GeometryUtility.TestPlanesAABB(plans, r.bounds)) continue;
                if (n++ > 25) break;
                Material m = r.sharedMaterial;
                sb.AppendLine("  visible : " + r.name + " (" + r.GetType().Name + ") bounds " + r.bounds.size + " mat " + (m != null ? m.name + " / " + m.shader.name + (m.HasProperty("_Color") ? " " + m.color : "") : "null"));
            }
        }
        File.WriteAllText(Path.Combine(dossier, "rendu.txt"), sb.ToString());
    }

    /// <summary>Petite ville posée directement dans la simulation, le long de la route de sortie.</summary>
    static void ConstruireVilleDeDemonstration(Ville v)
    {
        int y = Ville.SortieY;
        for (int x = 1; x <= 60; x++) v.PlacerUnAmenagement(Catalogue.Creer("Route", x, y));
        string[] auDessus = { "Tous Allo", "Parc Eolienne", "Ferme Bio", "Usine De recyclage", "Ecole", "Le Buisson", "Caffe", "Petit Bureau", "Cinéma", "Merry Chrismas" };
        int curseur = 1;
        foreach (string nom in auDessus)
        {
            Amenagement a = Catalogue.Creer(nom);
            a.PosX = curseur;
            a.PosY = y - a.Taille;
            if (v.PlacerUnAmenagement(a)) curseur += a.Taille;
        }
        string[] enDessous = { "Immeuble d'Ouvriers", "Immeuble d'Ouvriers", "Immeuble Moyenne", "Immeuble Moyenne", "Immeuble Moyenne", "Immeuble de Luxe", "Résidence Moyenne", "Maison Aisée" };
        curseur = 1;
        foreach (string nom in enDessous)
        {
            Amenagement a = Catalogue.Creer(nom, curseur, y + 1);
            if (v.PlacerUnAmenagement(a)) curseur += a.Taille;
        }
    }
}
#endif
