#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Assets.Scripts.Others;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Outil de vérification, présent uniquement dans les builds de développement.
/// Lancé avec « -captures dossier », le jeu se pilote tout seul (menu, tutoriel, construction, panneaux,
/// sauvegarde et rechargement, fin de partie) en prenant une capture d'écran à chaque étape.
/// Avec « -catalogue » en plus, il pose un exemplaire de chaque bâtiment pour en vérifier l'allure.
/// Sans ces arguments, il ne fait rien.
/// </summary>
public class CapturesAuto : MonoBehaviour
{
    string dossier;
    bool catalogue;
    bool portes;
    bool entrees;
    bool plans;
    bool scenes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Demarrer()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-captures");
        if (i < 0 || i + 1 >= args.Length) return;
        GameObject go = new GameObject("CapturesAuto");
        DontDestroyOnLoad(go);
        CapturesAuto c = go.AddComponent<CapturesAuto>();
        c.dossier = args[i + 1];
        c.catalogue = Array.IndexOf(args, "-catalogue") >= 0;
        c.portes = Array.IndexOf(args, "-portes") >= 0;
        c.entrees = Array.IndexOf(args, "-entrees") >= 0;
        c.plans = Array.IndexOf(args, "-plans") >= 0;
        if (c.plans) c.catalogue = true;
        c.scenes = Array.IndexOf(args, "-scenes") >= 0;
        if (c.scenes) c.catalogue = true;
    }

    IEnumerator Capturer(string nom)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dossier, nom + ".png"));
        RelverLesTextesQuiDebordent(nom);
        yield return null;
        yield return null;
    }

    readonly HashSet<string> debordementsVus = new HashSet<string>();

    /// <summary>
    /// Note dans textes.txt chaque texte affiché qui dépasse de sa case : la case est le premier parent qui a un fond
    /// (ou un masque) ; le texte dépasse si, une fois mis en page, il est plus large ou plus haut qu'elle.
    /// </summary>
    void RelverLesTextesQuiDebordent(string capture)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        Vector3[] coins = new Vector3[4];
        foreach (UnityEngine.UI.Text t in FindObjectsOfType<UnityEngine.UI.Text>())
        {
            if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text) || t.color.a < 0.05f) continue;
            Canvas canvas = t.canvas;
            if (canvas == null || !canvas.isActiveAndEnabled) continue;
            CanvasGroup groupe = t.GetComponentInParent<CanvasGroup>();
            if (groupe != null && groupe.alpha < 0.05f) continue;
            RectTransform caseDuTexte = null;
            for (Transform p = t.transform.parent; p != null && caseDuTexte == null; p = p.parent)
            {
                UnityEngine.UI.Image fond = p.GetComponent<UnityEngine.UI.Image>();
                if ((fond != null && fond.enabled && fond.color.a > 0.05f) || p.GetComponent<UnityEngine.UI.RectMask2D>() != null) caseDuTexte = p as RectTransform;
            }
            if (caseDuTexte == null || t.GetComponentInParent<UnityEngine.UI.ScrollRect>() != null) continue;
            Rect propre = t.rectTransform.rect;
            if (propre.width < 1f || propre.height < 1f) continue;
            float echelle = t.rectTransform.lossyScale.x;
            bool plie = t.horizontalOverflow == HorizontalWrapMode.Wrap;
            TextGenerationSettings reglages = t.GetGenerationSettings(new Vector2(plie ? propre.width : 0f, 0f));
            reglages.resizeTextForBestFit = false;
            int taille = t.fontSize;
            if (t.resizeTextForBestFit) { taille = Mathf.Max(1, t.resizeTextMinSize); reglages.fontSize = taille; }
            TextGenerator generateur = new TextGenerator();
            float largeur = generateur.GetPreferredWidth(t.text, reglages) / t.pixelsPerUnit;
            float hauteur = generateur.GetPreferredHeight(t.text, reglages) / t.pixelsPerUnit;
            if (plie) largeur = Mathf.Min(largeur, propre.width);
            // Où tombe le texte : dans son propre cadre, calé selon son alignement.
            t.rectTransform.GetWorldCorners(coins);
            float gauche = coins[0].x, bas = coins[0].y, droite = coins[2].x, haut = coins[2].y;
            int colonne = (int)t.alignment % 3, rangee = (int)t.alignment / 3;
            float l = largeur * echelle, h = hauteur * echelle;
            float x0 = colonne == 0 ? gauche : colonne == 1 ? (gauche + droite - l) / 2f : droite - l;
            float y1 = rangee == 0 ? haut : rangee == 1 ? (haut + bas + h) / 2f : bas + h;
            caseDuTexte.GetWorldCorners(coins);
            float marge = 3f * echelle;
            float depasseX = Mathf.Max(coins[0].x - x0, x0 + l - coins[2].x), depasseY = Mathf.Max(coins[0].y - (y1 - h), y1 - coins[2].y);
            if (depasseX <= marge && depasseY <= marge) continue;
            string chemin = t.name;
            for (Transform p = t.transform.parent; p != null && chemin.Length < 110; p = p.parent) chemin = p.name + "/" + chemin;
            string extrait = t.text.Replace("\n", " / ");
            if (extrait.Length > 70) extrait = extrait.Substring(0, 70) + "…";
            string ligne = chemin + " | « " + extrait + " » | dépasse de " + Mathf.RoundToInt(Mathf.Max(0f, depasseX) / echelle) + " en large, " + Mathf.RoundToInt(Mathf.Max(0f, depasseY) / echelle) + " en haut";
            if (debordementsVus.Add(chemin + extrait)) sb.AppendLine(capture + " | " + ligne);
        }
        if (sb.Length > 0) File.AppendAllText(Path.Combine(dossier, "textes.txt"), sb.ToString());
    }

    static void Viser(Vector3 position, Vector3 angles)
    {
        Transform cam = Camera.main.transform;
        cam.position = position;
        cam.rotation = Quaternion.Euler(angles);
    }

    static void Regarder(Vector3 position, Vector3 cible)
    {
        Transform cam = Camera.main.transform;
        cam.position = position;
        cam.rotation = Quaternion.LookRotation(cible - position);
    }

    /// <summary>Compte les images affichées pendant ce temps réel, et rend la cadence (images par seconde).</summary>
    static IEnumerator Cadence(float secondes, System.Action<float> resultat)
    {
        float debut = Time.realtimeSinceStartup;
        int images = 0;
        while (Time.realtimeSinceStartup - debut < secondes) { images++; yield return null; }
        resultat(images / Mathf.Max(0.001f, Time.realtimeSinceStartup - debut));
    }

    /// <summary>Dépôt de cars, drapeau de la mairie, fleuve creusé, ponts et voie ferrée, vus de près.</summary>
    IEnumerator Animations(GameManager gm)
    {
        Ville v = gm.ville;
        // La fin du mandat ne doit pas tomber pendant les prises de vue, et le rythme d'affichage ne doit pas
        // dépendre de l'écran (synchronisation verticale coupée, comme pour les parties d'essai).
        gm.RepousserLaFin(3600f);
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
        int ligne = Ville.SortieY, rive = -1;
        for (int x = 0; x < v.Map.Taille && rive < 0; x++) if (v.Map.NatureEn(x, ligne) == Nature.Eau) rive = x;
        // La rue principale franchit le fleuve, et un dépôt de cars s'installe le long de cette rue.
        int bout = Mathf.Min((rive > 0 ? rive : 40) + 16, v.Map.Taille - 2);
        DevisRoute versLEst = Reseau.Evaluer(v, Reseau.TraceEnEquerre(new Vector2Int(1, ligne), new Vector2Int(bout, ligne)), "Route");
        if (versLEst.Nouvelles.Count > 0 && versLEst.Constructible) Reseau.Construire(v, versLEst);
        Amenagement depot = null;
        string refus = "";
        // Première place libre le long de la rue, d'un côté ou de l'autre.
        for (int x = 3; x < v.Map.Taille - 6 && depot == null; x++)
            for (int cote = 0; cote < 2 && depot == null; cote++)
            {
                Amenagement a = ProjectRoquesAndBuiBui.Catalogue.Creer("Parking");
                a.PosX = x;
                a.PosY = cote == 0 ? ligne + 1 : ligne - a.Taille;
                v.OrienterVersLaRoute(a);
                string raison = v.RaisonDuRefus(a);
                if (raison == null && v.PlacerUnAmenagement(a)) depot = a;
                else if (raison != null && refus.Length < 400 && !refus.Contains(raison)) refus += " [" + raison + "]";
            }
        SavesManager.PopulateMap(v);
        string notes = "rive en colonne " + rive + ", dépôt " + (depot != null ? "posé en " + depot.PosX + "," + depot.PosY : "non posé :" + refus) + "\n";
        // Les notes sont écrites au fur et à mesure : une prise de vue interrompue laisse ce qu'elle a constaté.
        System.Action noter = () => File.WriteAllText(Path.Combine(dossier, "animations.txt"), notes);

        // Le dépôt d'abord, jeu en pause : ses cars sont tous à leur place, et le premier départ se fait sous
        // l'objectif. (Pris plus tard, le premier car est déjà en tournée et le suivant attend son retour.)
        gm.Pause();
        Circulation circulation = Circulation.Instance;
        if (depot != null && circulation != null)
        {
            Vector3 cour = Placement.CentreEmprise(depot, 0f);
            Regarder(cour + new Vector3(-8f, 46f, -58f), cour + new Vector3(0f, 0f, -6f));
            yield return new WaitForSecondsRealtime(3f);
            InterfaceJeu.Instance.FermerPanneaux();
            yield return Capturer("15f-depot-de-cars");
            int sortis = circulation.CarsSortisDuDepot;
            notes += "avant le départ : " + circulation.EtatDesCars(v) + "\n";
            noter();
            gm.Play();
            gm.Vitesse = 1f;
            // Un car quitte sa place : on le prend dans l'allée, puis au portail, barrière levée.
            // (Les attentes sont comptées en temps réel : elles ne s'allongent pas si l'affichage ralentit.)
            float debut = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - debut < 90f && circulation.CarsSortisDuDepot == sortis) yield return null;
            bool parti = circulation.CarsSortisDuDepot > sortis;
            notes += (parti ? "un car est parti" : "AUCUN car n'est parti") + " après " + (Time.realtimeSinceStartup - debut).ToString("0.0") + " s : " + circulation.EtatDesCars(v) + "\n";
            noter();
            yield return new WaitForSecondsRealtime(1.2f);
            InterfaceJeu.Instance.FermerPanneaux();
            yield return Capturer("15g-car-qui-quitte-sa-place");
            debut = Time.realtimeSinceStartup;
            while (parti && Time.realtimeSinceStartup - debut < 30f && circulation.BarriereLaPlusLevee < 60f) yield return null;
            yield return Capturer("15h-car-au-portail");
            notes += "au portail : barrière levée de " + circulation.BarriereLaPlusLevee.ToString("0") + "° après " + (Time.realtimeSinceStartup - debut).ToString("0.0") + " s\n";
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capturer("15i-car-dans-la-rue");
            notes += "cars sortis : " + circulation.CarsSortisDuDepot + ", garés : " + circulation.CarsAuDepot + "\n";
            noter();
            // Son retour : on accélère jusqu'à ce qu'il se range.
            int rentres = circulation.CarsRentresAuDepot;
            gm.Vitesse = 6f;
            debut = Time.realtimeSinceStartup;
            while (parti && Time.realtimeSinceStartup - debut < 120f && circulation.CarsRentresAuDepot == rentres) yield return null;
            gm.Vitesse = 1f;
            yield return new WaitForSecondsRealtime(0.5f);
            InterfaceJeu.Instance.FermerPanneaux();
            yield return Capturer("15j-car-rentre-au-depot");
            notes += "cars rentrés : " + circulation.CarsRentresAuDepot + ", garés : " + circulation.CarsAuDepot + ", en tournée : " + circulation.CarsEnTournee
                + " (attente du retour : " + (Time.realtimeSinceStartup - debut).ToString("0") + " s à vitesse ×6)\n";
            noter();
        }
        gm.Play();
        gm.Vitesse = 1f;
        yield return new WaitForSecondsRealtime(1f);

        // Le panneau du mandat s'ouvre de lui-même au bilan du trimestre : la cadence avec, puis sans.
        float cadence = 0f;
        InterfaceJeu.Instance.OuvrirPanneau("Mandat");
        yield return Cadence(3f, c => cadence = c);
        notes += "cadence, panneau du mandat ouvert : " + cadence.ToString("0") + " images/s\n";
        InterfaceJeu.Instance.FermerPanneaux();
        yield return Cadence(3f, c => cadence = c);
        notes += "cadence, panneaux fermés : " + cadence.ToString("0") + " images/s\n";
        noter();
        Relief3D relief = Relief3D.Instance;
        if (relief != null) notes += "lit creusé : " + relief.LitCreuse + ", routes sur l'eau : " + relief.RoutesSurLEau + ", ponts : " + relief.PontsPoses + "\n";

        if (rive > 0)
        {
            // La caméra se place au-dessus de l'eau : le lit serpente, et les rives sont bâties.
            float zPont = ligne * 10f + 5f;
            bool lit = relief != null && relief.LitCreuse;
            System.Func<float, float, Vector3> surLEau = (z, hauteur) => new Vector3(lit ? relief.MilieuDuLit(z) : (rive + 1) * 10f, hauteur, z);
            Vector3 pont = surLEau(zPont, 0f);
            Regarder(surLEau(zPont - 48f, 19f), pont);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capturer("15a-pont");
            Regarder(surLEau(zPont - 24f, 1.2f), pont + new Vector3(0f, 0.8f, 0f));
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capturer("15b-pont-au-ras-de-l-eau");
            Regarder(surLEau(zPont - 150f, 52f) + new Vector3(-30f, 0f, 0f), surLEau(zPont - 70f, 0f));
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capturer("15c-fleuve-et-berges");
            int rive0 = -1;
            for (int x = 0; x < v.Map.Taille && rive0 < 0; x++) if (v.Map.NatureEn(x, 0) == Nature.Eau) rive0 = x;
            if (rive0 > 0)
            {
                Vector3 aval = new Vector3((rive0 + 1) * 10f, 0f, 0f);
                Regarder(aval + new Vector3(-46f, 26f, 60f), aval + new Vector3(0f, -1f, -4f));
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capturer("15d-bout-du-fleuve");
                Regarder(aval + new Vector3(-30f, 60f, -90f), aval + new Vector3(0f, 0f, 10f));
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capturer("15d2-bout-du-fleuve-vu-du-decor");
            }
        }

        if (Drapeau.Hisses.Count > 0)
        {
            Drapeau drapeau = Drapeau.Hisses[0];
            Vector3 pied = drapeau.Pied;
            notes += "drapeau : pied en " + pied + ", sur le toit : " + drapeau.SurLeToit + ", battement " + drapeau.Battement.ToString("0.000") + "\n";
            Regarder(pied + new Vector3(-16f, 9f, -22f), pied + new Vector3(0f, 4f, 0f));
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Capturer("15e-drapeau");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capturer("15e2-drapeau-un-instant-plus-tard");
            Regarder(pied + new Vector3(-50f, 45f, -70f), pied);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capturer("15e3-mairie-et-drapeau");
        }
        else notes += "aucun drapeau hissé\n";

        // La voie ferrée : le tunnel du sud (à vide, puis avec un train), la tranchée et son mur le long de la
        // carte, les collines du nord ; et, à l'ouest, l'ancien passage à niveau du décor.
        float voie = Desserte.XDeLaVoie;
        InterfaceJeu.Instance.FermerPanneaux();
        Desserte desserte = Desserte.Instance;
        if (desserte != null) notes += "entrées de tunnel : " + desserte.EntreesDeTunnel + ", mur de soutènement : " + desserte.MurDeSoutenementPose + ", passage à niveau retiré : " + desserte.PassageANiveauRetire + "\n";
        Regarder(new Vector3(voie - 34f, 15f, -128f), new Vector3(voie, 3f, -178f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("15k-tunnel-du-sud");
        if (desserte != null)
        {
            desserte.FairePasserMaintenant();
            bool vu = false, horsVoie = false;
            float guet = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - guet < 80f && !vu)
            {
                float zt = desserte.ZDuTrain;
                vu = !float.IsNaN(zt) && zt > -212f && zt < -150f;
                horsVoie |= !desserte.TrainSurSaVoie;
                if (!vu) yield return null;
            }
            yield return Capturer("15k2-train-au-tunnel-du-sud");
            notes += "train vu à l'entrée du tunnel : " + vu + ", train hors de sa voie : " + horsVoie + "\n";
            noter();
        }
        Regarder(new Vector3(voie - 16f, 7f, -150f), new Vector3(voie, 3f, -179f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("15k3-entree-du-tunnel-de-pres");
        Regarder(new Vector3(voie - 52f, 26f, 96f), new Vector3(voie + 2f, 2f, 152f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("15k4-tranchee-et-mur");
        Regarder(new Vector3(voie - 26f, 9f, 120f), new Vector3(voie + 3f, 2f, 160f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("15k5-mur-de-soutenement-de-pres");
        Regarder(new Vector3(voie - 70f, 44f, 1175f), new Vector3(voie, 5f, 1290f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("15k6-tunnels-du-nord");
        Regarder(new Vector3(voie - 30f, 14f, 1270f), new Vector3(voie, 3f, 1300f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("15k7-entre-deux-collines");
        Regarder(new Vector3(-50f, 44f, 850f), new Vector3(-108f, 0f, 910f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("15l-ancien-passage-a-niveau");
        noter();
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(dossier);
        Manager.GraineForcee = 5;
        // Le pilotage doit avancer même si une autre fenêtre a le focus.
        Application.runInBackground = true;
        Application.logMessageReceived += (message, pile, type) =>
        {
            if (type == LogType.Exception || type == LogType.Error)
                File.AppendAllText(Path.Combine(dossier, "erreurs.txt"), type + " : " + message + "\n" + pile + "\n");
        };
        yield return new WaitForSecondsRealtime(2f);
        if (entrees) yield return Entrees();
        else if (portes) yield return Portes();
        else if (catalogue) yield return Catalogue3D();
        else yield return Parcours();
        File.WriteAllText(Path.Combine(dossier, "termine.txt"), "ok");
        Application.Quit();
    }

    IEnumerator Parcours()
    {
        yield return Capturer("01-menu");
        MainMenu menu = FindObjectOfType<MainMenu>();
        // La page d'accueil est animée : une seconde vue un peu plus tard, puis les paramètres (aller et retour).
        yield return new WaitForSecondsRealtime(6f);
        yield return Capturer("01a-menu-plus-tard");
        menu.charger.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("01d-sauvegardes");
        UnityEngine.UI.Button retourDesParties = null;
        SauvegardesBox parties = FindObjectOfType<SauvegardesBox>();
        if (parties != null) foreach (UnityEngine.UI.Button b in parties.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == "Retour") retourDesParties = b;
        if (retourDesParties != null) retourDesParties.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.3f);
        menu.parametres.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("01b-parametres");
        SettingsBox reglages = FindObjectOfType<SettingsBox>();
        if (reglages != null) reglages.Retour();
        yield return new WaitForSecondsRealtime(0.3f);
        bool revenu = menu.transform.Find("BoxMainMenu").gameObject.activeInHierarchy && FindObjectOfType<SettingsBox>() == null;
        File.WriteAllText(Path.Combine(dossier, "parametres.txt"), revenu ? "retour au menu : oui" : "retour au menu : NON");
        yield return Capturer("01c-retour-des-parametres");
        menu.nouvellePartie.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);
        menu.partieSolo.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("02-choix-du-mode");

        // Le salon du duel : avant d'y entrer, puis ouvert en tant qu'hôte (personne ne s'y connecte).
        ChoixModeBox choix = FindObjectOfType<ChoixModeBox>();
        if (choix != null)
        {
            choix.gameObject.SetActive(false);
            SalonDuelBox salonDuel = SalonDuelBox.Ouvrir(choix.transform.parent, null);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capturer("02b-salon-duel");
            PartieDuel.Heberger("Capture", ModeDeJeu.Sprint);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capturer("02c-salon-ouvert");
            PartieDuel.Quitter();
            salonDuel.gameObject.SetActive(false);
        }

        // Partie en sprint, avec le tutoriel
        Tutoriel.Demande = true;
        FindObjectOfType<Manager>().StartGame(ConfigPartie.Pour(ModeDeJeu.Sprint));
        yield return new WaitForSecondsRealtime(2f);
        GameManager gm = FindObjectOfType<GameManager>();
        InterfaceJeu ui = InterfaceJeu.Instance;
        MouseRayCast souris = FindObjectOfType<MouseRayCast>();
        Tutoriel tuto = FindObjectOfType<Tutoriel>();
        yield return Capturer("03-debut-tutoriel");
        souris.enabled = false;
        Vector3 positionDepart = Camera.main.transform.position;
        Quaternion rotationDepart = Camera.main.transform.rotation;
        Viser(new Vector3(32f, 26f, 415f), new Vector3(52f, 270f, 0f));
        yield return new WaitForSecondsRealtime(0.3f);
        yield return Capturer("03b-route-d-entree");
        Camera.main.transform.position = positionDepart;
        Camera.main.transform.rotation = rotationDepart;
        souris.enabled = true;

        // Étape « tracez une route » : on avance le tutoriel et on montre un tracé
        tuto.Suivant();
        gm.Play();
        yield return new WaitForSecondsRealtime(0.3f);
        ui.ChoisirFamille("Routes", true);
        souris.MontrerTracePourCapture(new Vector2Int(1, Ville.SortieY), new Vector2Int(9, Ville.SortieY - 5));
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Capturer("04-tutoriel-route");
        souris.FinDuTracePourCapture();
        souris.Annuler();
        tuto.Terminer();

        // Menu de construction et son infobulle
        ui.ChoisirFamille("Logements", true);
        Infobulle bulle = ui.Repere("Carte:Immeuble Moyenne") != null ? ui.Repere("Carte:Immeuble Moyenne").GetComponent<Infobulle>() : null;
        ui.PositionInfobulleForcee = new Vector2(Screen.width * 0.62f, Screen.height * 0.62f);
        if (bulle != null) ui.MontrerInfobulle(bulle);
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Capturer("05-menu-construction");
        if (bulle != null) ui.CacherInfobulle(bulle);
        ui.ChoisirFamille("Ressources", true);
        bulle = ui.Repere("Carte:Centrale à Charbon") != null ? ui.Repere("Carte:Centrale à Charbon").GetComponent<Infobulle>() : null;
        if (bulle != null) ui.MontrerInfobulle(bulle);
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Capturer("06-menu-ressources");
        if (bulle != null) ui.CacherInfobulle(bulle);
        ui.PositionInfobulleForcee = null;
        ui.FermerPanneaux();

        // Une petite ville, posée directement dans la simulation
        ConstruireVilleDeDemonstration(gm.ville);
        SavesManager.PopulateMap(gm.ville);
        gm.Vitesse = 20f;
        yield return new WaitForSecondsRealtime(8f);
        gm.Vitesse = 1f;
        souris.enabled = false;
        Viser(new Vector3(330f, 95f, 300f), new Vector3(40f, 300f, 0f));
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Capturer("07-ville");
        Viser(new Vector3(120f, 34f, 392f), new Vector3(24f, 250f, 0f));
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Capturer("08-rue");
        // Vues rasantes vers le lointain : c'est là qu'un contour mal réglé se met à grésiller sur le sol.
        Viser(new Vector3(140f, 20f, 395f), new Vector3(7f, 255f, 0f));
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("08b-horizon");
        Viser(new Vector3(60f, 30f, 60f), new Vector3(9f, 40f, 0f));
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("08c-horizon");
        // Les habitants : on se place à l'heure des départs au travail, on laisse la rue se remplir, on en suit un.
        Ambiance.AllerA(0.03f);
        Pietons pietons = FindObjectOfType<Pietons>();
        Transform passant = null;
        for (int essai = 0; essai < 60 && passant == null; essai++)
        {
            yield return new WaitForSecondsRealtime(1f);
            if (pietons != null) passant = pietons.SuivreUnPassant();
        }
        if (passant != null)
        {
            // De face, depuis la chaussée, à hauteur de premier étage ; puis de plus haut, comme on joue.
            Vector3 cible = passant.position + Vector3.up * 1.8f;
            Vector3 oeil = passant.position + passant.forward * 11f - passant.right * 5f + Vector3.up * 5f;
            Viser(oeil, Quaternion.LookRotation(cible - oeil).eulerAngles);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capturer("08d-passant-de-pres");
            if (passant != null)
            {
                oeil = passant.position + passant.forward * 26f - passant.right * 14f + Vector3.up * 30f;
                Viser(oeil, Quaternion.LookRotation(passant.position - oeil).eulerAngles);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Capturer("08e-passants-dans-la-rue");
            }
        }
        // Quelqu'un au travail dans un lieu de plein air (la ferme de la ville de démonstration), puis une vue des lanternes.
        Ambiance.AllerA(0.30f);
        Transform auTravail = null;
        for (int essai = 0; essai < 12 && auTravail == null; essai++)
        {
            yield return new WaitForSecondsRealtime(1f);
            if (pietons != null) auTravail = pietons.SuivreUnPassant(true);
        }
        if (auTravail == null && pietons != null)
        {
            auTravail = pietons.EssaiDeTravailDehors(gm.ville);
            yield return new WaitForSecondsRealtime(4f);
        }
        if (auTravail != null)
        {
            Vector3 oeil = auTravail.position + new Vector3(10f, 9f, -14f);
            Viser(oeil, Quaternion.LookRotation(auTravail.position + Vector3.up * 1.5f - oeil).eulerAngles);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capturer("08f-au-travail-dehors");
        }
        Viser(new Vector3(150f, 46f, 330f), new Vector3(32f, 12f, 0f));
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("08g-lanternes");
        // Réactions aux événements : une grève (piquet devant le plus gros employeur), puis un festival (foule devant un monument).
        string reactions = "";
        Amenagement mairieDeLaVille = null, monument = null;
        foreach (Amenagement a in gm.ville.Amenagements)
        {
            if (a.Nom == "Centrale à Charbon") mairieDeLaVille = a;   // le plus gros employeur de la ville de démonstration
            if (a.Nom == "Le Buisson") monument = a;
        }
        if (pietons != null && mairieDeLaVille != null)
        {
            Ambiance.AllerA(0.30f);
            gm.ville.DeclencherEvenement(TypeEvenement.Greve);
            // La porte de la centrale donne sur la rue, au nord : on se place au-dessus de la rue, tourné vers elle.
            Vector3 centre = Placement.CentreEmprise(mairieDeLaVille, 0f) + new Vector3(0f, 0f, mairieDeLaVille.Taille * 5f);
            Vector3 oeil = centre + new Vector3(10f, 26f, 34f);
            Viser(oeil, Quaternion.LookRotation(centre - oeil).eulerAngles);
            int manifestants = 0;
            // La grève ne dure que trois mois : on photographie dès que quelques manifestants sont arrivés.
            for (int essai = 0; essai < 28; essai++)
            {
                yield return new WaitForSecondsRealtime(1f);
                manifestants = Mathf.Max(manifestants, pietons.NombreAttroupes);
                if (pietons.NombreAttroupes >= 3 || (essai >= 22 && pietons.NombreAttroupes >= 1)) break;
            }
            yield return Capturer("08h-greve");
            reactions += "grève : " + manifestants + " grévistes attroupés devant leur lieu de travail ou la mairie ; ";
        }
        if (pietons != null && monument != null)
        {
            Ambiance.AllerA(0.66f);
            gm.ville.DeclencherEvenement(TypeEvenement.Festival);
            Vector3 centre = Placement.CentreEmprise(monument, 0f);
            Vector3 oeil = centre + new Vector3(8f, 30f, 46f);
            Viser(oeil, Quaternion.LookRotation(centre + new Vector3(0f, 0f, 16f) - oeil).eulerAngles);
            int foule = 0;
            for (int essai = 0; essai < 55; essai++)
            {
                yield return new WaitForSecondsRealtime(1f);
                foule = Mathf.Max(foule, pietons.NombreAttroupes);
                if (pietons.NombreAttroupes >= 3) break;
            }
            yield return Capturer("08i-festival");
            reactions += "festival : " + foule + " personnes devant un monument";
        }
        File.WriteAllText(Path.Combine(dossier, "passants-reactions.txt"), reactions);
        if (pietons != null)
            File.WriteAllText(Path.Combine(dossier, "passants-details.txt"), pietons.NombreSurPlace + " personnes à vue sur leur lieu, " + pietons.LanternesAllumees + " lanternes allumées");
        File.WriteAllText(Path.Combine(dossier, "passants.txt"), pietons == null ? "pas de passants" : pietons.NombreVisibles + " dans la rue sur " + pietons.NombreRecenses + " personnes suivies, pour " + gm.ville.Population + " habitants");
        if (pietons != null) pietons.Cacher();
        Viser(new Vector3(380f, 150f, 415f), new Vector3(48f, 270f, 0f));
        souris.enabled = true;
        gm.Pause();

        // Sauvegarde puis rechargement : les modèles 3D sont recréés à partir du fichier
        SavesManager.SaveGame(gm.ville);
        var saves = SavesManager.FetchSaves();
        SavesManager.LoadGame(saves[saves.Count - 1].Key);
        yield return new WaitForSecondsRealtime(1.5f);
        gm = FindObjectOfType<GameManager>();
        yield return Capturer("09-partie-rechargee");

        // Un bilan de trimestre, pour voir le tampon, les cartes de l'UE et les décrets.
        if (gm.ville.DureeDuTrimestre > 0 && gm.ville.Bilans.Count < 3)
        {
            gm.ville.RendreLeBilan();
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Capturer("10-bilan-de-trimestre");
        }
        foreach (string panneau in new[] { "Ville", "Lois", "Mandat", "Defis" })
        {
            ui.OuvrirPanneau(panneau);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capturer("10-panneau-" + panneau.ToLower());
        }
        ui.FermerPanneaux();

        // Fiche d'un bâtiment
        foreach (Amenagement a in gm.ville.Amenagements)
        {
            if (!(a is Commercant)) continue;
            ui.MontrerFiche(a);
            break;
        }
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Capturer("11-fiche-batiment");

        // Fiche d'un logement améliorable, puis une avenue tracée sur la rue et la rivière vue de près
        foreach (Amenagement a in gm.ville.Amenagements)
        {
            if (gm.ville.AmeliorationPossible(a) == null) continue;
            ui.MontrerFiche(a);
            break;
        }
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Capturer("11b-fiche-amelioration");
        ui.CacherFiche();

        // Outil d'amélioration : les bâtiments améliorables s'entourent de vert ou de gris
        souris.ToggleUpgradeMode();
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Capturer("11e-outil-ameliorer");
        souris.Annuler();

        // Note au crayon avant la pose : une usine tenue près des logements, sans la souris.
        BuildingInventory inventaire = FindObjectOfType<BuildingInventory>();
        Vector2Int libre = new Vector2Int(-1, -1);
        Amenagement voisin = null;
        foreach (Amenagement a in gm.ville.Amenagements)
        {
            if (!(a is Logement) || !a.EstConnecte) continue;
            for (int dy = -8; dy <= 8 && libre.x < 0; dy++)
                for (int dx = -8; dx <= 8 && libre.x < 0; dx++)
                {
                    Amenagement essai = ProjectRoquesAndBuiBui.Catalogue.Creer("Usine De recyclage", a.PosX + dx, a.PosY + dy);
                    gm.ville.OrienterVersLaRoute(essai);
                    if (gm.ville.RaisonDuRefus(essai) == null && gm.ville.Map.SeraitRelie(essai)) { libre = new Vector2Int(a.PosX + dx + 1, a.PosY + dy + 1); voisin = a; }
                }
            if (libre.x >= 0) break;
        }
        string phase1 = "";
        if (libre.x >= 0)
        {
            Viser(new Vector3(libre.x * 10f + 95f, 80f, libre.y * 10f), new Vector3(46f, 270f, 0f));
            souris.SetAmenagement(inventaire.GetPrefebBuilding("Usine De recyclage"));
            souris.CaseForcee = libre;
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capturer("11f-note-avant-la-pose");
            phase1 += "note " + (souris.BilanVise != null ? string.Join(" | ", souris.BilanVise.ToArray()) : "aucune") + "\n";
            souris.Annuler();

            // Déplacement : le logement voisin est saisi, son fantôme se pose sur la case libre, puis il y va.
            souris.Selectionner(voisin);
            Vector2Int ancienne = new Vector2Int(voisin.PosX, voisin.PosY);
            int residents = 0;
            foreach (Habitant h in gm.ville.Registre.Habitants) if (h.Logement == voisin) residents++;
            float caisse = gm.ville.Argent;
            gm.Play();
            bool trouve = false;
            for (int dy = -10; dy <= 10 && !trouve; dy++)
                for (int dx = -10; dx <= 10 && !trouve; dx++)
                {
                    Amenagement essai = ProjectRoquesAndBuiBui.Catalogue.Creer(voisin.Nom, voisin.PosX + dx, voisin.PosY + dy);
                    gm.ville.OrienterVersLaRoute(essai);
                    if (gm.ville.RaisonDuRefusDeDeplacement(voisin, essai.PosX, essai.PosY, essai.Rotation) != null) continue;
                    int demi = (voisin.Taille - 1) / 2;
                    souris.CaseForcee = new Vector2Int(essai.PosX + demi, essai.PosY + demi);
                    trouve = true;
                }
            souris.DeplacerSelection();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capturer("11g-deplacement-en-main");
            Amenagement fantome = souris.AmenagementEnMain;
            bool fait = fantome != null && souris.DeplacerVers(AmenagementPrefab.Trouver(voisin), fantome.PosX, fantome.PosY, fantome.Rotation);
            souris.CaseForcee = null;
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capturer("11h-deplace");
            int apres = 0;
            foreach (Habitant h in gm.ville.Registre.MettreAJour(gm.ville)) if (h.Logement == voisin) apres++;
            phase1 += "deplacement " + (fait ? "fait" : "refusé") + " de " + ancienne + " vers (" + voisin.PosX + ", " + voisin.PosY + "), coût " + (caisse - gm.ville.Argent) + ", résidents " + residents + " -> " + apres + ", relié " + voisin.EstConnecte + "\n";
            gm.Pause();
            souris.Deselectionner();
        }
        souris.CaseForcee = null;

        // Flèches de flux : le lieu de travail qui emploie le plus de personnes suivies.
        Amenagement employeur = null;
        int effectif = 0;
        Dictionary<Amenagement, int> parEmployeur = new Dictionary<Amenagement, int>();
        foreach (Habitant h in gm.ville.Registre.MettreAJour(gm.ville))
        {
            if (h.Emploi == null) continue;
            int n;
            parEmployeur.TryGetValue(h.Emploi, out n);
            parEmployeur[h.Emploi] = n + 1;
            if (n + 1 > effectif) { effectif = n + 1; employeur = h.Emploi; }
        }
        if (employeur != null)
        {
            souris.Selectionner(employeur);
            Viser(new Vector3(employeur.PosX * 10f + 170f, 150f, employeur.PosY * 10f), new Vector3(48f, 270f, 0f));
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capturer("11i-fleches-de-flux");
            phase1 += "flux de « " + employeur.NomAffiche + " » : " + (Flux.Instance != null ? Flux.Instance.Fleches : -1) + " flèches pour " + effectif + " employés suivis\n";
            souris.Deselectionner();
        }
        phase1 += "plaintes";
        foreach (Plaintes.Plainte p in Plaintes.Calculer(gm.ville, 3)) phase1 += " | " + p.Texte;
        File.WriteAllText(Path.Combine(dossier, "phase1.txt"), phase1);

        // ---------------- Phase 2
        string phase2 = "";
        gm.ville.Options.Societe = true;

        // Stationnement : on laisse la ville rouler jusqu'à voir des voitures garées, puis on va en regarder une.
        gm.Play();
        for (int s = 0; s < 120 && (Circulation.Instance == null || Circulation.Instance.NombreDeGarees < 4); s++) yield return new WaitForSecondsRealtime(1f);
        Vector3 garee;
        if (Circulation.Instance != null && Circulation.Instance.UneGaree(out garee))
        {
            Viser(new Vector3(garee.x + 50f, 55f, garee.z), new Vector3(48f, 270f, 0f));
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capturer("12a-stationnement");
        }
        phase2 += "voitures garées le long des rues : " + (Circulation.Instance != null ? Circulation.Instance.NombreDeGarees : -1) + ", heure " + Ambiance.Heure.ToString("0.00") + "\n";

        // Tampon « Interdit aux camions » : visé, puis posé sur le tronçon devant l'employeur.
        int[] devant = employeur != null ? gm.ville.PorteSurLaRue(employeur) : null;
        if (devant != null)
        {
            Vector2Int rue = new Vector2Int(devant[0], devant[1]);
            Viser(new Vector3(rue.x * 10f + 80f, 85f, rue.y * 10f), new Vector3(48f, 270f, 0f));
            souris.ToggleTampon();
            souris.CaseForcee = rue;
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capturer("12b-tampon-vise");
            int frappees = souris.Tamponner(rue);
            souris.CaseForcee = null;
            souris.Annuler();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capturer("12c-tampon-pose");
            phase2 += "tampon : " + frappees + " cases interdites aux camions devant « " + employeur.NomAffiche + " »\n";
            souris.Tamponner(rue);
        }

        // Demande d'un habitant du registre.
        Demande demande = gm.ville.ProposerUneDemande();
        yield return new WaitForSecondsRealtime(1.6f);
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Capturer("12d-demande");
        if (demande != null && InterfaceJeu.Instance != null)
        {
            InterfaceJeu.Instance.MontrerLaDemande();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capturer("12d2-demande-ouverte");
            InterfaceJeu.Instance.MontrerLaDemande();
        }
        phase2 += "demande : " + (demande != null ? demande.Texte + " (échéance mois " + demande.Echeance + ")" : "aucune") + "\n";

        // Façades : l'état réel d'abord, puis les deux décors imposés pour les voir.
        yield return new WaitForSecondsRealtime(3.2f);
        phase2 += "façades (état réel) : " + (Facades.Instance != null ? Facades.Instance.Fleuries + " fleuries, " + Facades.Instance.Degradees + " dégradées" : "absent") + ", bonheur " + gm.ville.Bonheur.ToString("0") + " %\n";
        Amenagement logis = voisin;
        if (logis == null) foreach (Amenagement a in gm.ville.Amenagements) if (a is Logement && a.EstConnecte) { logis = a; break; }
        if (logis != null && Facades.Instance != null)
        {
            Viser(new Vector3(logis.PosX * 10f + 46f, 17f, logis.PosY * 10f + 5f), new Vector3(22f, 270f, 0f));
            Facades.Instance.EtatImpose = 1;
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Capturer("12e-facades-fleuries");
            Facades.Instance.EtatImpose = -1;
            yield return new WaitForSecondsRealtime(3.4f);
            yield return Capturer("12f-facades-degradees");
            Facades.Instance.EtatImpose = null;
        }

        // Grève restée sans réponse : elle déborde, puis on négocie.
        gm.ville.DeclencherEvenement(TypeEvenement.Greve);
        gm.ville.Tour();
        gm.ville.Tour();
        if (employeur != null) Viser(new Vector3(employeur.PosX * 10f + 75f, 65f, employeur.PosY * 10f + 10f), new Vector3(46f, 270f, 0f));
        yield return new WaitForSecondsRealtime(25f);
        yield return Capturer("12g-greve-qui-deborde");
        float avantAccord = gm.ville.Argent;
        phase2 += "grève : déborde " + gm.ville.GreveDeborde + ", négociation " + gm.ville.CoutDeNegociation + ", accord " + gm.ville.NegocierLaGreve() + ", payé " + (avantAccord - gm.ville.Argent) + "\n";
        phase2 += "bourse à l'emploi : " + gm.ville.Registre.Echanges + " échanges ; employeurs en retard : " + gm.ville.EmployeursEnRetard + "\n";
        File.WriteAllText(Path.Combine(dossier, "phase2.txt"), phase2);
        gm.Pause();

        gm.ville.PopulationMax = 100000;
        gm.ville.Argent += 5000000f;
        DevisRoute devis = Reseau.Evaluer(gm.ville, Reseau.TraceEnEquerre(new Vector2Int(1, Ville.SortieY), new Vector2Int(14, Ville.SortieY)), "Avenue");
        Reseau.Construire(gm.ville, devis);
        SavesManager.PopulateMap(gm.ville);
        souris.enabled = false;
        Viser(new Vector3(150f, 60f, 415f), new Vector3(48f, 270f, 0f));
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("11c-avenue");
        for (int x = 0; x < gm.ville.Map.Taille; x++)
        {
            if (gm.ville.Map.NatureEn(x, Ville.SortieY) != Nature.Eau) continue;
            Viser(new Vector3(x * 10f + 110f, 90f, Ville.SortieY * 10f), new Vector3(42f, 270f, 0f));
            break;
        }
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("11d-riviere");
        // Le bout de la rivière : elle doit quitter la carte et gagner la mer du décor.
        Relief3D leRelief = FindObjectOfType<Relief3D>();
        float xAuBord = leRelief != null && !float.IsNaN(leRelief.MilieuDuLit(0f)) ? leRelief.MilieuDuLit(0f) : 500f;
        Viser(new Vector3(xAuBord + 25f, 80f, 110f), new Vector3(33f, 184f, 0f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("11d2-vers-la-mer");
        Viser(new Vector3(560f, 120f, -70f), new Vector3(42f, 195f, 0f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("11d3-embouchure");
        souris.enabled = true;
        ui.CacherFiche();

        // Crépuscule
        gm.Play();
        gm.Vitesse = 30f;
        yield return new WaitForSecondsRealtime(5f);
        gm.Vitesse = 1f;
        souris.enabled = false;
        Viser(new Vector3(330f, 95f, 300f), new Vector3(40f, 300f, 0f));
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("12-plus-tard");

        // Lot 3 : grands ensembles, aéroport, gare et train, nuit, vues.
        Dictionary<string, Amenagement> grands = AjouterLesGrandsEnsembles(gm.ville);
        SavesManager.PopulateMap(gm.ville);
        ui.FermerPanneaux();
        Ambiance.AllerA(0.30f);
        yield return new WaitForSecondsRealtime(2f);
        Amenagement vu;
        grands.TryGetValue("Poor Dream", out vu); VoirDeHaut(vu);
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("14a-poor-dream");
        grands.TryGetValue("Clos des Tilleuls", out vu); VoirDeHaut(vu);
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("14a2-clos-des-tilleuls");
        grands.TryGetValue("Pool Résidence", out vu); VoirDeHaut(vu);
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("14a3-pool-residence");
        if (Desserte.Instance != null) Desserte.Instance.FairePasserMaintenant();
        grands.TryGetValue("Aéroport", out vu); VoirDeHaut(vu, 1.2f);
        yield return new WaitForSecondsRealtime(2.2f);
        yield return Capturer("14b-aeroport");
        Viser(new Vector3(1090f, 70f, 330f), new Vector3(28f, 50f, 0f));
        // On attend que le train passe devant la gare.
        for (float attente = 0f; attente < 45f && Desserte.Instance != null; attente += 0.1f)
        {
            float z = Desserte.Instance.ZDuTrain;
            if (!float.IsNaN(z) && Mathf.Abs(z - Ville.SortieY * Placement.TailleCase) < 50f) break;
            yield return new WaitForSecondsRealtime(0.1f);
        }
        yield return Capturer("14c-gare-et-train");
        Viser(new Vector3(1140f, 55f, Ville.SortieY * Placement.TailleCase - 20f), new Vector3(38f, 60f, 0f));
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("14c2-quai-de-la-gare");
        yield return Animations(gm);
        souris.enabled = false;
        ui.FermerPanneaux();
        Viser(new Vector3(150f, 210f, 200f), new Vector3(45f, 0f, 0f));
        if (Vues.Instance != null)
        {
            Vues.Instance.Montrer(Vues.Vue.Pollution);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capturer("14e-vue-pollution");
            Vues.Instance.Montrer(Vues.Vue.Voisinage);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capturer("14f-vue-voisinage");
            Vues.Instance.Montrer(Vues.Vue.Bonheur);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capturer("14g-vue-bonheur");
            Vues.Instance.Montrer(Vues.Vue.Aucune);
        }
        Ambiance.AllerA(0.86f);
        yield return new WaitForSecondsRealtime(6f);
        yield return Capturer("14d-nuit");
        grands.TryGetValue("Poor Dream", out vu); VoirDeHaut(vu, 0.8f);
        yield return new WaitForSecondsRealtime(1f);
        yield return Capturer("14d2-nuit-poor-dream");
        string lot3 = "fenêtres allumées " + (LumieresDeNuit.Instance != null ? LumieresDeNuit.Instance.FenetresAllumees : -1)
            + "\ntrains passés " + (Desserte.Instance != null ? Desserte.Instance.TrainsPasses : -1) + ", avions passés " + (Desserte.Instance != null ? Desserte.Instance.AvionsPasses : -1)
            + "\nvoile de pollution " + (Vues.Instance != null ? Vues.Instance.Voile.ToString("0.00") : "?") + " pour une pollution de " + gm.ville.Pollution.ToString("0")
            + "\ngares " + gm.ville.GaresFerroviaires + ", aéroport " + gm.ville.AUnAeroport + ", desserte " + gm.ville.Desserte.ToString("0.00")
            + "\nphotos de la rétrospective " + (Retrospective.Instance != null ? Retrospective.Instance.Images.Count : -1) + "\n";
        File.WriteAllText(Path.Combine(dossier, "lot3.txt"), lot3);
        Ambiance.AllerA(0.66f);
        souris.enabled = true;

        gm.FinDePartie();
        yield return new WaitForSecondsRealtime(4.5f);
        yield return Capturer("13-fin-de-partie");
        if (InterfaceJeu.Instance != null)
        {
            InterfaceJeu.Instance.MontrerLaRetrospective(true);
            yield return new WaitForSecondsRealtime(3f);
            yield return Capturer("13b-retrospective");
            InterfaceJeu.Instance.MontrerLaRetrospective(false);
        }
        File.WriteAllText(Path.Combine(dossier, "bilan.txt"),
            "population " + gm.ville.Population + "\nvoitures " + FindObjectOfType<Circulation>().NombreDeVoitures + "\namenagements " + gm.ville.Amenagements.Count + "\n");
    }

    /// <summary>Petite ville posée directement dans la simulation, le long de la route de sortie.</summary>
    /// <summary>Lot 3 : grands ensembles, aéroport et gare, posés tard pour ne pas peser sur les captures d'avant. La caisse est rendue.</summary>
    static Dictionary<string, Amenagement> AjouterLesGrandsEnsembles(Ville v)
    {
        Dictionary<string, Amenagement> poses = new Dictionary<string, Amenagement>();
        float caisse = v.Argent;
        int y = Ville.SortieY, bord = ProjectRoquesAndBuiBui.Equilibrage.TailleCarte;
        for (int x = 41; x <= bord - 1; x++) { v.Argent = 1e9f; v.PlacerUnAmenagement(ProjectRoquesAndBuiBui.Catalogue.Creer("Route", x, y)); }
        string[] grands = { "Gare ferroviaire", "Aéroport", "Poor Dream", "Clos des Tilleuls", "Pool Résidence" };
        foreach (string nom in grands)
        {
            v.Argent = 1e9f;
            bool pose = false;
            int taille = ProjectRoquesAndBuiBui.Catalogue.Creer(nom).Taille;
            int debut = nom == "Gare ferroviaire" ? bord - taille : 26, fin = nom == "Gare ferroviaire" ? bord - taille : 100;
            for (int x = debut; x <= fin && !pose; x++)
                for (int cote = 0; cote < 2 && !pose; cote++)
                {
                    Amenagement a = ProjectRoquesAndBuiBui.Catalogue.Creer(nom, x, cote == 0 ? y + 1 : y - taille);
                    v.OrienterVersLaRoute(a);
                    if (v.RaisonDuRefus(a) != null || !v.PlacerUnAmenagement(a)) continue;
                    poses[nom] = a;
                    pose = true;
                }
            if (!pose) Debug.LogWarning("Démonstration : « " + nom + " » n'a pas pu être posé.");
        }
        v.Argent = caisse;
        return poses;
    }

    void VoirDeHaut(Amenagement a, float recul = 1f)
    {
        if (a == null) return;
        float cote = a.Taille * Placement.TailleCase, d = (cote * 1.5f + 40f) * recul;
        Vector3 centre = new Vector3(a.PosX * Placement.TailleCase + cote / 2f, 0f, a.PosY * Placement.TailleCase + cote / 2f);
        Viser(centre + new Vector3(0f, d * 0.85f, -d), new Vector3(40f, 0f, 0f));
    }

    static void ConstruireVilleDeDemonstration(Ville v)
    {
        // La démonstration pose d'emblée des bâtiments normalement débloqués plus tard.
        v.PopulationMax = 100000;
        int y = Ville.SortieY;
        for (int x = 1; x <= 40; x++) v.PlacerUnAmenagement(ProjectRoquesAndBuiBui.Catalogue.Creer("Route", x, y));
        for (int dy = 1; dy <= 12; dy++) v.PlacerUnAmenagement(ProjectRoquesAndBuiBui.Catalogue.Creer("Route", 12, y + dy));
        for (int x = 13; x <= 24; x++) v.PlacerUnAmenagement(ProjectRoquesAndBuiBui.Catalogue.Creer("Route", x, y + 12));
        for (int dy = 1; dy <= 11; dy++) v.PlacerUnAmenagement(ProjectRoquesAndBuiBui.Catalogue.Creer("Route", 24, y + dy));

        string[] auDessus = { "Tous Allo", "Centrale à Charbon", "Ferme Bio", "Usine De recyclage", "Ecole", "Le Buisson", "Caffe", "Petit Bureau", "Cinéma", "Merry Chrismas" };
        int curseur = 1;
        foreach (string nom in auDessus)
        {
            Amenagement a = ProjectRoquesAndBuiBui.Catalogue.Creer(nom);
            a.PosX = curseur;
            a.PosY = y - a.Taille;
            v.OrienterVersLaRoute(a);
            if (v.PlacerUnAmenagement(a)) curseur += a.Taille;
        }
        string[] enDessous = { "Immeuble d'Ouvriers", "Immeuble d'Ouvriers", "Immeuble Moyenne", "Immeuble Moyenne", "Résidence Moyenne", "Maison Aisée" };
        curseur = 1;
        foreach (string nom in enDessous)
        {
            Amenagement a = ProjectRoquesAndBuiBui.Catalogue.Creer(nom, curseur, y + 1);
            if (a.PosX <= 12 && a.PosX + a.Taille > 12) { curseur = 13; a.PosX = 13; }
            v.OrienterVersLaRoute(a);
            if (v.PlacerUnAmenagement(a)) curseur += a.Taille;
        }
        string[] pate = { "Immeuble de Luxe", "Draugueux", "Gym", "Petit parc", "maison d'ouvrier", "Résidence Ouvrière" };
        curseur = 13;
        foreach (string nom in pate)
        {
            Amenagement a = ProjectRoquesAndBuiBui.Catalogue.Creer(nom);
            a.PosX = curseur;
            a.PosY = y + 12 - a.Taille;
            if (a.PosX + a.Taille > 24) break;
            v.OrienterVersLaRoute(a);
            if (v.PlacerUnAmenagement(a)) curseur += a.Taille;
        }
    }

    static GameObject Piquet(Vector3 pied, float hauteur, Color couleur)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        DestroyImmediate(go.GetComponent<Collider>());
        go.transform.position = pied + Vector3.up * hauteur / 2f;
        go.transform.localScale = new Vector3(0.22f, hauteur, 0.22f);
        Material m = new Material(Shader.Find("Sprites/Default"));
        m.color = couleur;
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    /// <summary>
    /// Planches de contrôle des entrées : chaque bâtiment est posé avec une route devant sa porte, et un habitant
    /// est photographié deux fois, au bord de la rue puis à l'endroit exact où il disparaît en entrant (marqué
    /// d'une bille rouge). On y voit si l'on entre par une porte, un portail... ou à travers un mur ou une clôture.
    /// Deux bâtiments par ligne, quatre lignes par planche.
    /// </summary>
    IEnumerator Entrees()
    {
        FindObjectOfType<Manager>().StartGame(ConfigPartie.Pour(ModeDeJeu.BacASable));
        yield return new WaitForSecondsRealtime(2f);
        GameManager gm = FindObjectOfType<GameManager>();
        Ville v = gm.ville;
        v.Argent = 2000000000f;
        FindObjectOfType<MouseRayCast>().enabled = false;
        const int L = 400, H = 300, Lignes = 4;
        GameObject goCam = new GameObject("StudioEntrees");
        Camera cam = goCam.AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 34f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.80f, 0.86f, 0.92f);
        cam.cullingMask = ~(1 << 5);
        cam.nearClipPlane = 0.5f;
        cam.farClipPlane = 600f;
        RenderTexture cible = new RenderTexture(L, H, 24);
        cam.targetTexture = cible;
        GameObject bille = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(bille.GetComponent<Collider>());
        bille.transform.localScale = Vector3.one * 0.5f;
        bille.GetComponent<MeshRenderer>().sharedMaterial = Silhouette.Materiau(new Color(0.9f, 0.1f, 0.1f));

        System.Text.StringBuilder liste = new System.Text.StringBuilder();
        Texture2D planche = null;
        int place = 0, numero = 1;
        Habitant figurant = new Habitant { Cle = "figurant", Nom = "Figurant", Classe = ClasseSocial.moyenne };
        foreach (BanqueInterface.Batiment entree in BanqueInterface.Instance.batiments)
        {
            AmenagementPrefab lien = entree != null && entree.prefab != null ? entree.prefab.GetComponent<AmenagementPrefab>() : null;
            if (lien == null || lien.nom == "Route" || !Catalogue.Contient(lien.nom)) continue;
            if (planche == null)
            {
                planche = new Texture2D(L * 4, H * Lignes, TextureFormat.RGB24, false);
                liste.AppendLine("entrees-" + numero.ToString("00") + " (par ligne : bâtiment de gauche puis bâtiment de droite ; pour chacun, au bord de la rue puis au point de disparition)");
            }

            // Le bâtiment, loin de tout, et une case de route devant chacune de ses entrées.
            Amenagement a = Catalogue.Creer(lien.nom, 40, 60);
            List<Amenagement> routes = new List<Amenagement>();
            // Un emplacement au sec : la carte a une rivière et des bois.
            bool pose = false;
            for (int y = 8; y < 100 && !pose; y += 9)
                for (int x = 8; x < 100 && !pose; x += 9)
                {
                    a.PosX = x;
                    a.PosY = y;
                    bool libre = v.RaisonDuRefus(a) == null;
                    foreach (Cote cote in a.Entrees)
                        foreach (int[] c in a.CasesDevant(cote))
                            if (libre && v.RaisonDuRefus(Catalogue.Creer("Route", c[0], c[1])) != null) libre = false;
                    if (libre) pose = v.PlacerUnAmenagement(a);
                }
            if (pose)
                foreach (Cote cote in a.Entrees)
                    foreach (int[] c in a.CasesDevant(cote))
                    {
                        Amenagement route = Catalogue.Creer("Route", c[0], c[1]);
                        if (v.PlacerUnAmenagement(route)) routes.Add(route);
                    }
            int[] porte = pose ? v.PorteSurLaRue(a) : null;
            if (porte != null)
            {
                GameObject modele = Instantiate(entree.prefab);
                modele.GetComponent<AmenagementPrefab>().Amenagement = a;
                Placement.Poser(modele, a);
                Habillage.Installer(modele, a);
                List<GameObject> modelesRoutes = new List<GameObject>();
                foreach (Amenagement route in routes)
                {
                    GameObject r = Instantiate(FindObjectOfType<BuildingInventory>().route);
                    r.GetComponent<AmenagementPrefab>().Amenagement = route;
                    Placement.Poser(r, route);
                    modelesRoutes.Add(r);
                }
                yield return null;

                Vector3 bord, dedans, fond;
                bool tourne = Pietons.Seuil(a, new Vector2Int(porte[0], porte[1]), out bord, out dedans, out fond);
                Vector3 axe = (dedans - bord).normalized;
                Vector3 cote2 = Vector3.Cross(Vector3.up, axe);
                GameObject figurine = Silhouette.Creer(figurant, null);
                bille.transform.position = fond + Vector3.up * 0.3f;
                // Une règle pour mesurer : des piquets tous les 2 le long de la rue (orange vers la droite, bleus vers la
                // gauche, plus hauts tous les 10) et des piquets verts tous les 2 vers l'intérieur, depuis le milieu de la façade.
                List<GameObject> regle = new List<GameObject>();
                Vector3 milieu = Placement.CentreEmprise(a, 0.2f) - axe * (a.Taille * 5f);
                float demiFacade = a.Taille * 5f;
                for (int g = -(int)demiFacade; g <= (int)demiFacade; g += 2)
                {
                    bool grand = g % 10 == 0;
                    Color couleur = g == 0 ? Color.white : g > 0 ? new Color(1f, 0.55f, 0.1f) : new Color(0.2f, 0.45f, 1f);
                    regle.Add(Piquet(milieu - axe * 0.9f + cote2 * g, grand ? 2.4f : 1.1f, couleur));
                }
                for (int g = 2; g <= a.Taille * 10 - 2; g += 2)
                    regle.Add(Piquet(milieu + axe * g, g % 10 == 0 ? 2.4f : 1.1f, new Color(0.2f, 0.9f, 0.3f)));
                // Le trajet d'entrée lui-même, en petits jalons rouges au sol.
                Vector3[] etapes = tourne ? new[] { bord, dedans, fond } : new[] { bord, dedans };
                for (int e = 0; e + 1 < etapes.Length; e++)
                    for (float d = 0f; d < Vector3.Distance(etapes[e], etapes[e + 1]); d += 1f)
                        regle.Add(Piquet(Vector3.MoveTowards(etapes[e], etapes[e + 1], d), 0.35f, new Color(0.95f, 0.1f, 0.1f)));
                // Vu depuis la rue, de trois quarts, assez près pour lire la porte.
                float recul = Mathf.Clamp(a.Taille * 2.2f + 9f, 12f, 30f);
                Vector3 regard = milieu + axe * Mathf.Min(8f, a.Taille * 2.5f);
                float recul2 = Mathf.Max(recul, a.Taille * 6.5f + 6f);
                Vector3 oeil = regard - axe * recul2 + cote2 * recul2 * 0.25f + Vector3.up * recul2 * 0.75f;
                cam.transform.position = oeil;
                cam.transform.rotation = Quaternion.LookRotation(regard - oeil);
                for (int k = 0; k < 2; k++)
                {
                    Vector3 dernierPas = tourne ? (fond - dedans).normalized : axe;
                    figurine.transform.position = k == 0 ? bord : fond - dernierPas * 0.9f;
                    figurine.transform.rotation = Quaternion.LookRotation(k == 0 ? axe : dernierPas);
                    figurine.transform.localScale = Vector3.one * (k == 0 ? 1f : 0.56f);
                    cam.Render();
                    RenderTexture avant = RenderTexture.active;
                    RenderTexture.active = cible;
                    planche.ReadPixels(new Rect(0, 0, L, H), ((place % 2) * 2 + k) * L, (Lignes - 1 - place / 2) * H);
                    RenderTexture.active = avant;
                }
                DestroyImmediate(figurine);
                foreach (GameObject g in regle) DestroyImmediate(g);
                DestroyImmediate(modele);
                foreach (GameObject r in modelesRoutes) DestroyImmediate(r);
                liste.AppendLine("  ligne " + (place / 2 + 1) + (place % 2 == 0 ? " gauche : " : " droite : ") + lien.nom.Trim() + " (" + a.Taille + ", entrée " + a.Entrees[0] + ", porte " + a.LateralDeLaPorte(0) + " / " + a.ProfondeurDeLaPorte(0) + ")");
                place++;
            }
            else liste.AppendLine("  (pas posé : " + lien.nom.Trim() + ")");
            foreach (Amenagement route in routes) v.SupprimerAmenagement(route);
            if (pose) v.SupprimerAmenagement(a);

            if (place == Lignes * 2)
            {
                planche.Apply();
                File.WriteAllBytes(Path.Combine(dossier, "entrees-" + numero.ToString("00") + ".png"), planche.EncodeToPNG());
                planche = null;
                place = 0;
                numero++;
            }
        }
        if (planche != null)
        {
            planche.Apply();
            File.WriteAllBytes(Path.Combine(dossier, "entrees-" + numero.ToString("00") + ".png"), planche.EncodeToPNG());
        }
        File.WriteAllText(Path.Combine(dossier, "entrees.txt"), liste.ToString());
    }

    /// <summary>
    /// Planches de repérage des entrées : chaque bâtiment est photographié sous ses quatre faces, sans rotation,
    /// dans l'ordre sud, est, nord, ouest (une ligne par bâtiment, quatre bâtiments par planche).
    /// Elles servent à dire au catalogue de quel côté du modèle se trouve la porte.
    /// </summary>
    IEnumerator Portes()
    {
        FindObjectOfType<Manager>().StartGame(ConfigPartie.Pour(ModeDeJeu.BacASable));
        yield return new WaitForSecondsRealtime(2f);
        const int L = 400, H = 300, ParPlanche = 4, Calque = 30;
        GameObject go = new GameObject("StudioPortes");
        Camera cam = go.AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 20f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.white;
        cam.cullingMask = 1 << Calque;
        RenderTexture cible = new RenderTexture(L, H, 24);
        cam.targetTexture = cible;
        Vector3 studio = new Vector3(0f, -4000f, 0f);
        Vector3[] regards = { new Vector3(0, -0.5f, 1), new Vector3(-1, -0.5f, 0), new Vector3(0, -0.5f, -1), new Vector3(1, -0.5f, 0) };

        System.Text.StringBuilder liste = new System.Text.StringBuilder();
        Texture2D planche = null;
        int rang = 0, numero = 1;
        foreach (BanqueInterface.Batiment entree in BanqueInterface.Instance.batiments)
        {
            AmenagementPrefab lien = entree != null && entree.prefab != null ? entree.prefab.GetComponent<AmenagementPrefab>() : null;
            if (lien == null || lien.nom == "Route") continue;
            if (planche == null)
            {
                planche = new Texture2D(L * 4, H * ParPlanche, TextureFormat.RGB24, false);
                liste.AppendLine("portes-" + numero.ToString("00") + " (de haut en bas ; colonnes : sud, est, nord, ouest)");
            }
            GameObject modele = Instantiate(entree.prefab, studio, Quaternion.identity);
            foreach (MonoBehaviour script in modele.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(script);
            foreach (Transform t in modele.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Calque;
            Bounds volume;
            if (Placement.Volume(modele, out volume))
            {
                float demi = Mathf.Max(volume.extents.y, Mathf.Max(volume.extents.x, volume.extents.z)) * 1.15f;
                float distance = demi / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                for (int k = 0; k < 4; k++)
                {
                    Vector3 regard = regards[k].normalized;
                    cam.transform.rotation = Quaternion.LookRotation(regard);
                    cam.transform.position = volume.center - regard * distance;
                    cam.nearClipPlane = Mathf.Max(0.5f, distance - volume.extents.magnitude * 1.6f);
                    cam.farClipPlane = distance + volume.extents.magnitude * 1.6f;
                    cam.Render();
                    RenderTexture avant = RenderTexture.active;
                    RenderTexture.active = cible;
                    planche.ReadPixels(new Rect(0, 0, L, H), k * L, (ParPlanche - 1 - rang) * H);
                    RenderTexture.active = avant;
                }
            }
            liste.AppendLine("  " + (rang + 1) + ". " + lien.nom.Trim() + " (" + lien.taille + ")");
            DestroyImmediate(modele);
            rang++;
            if (rang == ParPlanche)
            {
                planche.Apply();
                File.WriteAllBytes(Path.Combine(dossier, "portes-" + numero.ToString("00") + ".png"), planche.EncodeToPNG());
                planche = null;
                rang = 0;
                numero++;
                yield return null;
            }
        }
        if (planche != null)
        {
            planche.Apply();
            File.WriteAllBytes(Path.Combine(dossier, "portes-" + numero.ToString("00") + ".png"), planche.EncodeToPNG());
        }
        File.WriteAllText(Path.Combine(dossier, "portes.txt"), liste.ToString());
    }

    /// <summary>
    /// Les scènes jouées à l'intérieur des parcelles (piscines, cours, stade), chacune vue d'ensemble puis de près.
    /// Elles sont jouées par des figurants : le catalogue posé ici n'a ni rue ni habitant.
    /// </summary>
    IEnumerator ScenesDesBatiments(System.Collections.Generic.List<Amenagement> poses)
    {
        Scenes.Demonstration = true;
        Ambiance.AllerA(0.42f);
        InterfaceJeu.Instance.Racine.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(14f);
        System.Text.StringBuilder liste = new System.Text.StringBuilder();
        int numero = 0;
        foreach (Amenagement a in poses)
        {
            Vector3 point;
            if (Scenes.Instance == null || !Scenes.Instance.PointDInteret(a, out point)) continue;
            numero++;
            float t = a.Taille * 10f;
            Vector3 centre = Placement.CentreEmprise(a, 0f);
            Regarder(centre + new Vector3(-t * 0.25f, t * 0.75f + 12f, -t * 0.8f - 10f), centre);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capturer("scene-" + numero.ToString("00") + "-a");
            Regarder(point + new Vector3(-9f, 22f, -24f), point);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capturer("scene-" + numero.ToString("00") + "-b");
            Regarder(point + new Vector3(7f, 9f, -11f), point + Vector3.up);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capturer("scene-" + numero.ToString("00") + "-c");
            liste.AppendLine("scene-" + numero.ToString("00") + " : " + a.Nom);
        }
        liste.AppendLine(Scenes.Instance != null ? Scenes.Instance.Bilan() : "pas de scènes");
        File.WriteAllText(Path.Combine(dossier, "scenes.txt"), liste.ToString());
    }

    static readonly string[] chiffres = { "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001", "111100111001111", "111100111101111", "111001001001001", "111101111101111", "111101111001111" };

    static void Ecrire(Color32[] px, int cote, int x, int y, int valeur, Color32 couleur)
    {
        string texte = valeur.ToString();
        foreach (char c in texte)
        {
            if (c == '-')
            {
                for (int i = 0; i < 6; i++) for (int j = 0; j < 2; j++) Point(px, cote, x + i, y + 4 + j, couleur);
            }
            else
            {
                string motif = chiffres[c - '0'];
                for (int l = 0; l < 5; l++)
                    for (int k = 0; k < 3; k++)
                        if (motif[l * 3 + k] == '1')
                            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) Point(px, cote, x + k * 2 + i, y + (4 - l) * 2 + j, couleur);
            }
            x += 8;
        }
    }

    static void Point(Color32[] px, int cote, int x, int y, Color32 couleur)
    {
        if (x >= 0 && y >= 0 && x < cote && y < cote) px[y * cote + x] = couleur;
    }

    /// <summary>
    /// Plans de repérage : chaque bâtiment vu d'en haut, la façade de sa première entrée en bas, sous un quadrillage
    /// gradué dans le repère des portes (décalage le long de la façade, profondeur depuis le bord de la parcelle).
    /// Ils servent à relever où se trouvent un bassin, des places de parking, une cour. « pieces.txt » donne la
    /// position, dans ce même repère, des pièces remarquables de chaque modèle.
    /// </summary>
    IEnumerator Plans(System.Collections.Generic.List<Amenagement> poses)
    {
        const int Cote = 1000;
        InterfaceJeu.Instance.Racine.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(6f);
        GameObject go = new GameObject("StudioPlans");
        Camera cam = go.AddComponent<Camera>();
        cam.enabled = false;
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.gray;
        cam.cullingMask = ~(1 << 5);
        RenderTexture cible = new RenderTexture(Cote, Cote, 24);
        cam.targetTexture = cible;
        Texture2D image = new Texture2D(Cote, Cote, TextureFormat.RGB24, false);
        System.Text.StringBuilder pieces = new System.Text.StringBuilder();
        string[] motsCles = { "Vehicle", "Water", "Bench", "Fountain", "Park", "Barrier", "Pool", "Gate", "Table", "Chair", "Goal", "Field", "Pump", "Car " };
        int numero = 0;
        foreach (Amenagement a in poses)
        {
            numero++;
            float px, pz, ax, az;
            a.PointDeLaPorte(0, out px, out pz, out ax, out az);
            Vector3 axe = new Vector3(ax, 0f, az), droite = new Vector3(az, 0f, -ax);
            Vector3 porte = new Vector3(px, 0f, pz);
            float lateralPorte = a.LateralDeLaPorte(0);
            float t = a.Taille * 10f;
            Vector3 centre = Placement.CentreEmprise(a, 0f);
            cam.orthographicSize = t * 0.55f;
            cam.transform.position = centre + Vector3.up * 400f;
            cam.transform.rotation = Quaternion.LookRotation(Vector3.down, axe);
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 800f;
            cam.Render();
            RenderTexture avant = RenderTexture.active;
            RenderTexture.active = cible;
            image.ReadPixels(new Rect(0, 0, Cote, Cote), 0, 0);
            RenderTexture.active = avant;
            Color32[] px32 = image.GetPixels32();
            float parUnite = Cote / (t * 1.1f);
            int pas = t >= 80f ? 10 : 5;
            // Lignes de décalage (verticales) et de profondeur (horizontales).
            for (int u = -(int)(t / 2f); u <= (int)(t / 2f); u++)
            {
                if (u % pas != 0) continue;
                int x = Mathf.RoundToInt(Cote / 2f + u * parUnite);
                Color32 c = u == 0 ? new Color32(255, 0, 0, 255) : u % 10 == 0 ? new Color32(255, 255, 255, 255) : new Color32(40, 40, 40, 255);
                for (int y = 0; y < Cote; y += (u % 10 == 0 ? 1 : 3)) Point(px32, Cote, x, y, c);
                if (u % 10 == 0) Ecrire(px32, Cote, x + 3, 4, u, new Color32(255, 255, 0, 255));
            }
            for (int w = 0; w <= (int)t; w++)
            {
                if (w % pas != 0) continue;
                int y = Mathf.RoundToInt(Cote / 2f + (w - t / 2f) * parUnite);
                Color32 c = w == 0 ? new Color32(0, 80, 255, 255) : w % 10 == 0 ? new Color32(255, 255, 255, 255) : new Color32(40, 40, 40, 255);
                for (int x = 0; x < Cote; x += (w % 10 == 0 ? 1 : 3)) Point(px32, Cote, x, y, c);
                if (w % 10 == 0) Ecrire(px32, Cote, 4, y + 3, w, new Color32(255, 255, 0, 255));
            }
            image.SetPixels32(px32);
            image.Apply();
            string nom = "plan-" + numero.ToString("00");
            File.WriteAllBytes(Path.Combine(dossier, nom + ".png"), image.EncodeToPNG());

            pieces.AppendLine(nom + " : " + a.Nom + " (taille " + a.Taille + ", porte décalée de " + lateralPorte.ToString("0.0") + ")");
            AmenagementPrefab lien = AmenagementPrefab.Trouver(a);
            if (lien != null)
                foreach (Transform piece in lien.GetComponentsInChildren<Transform>(true))
                {
                    bool retenue = false;
                    foreach (string mot in motsCles) if (piece.name.Contains(mot)) retenue = true;
                    if (!retenue) continue;
                    Renderer r = piece.GetComponentInChildren<Renderer>();
                    Vector3 p = r != null ? r.bounds.center : piece.position;
                    Vector3 e = p - porte;
                    Vector3 nez = piece.forward;
                    pieces.AppendLine("   " + piece.name + " : décalage " + (Vector3.Dot(e, droite) + lateralPorte).ToString("0.0") + ", profondeur " + Vector3.Dot(e, axe).ToString("0.0")
                        + ", haut " + p.y.ToString("0.00") + (r != null ? ", taille " + r.bounds.size.x.ToString("0.0") + " x " + r.bounds.size.z.ToString("0.0") + " (h " + r.bounds.size.y.ToString("0.0") + ")" : "")
                        + ", nez " + Vector3.Dot(nez, droite).ToString("0.0") + "/" + Vector3.Dot(nez, axe).ToString("0.0") + (piece.gameObject.activeInHierarchy ? "" : " (inactif)"));
                }
            yield return null;
        }
        File.WriteAllText(Path.Combine(dossier, "pieces.txt"), pieces.ToString());
    }

    /// <summary>Pose un exemplaire de chaque bâtiment du catalogue, par rangées, et photographie le résultat.</summary>
    IEnumerator Catalogue3D()
    {
        FindObjectOfType<Manager>().StartGame(ConfigPartie.Pour(ModeDeJeu.BacASable));
        yield return new WaitForSecondsRealtime(2f);
        GameManager gm = FindObjectOfType<GameManager>();
        Ville v = gm.ville;
        v.Argent = 1000000000f;
        FindObjectOfType<MouseRayCast>().enabled = false;

        int x = 2, y = 2, hauteurRangee = 0;
        System.Text.StringBuilder plan = new System.Text.StringBuilder();
        System.Collections.Generic.List<Amenagement> poses = new System.Collections.Generic.List<Amenagement>();
        System.Text.StringBuilder refus = new System.Text.StringBuilder();
        foreach (string nom in ProjectRoquesAndBuiBui.Catalogue.Noms)
        {
            Amenagement a = ProjectRoquesAndBuiBui.Catalogue.Creer(nom);
            if (a is Route) continue;
            // Un emplacement peut être refusé (eau, bord de carte) : on avance jusqu'à en trouver un libre.
            for (int essai = 0; essai < 60; essai++)
            {
                if (x + a.Taille > 44)
                {
                    x = 2;
                    y += hauteurRangee + 2;
                    hauteurRangee = 0;
                }
                a.PosX = x;
                a.PosY = y;
                if (v.PlacerUnAmenagement(a))
                {
                    poses.Add(a);
                    x += a.Taille + 1;
                    hauteurRangee = Mathf.Max(hauteurRangee, a.Taille);
                    break;
                }
                if (essai == 0) refus.AppendLine(nom + " en " + x + "," + y + " : " + v.RaisonDuRefus(a));
                x += 2;
                hauteurRangee = Mathf.Max(hauteurRangee, 1);
            }
        }
        SavesManager.PopulateMap(v);
        yield return new WaitForSecondsRealtime(1f);
        File.WriteAllText(Path.Combine(dossier, "refus.txt"), refus.ToString());
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-nuit") >= 0)
        {
            Ambiance.AllerA(0.86f);
            yield return new WaitForSecondsRealtime(6f);
        }
        if (plans) { yield return Plans(poses); yield break; }
        if (scenes) { yield return ScenesDesBatiments(poses); yield break; }

        // Vue d'ensemble avec l'interface, puis vues rapprochées sans elle : quelques bâtiments voisins par image.
        Viser(new Vector3(230f, 420f, -120f), new Vector3(50f, 0f, 0f));
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capturer("catalogue-ensemble");
        InterfaceJeu.Instance.Racine.gameObject.SetActive(false);

        int vue = 1;
        int debut = 0;
        while (debut < poses.Count)
        {
            // On regroupe les bâtiments d'une même rangée tant que le groupe reste assez étroit pour être vu de près.
            int fin = debut;
            while (fin + 1 < poses.Count && poses[fin + 1].PosY == poses[debut].PosY
                && (poses[fin + 1].PosX + poses[fin + 1].Taille - poses[debut].PosX) * 10f <= 150f) fin++;
            float gauche = poses[debut].PosX * 10f;
            float droite = (poses[fin].PosX + poses[fin].Taille) * 10f;
            int profondeur = 0;
            string noms = "";
            for (int i = debut; i <= fin; i++)
            {
                profondeur = Mathf.Max(profondeur, poses[i].Taille);
                noms += (noms == "" ? "" : " | ") + poses[i].NomAffiche + " (" + poses[i].Taille + ")";
            }
            float largeur = Mathf.Max(droite - gauche, profondeur * 10f);
            float hauteur = Mathf.Max(55f, largeur * 0.62f);
            float centreZ = poses[debut].PosY * 10f + profondeur * 5f;
            Viser(new Vector3((gauche + droite) / 2f, hauteur, centreZ - hauteur * 0.84f), new Vector3(50f, 0f, 0f));
            yield return new WaitForSecondsRealtime(0.3f);
            string nomVue = "pres-" + vue.ToString("00");
            yield return Capturer(nomVue);
            plan.AppendLine(nomVue + " : " + noms);
            vue++;
            debut = fin + 1;
        }
        File.WriteAllText(Path.Combine(dossier, "plan.txt"), plan.ToString());

        // Les derniers bâtiments ajoutés au catalogue, vus de près sous deux angles, puis leurs croquis dans le menu.
        const int Nouveaux = 9;
        System.Text.StringBuilder liste = new System.Text.StringBuilder();
        System.Collections.Generic.List<string> familles = new System.Collections.Generic.List<string>();
        for (int i = Mathf.Max(0, poses.Count - Nouveaux); i < poses.Count; i++)
        {
            Amenagement nouveau = poses[i];
            int numero = i - (poses.Count - Nouveaux) + 1;
            float recul = Mathf.Max(1f, nouveau.Taille / 2f);
            Vector3 centre = Placement.CentreEmprise(nouveau, 0f);
            Viser(centre + new Vector3(18f, 26f, -30f) * recul, new Vector3(36f, -31f, 0f));
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capturer("nouveau-" + numero + "-a");
            Viser(centre + new Vector3(-24f, 20f, -26f) * recul, new Vector3(28f, 43f, 0f));
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capturer("nouveau-" + numero + "-b");
            liste.AppendLine("nouveau-" + numero + " : " + nouveau.NomAffiche + " (" + nouveau.Taille + ")");
            if (!familles.Contains(Fiche.Famille(nouveau))) familles.Add(Fiche.Famille(nouveau));
        }
        File.WriteAllText(Path.Combine(dossier, "nouveaux.txt"), liste.ToString());
        InterfaceJeu.Instance.Racine.gameObject.SetActive(true);
        foreach (string famille in familles)
        {
            InterfaceJeu.Instance.ChoisirFamille(famille, true);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capturer("nouveau-menu-" + famille);
        }
        InterfaceJeu.Instance.FermerPlateau();
        InterfaceJeu.Instance.Racine.gameObject.SetActive(false);

        // Ce qui est affiché au ras du sol sur le bord de chaque grand bâtiment (pour retrouver l'origine d'une couleur).
        System.Text.StringBuilder sol = new System.Text.StringBuilder();
        foreach (Amenagement a in poses)
        {
            if (a.Taille < 10) continue;
            Vector3 point = new Vector3(a.PosX * 10f + 5f, 0f, a.PosY * 10f + a.Taille * 5f);
            sol.AppendLine(a.Nom + " : au point " + point);
            foreach (Renderer r in FindObjectsOfType<Renderer>())
            {
                Bounds b = r.bounds;
                if (!r.enabled || b.min.y > 1f || b.size.y > 2f) continue;
                if (point.x < b.min.x || point.x > b.max.x || point.z < b.min.z || point.z > b.max.z) continue;
                Material m = r.sharedMaterial;
                sol.AppendLine("  " + r.name + " (parent " + (r.transform.parent != null ? r.transform.parent.name : "-") + ") y " + b.center.y.ToString("0.00")
                    + " matériau " + (m != null ? m.name + " / " + m.shader.name + (m.HasProperty("_Color") ? " " + m.color : "") + " file " + m.renderQueue : "aucun"));
            }
        }
        File.WriteAllText(Path.Combine(dossier, "sol.txt"), sol.ToString());

        // Corrections appliquées à chaque modèle : échelle, plans superposés étagés, relevage au-dessus du terrain.
        System.Text.StringBuilder corrections = new System.Text.StringBuilder();
        foreach (Amenagement a in poses)
        {
            AmenagementPrefab lien = AmenagementPrefab.Trouver(a);
            EchelleAjustee e = lien != null ? lien.GetComponent<EchelleAjustee>() : null;
            if (e == null) { corrections.AppendLine(a.Nom + " : pas de modèle"); continue; }
            corrections.AppendLine(a.NomAffiche + " : échelle x" + e.facteur.ToString("0.00") + (e.aDesPlans ? "  plan le plus bas " + e.basDesPlans.ToString("0.000") : "  aucun plan au sol")
                + "  plans étagés " + e.plansDecales + "  relevage " + e.relevage.ToString("0.000"));
        }
        File.WriteAllText(Path.Combine(dossier, "corrections.txt"), corrections.ToString());
    }
}
#endif
