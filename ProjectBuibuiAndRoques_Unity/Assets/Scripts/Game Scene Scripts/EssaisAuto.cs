using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectRoquesAndBuiBui;
using UnityEngine;
using Regles = ProjectRoquesAndBuiBui.Equilibrage;

/// <summary>
/// Parties d'essai automatiques. Lancé avec « -essai N -rapport dossier [-vitesse 20] », le jeu joue seul une
/// partie contre-la-montre complète, en accéléré : un joueur automatique construit une ville (chaque numéro
/// d'essai joue différemment), pendant que les habitants sont contrôlés à chaque image. À la fin, un rapport
/// est écrit (ce que les habitants ont fait, tout ce qui a paru anormal) avec quelques captures, puis le jeu
/// se ferme. La partie est arrêtée juste avant son terme : elle n'entre pas dans les records du joueur.
/// </summary>
public class EssaisAuto : MonoBehaviour
{
    int numero;
    string dossier;
    float vitesse = 20f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Demarrer()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-essai");
        int j = System.Array.IndexOf(args, "-rapport");
        if (i < 0 || j < 0 || i + 1 >= args.Length || j + 1 >= args.Length) return;
        GameManager.SansFantome = true;
        GameObject go = new GameObject("EssaisAuto");
        DontDestroyOnLoad(go);
        EssaisAuto e = go.AddComponent<EssaisAuto>();
        int.TryParse(args[i + 1], out e.numero);
        e.dossier = args[j + 1];
        int k = System.Array.IndexOf(args, "-vitesse");
        if (k >= 0 && k + 1 < args.Length) float.TryParse(args[k + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out e.vitesse);
    }

    string Nom(string suite)
    {
        return Path.Combine(dossier, "essai-" + numero.ToString("00") + suite);
    }

    IEnumerator Capturer(string suite)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Nom(suite + ".png"));
        yield return null;
        yield return null;
    }

    static int moisDeDebordement;

    /// <summary>
    /// Contrôles de cohérence passés chaque mois : tout chiffre impossible (négatif, hors bornes, plus
    /// d'habitants que de lits, caisse ou population qui saute sans raison) part dans les anomalies du rapport.
    /// </summary>
    static void Controler(Ville v, RapportEssai r, int mois, float caisseApresJeu, int populationAvant)
    {
        string ou = "mois " + mois;
        float[] reels = { v.Argent, v.Revenu, v.Bonheur, v.Attractivite, v.Culture, v.Pollution, v.EnergieProduite, v.EnergieConsomme, v.EauProduite, v.EauConsomme, v.NourritureProduite };
        string[] noms = { "caisse", "revenu", "bonheur", "attractivité", "culture", "pollution", "énergie produite", "énergie consommée", "eau produite", "eau consommée", "nourriture produite" };
        for (int i = 0; i < reels.Length; i++)
        {
            if (float.IsNaN(reels[i]) || float.IsInfinity(reels[i])) r.Noter("Chiffre invalide : " + noms[i], ou);
            else if (i >= 2 && reels[i] < -0.001f) r.Noter("Chiffre négatif : " + noms[i], ou + " : " + reels[i]);
        }
        if (v.Bonheur > 100.001f) r.Noter("Bonheur au-dessus de 100", ou + " : " + v.Bonheur);
        if (v.Population < 0 || v.PopulationAisee < 0 || v.PopulationMoyenne < 0 || v.PopulationOuvriere < 0) r.Noter("Population négative", ou);
        if (v.Population != v.PopulationAisee + v.PopulationMoyenne + v.PopulationOuvriere)
            r.Noter("Population différente de la somme des classes", ou + " : " + v.Population + " contre " + (v.PopulationAisee + v.PopulationMoyenne + v.PopulationOuvriere));
        // Un immeuble qui s'embourgeoise ou qu'on démolit laisse ses habitants en trop un mois ou deux : seul un débordement qui dure est anormal.
        bool deborde = v.PopulationAisee > v.CapaciteLogementAisee || v.PopulationMoyenne > v.CapaciteLogementMoyenne || v.PopulationOuvriere > v.CapaciteLogementOuvriere;
        moisDeDebordement = deborde ? moisDeDebordement + 1 : 0;
        if (moisDeDebordement == 3)
            r.Noter("Une classe déborde de ses logements trois mois de suite", ou + " : aisée " + v.PopulationAisee + "/" + v.CapaciteLogementAisee + ", moyenne " + v.PopulationMoyenne + "/" + v.CapaciteLogementMoyenne + ", ouvrière " + v.PopulationOuvriere + "/" + v.CapaciteLogementOuvriere);
        if (v.PersonneChomage < 0 || v.PersonneChomage > v.Population) r.Noter("Chômeurs hors bornes", ou + " : " + v.PersonneChomage + " pour " + v.Population + " habitants");
        if (v.PersonneChomageAisee > v.PopulationAisee || v.PersonneChomageMoyenne > v.PopulationMoyenne || v.PersonneChomageOuvriere > v.PopulationOuvriere)
            r.Noter("Plus de chômeurs que d'habitants dans une classe", ou);
        // La caisse bouge du revenu du mois, plus ce qui tombe hors budget (prime, dégâts d'incendie, échéance d'emprunt).
        float saut = v.Argent - caisseApresJeu, attendu = v.Revenu + v.HorsBudgetDuMois;
        if (mois > 1 && Mathf.Abs(saut - attendu) > Mathf.Max(60000f, Mathf.Abs(attendu) * 0.1f))
            r.Noter("Caisse qui ne bouge pas de ce que le budget annonce", ou + " : caisse " + Texte.NombreSigne(saut) + ", revenu affiché " + Texte.NombreSigne(v.Revenu) + ", hors budget " + Texte.NombreSigne(v.HorsBudgetDuMois));
        int suivisSansEmploi = SuivisSansEmploi(v);
        if (mois > 2 && v.PersonneChomage == 0 && suivisSansEmploi >= 2)
            r.Noter("Plein emploi affiché, mais des habitants suivis se plaignent d'être sans emploi", ou + " : " + suivisSansEmploi + " sur " + v.Registre.Habitants.Count + " suivis");
        int ecart = v.Population - populationAvant;
        if (populationAvant >= 200 && Mathf.Abs(ecart) > populationAvant * 0.4f) r.Noter("Population qui varie de plus de 40 % en un mois", ou + " : " + populationAvant + " -> " + v.Population);
    }

    static int SuivisSansEmploi(Ville v)
    {
        int n = 0;
        foreach (Habitant h in v.Registre.Habitants) if (h.Logement != null && h.Emploi == null) n++;
        return n;
    }

    /// <summary>La partie est enregistrée puis relue en mémoire : la ville relue doit avoir les mêmes chiffres.</summary>
    static void ControlerLaSauvegarde(Ville v, RapportEssai r, int mois)
    {
        try
        {
            Ville relue = EtatPartie.Capturer(v).Restaurer();
            string ecarts = "";
            if (relue.Population != v.Population) ecarts += " population " + v.Population + " -> " + relue.Population;
            if (Mathf.Abs(relue.Argent - v.Argent) > 1f) ecarts += " caisse " + Texte.Nombre(v.Argent) + " -> " + Texte.Nombre(relue.Argent);
            if (relue.Amenagements.Count != v.Amenagements.Count) ecarts += " aménagements " + v.Amenagements.Count + " -> " + relue.Amenagements.Count;
            if (relue.NumeroTour != v.NumeroTour) ecarts += " mois " + v.NumeroTour + " -> " + relue.NumeroTour;
            if (Mathf.Abs(relue.Bonheur - v.Bonheur) > 0.01f) ecarts += " bonheur " + v.Bonheur + " -> " + relue.Bonheur;
            if (relue.CapaciteLogement != v.CapaciteLogement) ecarts += " logements " + v.CapaciteLogement + " -> " + relue.CapaciteLogement;
            if (relue.Registre.Habitants.Count != v.Registre.Habitants.Count) ecarts += " habitants suivis " + v.Registre.Habitants.Count + " -> " + relue.Registre.Habitants.Count;
            if (SuivisSansEmploi(relue) != SuivisSansEmploi(v)) ecarts += " suivis sans emploi " + SuivisSansEmploi(v) + " -> " + SuivisSansEmploi(relue);
            if (relue.EvenementsSubis.Count != v.EvenementsSubis.Count) ecarts += " crises retenues " + v.EvenementsSubis.Count + " -> " + relue.EvenementsSubis.Count;
            if (relue.HistoriquePopulation.Count != v.HistoriquePopulation.Count) ecarts += " mois de courbes " + v.HistoriquePopulation.Count + " -> " + relue.HistoriquePopulation.Count;
            if (ecarts != "") r.Noter("Sauvegarde relue différente de la partie", "mois " + mois + " :" + ecarts);
        }
        catch (System.Exception e)
        {
            r.Noter("Sauvegarde impossible à relire", "mois " + mois + " : " + e.Message);
        }
    }

    static void Viser(Vector3 position, Vector3 cible)
    {
        Transform cam = Camera.main.transform;
        cam.position = position;
        cam.rotation = Quaternion.LookRotation(cible - position);
    }

    // ----- Contrôle des animations : drapeau de la mairie, fleuve et ponts, dépôt de cars -----
    float prochainControleDesAnimations, barriereLaPlusLevee, battementLePlusFort, courantAvant = float.NaN;
    int controlesDesAnimations, drapeauxAuPlus, mairiesAuPlus, pontsAuPlus, routesSurLEauAuPlus, pontsFaux, moisAvecDepot;
    bool courantVu, drapeauAuSol;
    readonly Dictionary<Drapeau, int> drapeauxImmobiles = new Dictionary<Drapeau, int>();
    readonly HashSet<string> dejaNote = new HashSet<string>();

    /// <summary>Une anomalie qui dure n'est notée qu'une fois par endroit.</summary>
    void Une(RapportEssai r, string libelle, string exemple)
    {
        if (dejaNote.Add(libelle + "|" + exemple)) r.Noter(libelle, exemple);
    }

    void ControlerLesAnimations(Ville ville, RapportEssai r)
    {
        // La barrière ne reste levée que le temps du passage : on la relève à chaque image.
        Circulation circulation = Circulation.Instance;
        if (circulation != null) barriereLaPlusLevee = Mathf.Max(barriereLaPlusLevee, circulation.BarriereLaPlusLevee);
        if (Desserte.Instance != null && !Desserte.Instance.TrainSurSaVoie) Une(r, "train qui roule au-delà du bout de sa voie", "");
        if (Time.unscaledTime < prochainControleDesAnimations) return;
        prochainControleDesAnimations = Time.unscaledTime + 0.4f;
        controlesDesAnimations++;

        // Une mairie, un drapeau : planté sur le toit, au-dessus de la parcelle, et qui bat.
        int mairies = 0;
        foreach (Amenagement a in ville.Amenagements)
        {
            if (!(a is BatimentAdministratif)) continue;
            AmenagementPrefab lien = AmenagementPrefab.Trouver(a);
            if (lien == null) continue;
            mairies++;
            string ou = a.NomAffiche + " en " + a.PosX + "," + a.PosY;
            Drapeau d = lien.GetComponent<Drapeau>();
            if (d == null) { Une(r, "mairie sans drapeau", ou); continue; }
            if (AmenagementSpawner.EnChantier(lien.transform)) continue;
            Vector3 centre = Placement.CentreEmprise(a, 0f), pied = d.Pied;
            float demi = a.Taille * Placement.TailleCase / 2f;
            if (Mathf.Abs(pied.x - centre.x) > demi || Mathf.Abs(pied.z - centre.z) > demi)
                Une(r, "drapeau planté hors de la parcelle de la mairie", ou + " : pied en " + pied.x.ToString("0") + "," + pied.z.ToString("0"));
            if (!d.SurLeToit) { drapeauAuSol = true; Une(r, "drapeau planté au sol : aucun toit trouvé sur la mairie", ou); }
            else if (pied.y < 2f) Une(r, "drapeau annoncé sur le toit mais posé au ras du sol", ou + " : hauteur " + pied.y.ToString("0.0"));
            battementLePlusFort = Mathf.Max(battementLePlusFort, d.Battement);
            int immobile;
            drapeauxImmobiles.TryGetValue(d, out immobile);
            immobile = d.Battement < 0.0005f ? immobile + 1 : 0;
            drapeauxImmobiles[d] = immobile;
            if (immobile == 3) r.Noter("drapeau figé", ou);
        }
        mairiesAuPlus = Mathf.Max(mairiesAuPlus, mairies);
        drapeauxAuPlus = Mathf.Max(drapeauxAuPlus, Drapeau.Hisses.Count);
        if (Drapeau.Hisses.Count > mairies) Une(r, "plus de drapeaux que de mairies", Drapeau.Hisses.Count + " drapeaux pour " + mairies + " mairies");

        // Le fleuve : un lit creusé, de l'eau qui coule, et un pont sous chaque route qui le franchit.
        Relief3D relief = Relief3D.Instance;
        if (relief != null && ville.Map.AUnRelief)
        {
            if (!relief.LitCreuse) Une(r, "fleuve resté à plat : le sol n'a pas pu être creusé", "");
            float courant = relief.Courant;
            if (!float.IsNaN(courant) && !float.IsNaN(courantAvant) && courant != courantAvant) courantVu = true;
            courantAvant = courant;
            if (controlesDesAnimations % 5 == 0)
            {
                int surLEau = 0;
                for (int y = 0; y < ville.Map.Taille; y++)
                    for (int x = 0; x < ville.Map.Taille; x++)
                        if (ville.Map.NatureEn(x, y) == Nature.Eau && Reseau.EstRoute(ville.Map, x, y)) surLEau++;
                routesSurLEauAuPlus = Mathf.Max(routesSurLEauAuPlus, surLEau);
                pontsAuPlus = Mathf.Max(pontsAuPlus, relief.PontsPoses);
                // Les ponts suivent les routes à la demi-seconde : seul un écart qui dure est une anomalie.
                pontsFaux = relief.LitCreuse && surLEau != relief.PontsPoses ? pontsFaux + 1 : 0;
                if (pontsFaux == 3) r.Noter("routes sur l'eau et ponts ne correspondent pas", surLEau + " cases de route sur l'eau, " + relief.PontsPoses + " ponts");
            }
        }
    }

    /// <summary>Le bilan des animations, à la fin de la partie.</summary>
    void BilanDesAnimations(Ville ville, RapportEssai r, StringBuilder sb)
    {
        Circulation circulation = Circulation.Instance;
        Relief3D relief = Relief3D.Instance;
        Desserte desserte = Desserte.Instance;
        sb.AppendLine("ANIMATIONS (" + controlesDesAnimations + " contrôles)");
        sb.AppendLine("  Drapeaux : " + drapeauxAuPlus + " hissés pour " + mairiesAuPlus + " mairies" + (drapeauAuSol ? " (au sol, faute de toit)" : "") + " ; battement le plus fort : " + battementLePlusFort.ToString("0.000") + " par image");
        if (mairiesAuPlus > 0 && battementLePlusFort <= 0f) r.Noter("le drapeau n'a jamais bougé de toute la partie", "");
        if (relief != null && ville.Map.AUnRelief)
        {
            sb.AppendLine("  Fleuve : lit " + (relief.LitCreuse ? "creusé" : "à plat") + ", courant " + (courantVu ? "visible" : "immobile") + " ; au plus " + routesSurLEauAuPlus + " cases de route sur l'eau et " + pontsAuPlus + " ponts");
            if (!courantVu) r.Noter("l'eau du fleuve ne coule pas", "");
        }
        if (circulation != null)
        {
            int depots = 0;
            foreach (Amenagement a in ville.Amenagements) if (a is CompagnieTransport && a.EstConnecte) depots++;
            sb.AppendLine("  Dépôts de cars : " + depots + " reliés pendant " + moisAvecDepot + " mois ; cars sortis de leur place " + circulation.CarsSortisDuDepot + ", rentrés se ranger " + circulation.CarsRentresAuDepot
                + ", garés à la fin " + circulation.CarsAuDepot + ", en tournée à la fin " + circulation.CarsEnTournee + " ; barrière levée jusqu'à " + barriereLaPlusLevee.ToString("0") + "°");
            if (moisAvecDepot >= 12 && ville.Population >= 200 && circulation.CarsSortisDuDepot == 0) r.Noter("dépôt de cars relié depuis un an, aucun car garé n'en est sorti", moisAvecDepot + " mois");
            if (circulation.CarsSortisDuDepot >= 3 && circulation.CarsRentresAuDepot == 0) r.Noter("des cars sortent du dépôt mais aucun n'y rentre", circulation.CarsSortisDuDepot + " sortis");
            if (circulation.CarsSortisDuDepot > 0 && barriereLaPlusLevee < 45f) r.Noter("barrière du dépôt jamais levée au passage des cars", "levée au plus de " + barriereLaPlusLevee.ToString("0") + "°");
        }
        if (desserte != null)
        {
            sb.AppendLine("  Trains passés : " + desserte.TrainsPasses + " ; avions passés : " + desserte.AvionsPasses + " ; quais de gare : " + desserte.QuaisPoses);
            sb.AppendLine("  Voie ferrée : " + desserte.EntreesDeTunnel + " entrées de tunnel, mur de soutènement " + (desserte.MurDeSoutenementPose ? "posé" : "absent")
                + ", passage à niveau du décor " + (desserte.PassageANiveauRetire ? "retiré" : "toujours là"));
            if (ville.NumeroTour >= 60 && desserte.TrainsPasses == 0) r.Noter("aucun train n'est passé de toute la partie", "");
            if (desserte.EntreesDeTunnel == 0) r.Noter("la voie ferrée s'enfonce dans les collines sans tunnel", "");
            if (!desserte.MurDeSoutenementPose) r.Noter("le pied de colline recouvre toujours les rails le long de la carte", "");
            if (!desserte.PassageANiveauRetire) r.Noter("le décor garde une route qui coupe des rails à niveau", "");
        }
    }

    /// <summary>Place la caméra au-dessus du centre de la ville bâtie, de trois quarts : la vue la plus chargée du jeu.</summary>
    static void VueDEnsemble(Ville ville)
    {
        Vector3 centre = Vector3.zero;
        int poses = 0;
        foreach (Amenagement a in ville.Amenagements)
        {
            centre += Placement.CentreEmprise(a, 0f);
            poses++;
        }
        if (poses == 0) return;
        centre /= poses;
        Viser(centre + new Vector3(110f, 190f, -160f), centre);
    }

    /// <summary>Ce que la scène donne à dessiner, par famille : c'est le nombre de pièces qui fait la charge de l'affichage.</summary>
    static void RecenserLAffichage(StringBuilder sb, out int rendus, out int ombres)
    {
        rendus = 0;
        ombres = 0;
        int dalles = 0, chaussees = 0, piecesDeBatiment = 0, lotsDeBatiment = 0, ajouts = 0, decor = 0;
        Dictionary<string, int> autres = new Dictionary<string, int>();
        foreach (Renderer rendu in FindObjectsOfType<Renderer>())
        {
            if (!rendu.enabled) continue;
            rendus++;
            if (rendu.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) ombres++;
            AmenagementPrefab lien = rendu.GetComponentInParent<AmenagementPrefab>();
            if (lien != null && lien.Amenagement is Route) { if (rendu.transform == lien.transform) dalles++; else chaussees++; }
            else if (lien != null)
            {
                if (PiecesGroupees.EstUnGroupe(rendu)) lotsDeBatiment++;
                else if (rendu.GetComponentInParent<HorsVolume>() != null || rendu is ParticleSystemRenderer) ajouts++;
                else piecesDeBatiment++;
            }
            else
            {
                // Hors de la ville : on remonte jusqu'à l'objet posé sous la racine de la scène, ou sous « Game ».
                Transform t = rendu.transform;
                bool duDecor = false;
                while (t.parent != null && t.parent.name != "Game") { if (t.parent.name == "Alentour") duDecor = true; t = t.parent; }
                if (duDecor || t.name == "Alentour") decor++;
                else { int n; autres.TryGetValue(t.name, out n); autres[t.name] = n + 1; }
            }
        }
        List<KeyValuePair<string, int>> familles = new List<KeyValuePair<string, int>>(autres);
        familles.Sort((x, y) => y.Value.CompareTo(x.Value));
        string reste = "";
        for (int i = 0; i < familles.Count && i < 8; i++) reste += (i > 0 ? ", " : "") + familles[i].Key + " " + familles[i].Value;
        sb.AppendLine("  pièces affichées par famille : routes " + (dalles + chaussees) + " (" + dalles + " dalles, " + chaussees + " couches de chaussée), bâtiments "
            + (piecesDeBatiment + lotsDeBatiment + ajouts) + " (" + piecesDeBatiment + " pièces d'origine, " + lotsDeBatiment + " maillages fondus, " + ajouts + " ajouts : parcelles, fenêtres, fumées), décor " + decor
            + " ; le reste : " + reste);
        sb.AppendLine("  regroupement : " + PiecesGroupees.Bilan() + " ; lots : " + Lots.Pieces + " pièces (façades, lanternes, chaussées) dans " + Lots.Maillages + " maillages" + (Lots.Actif ? "" : " — lots coupés"));
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(dossier);
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
        Manager.GraineForcee = 1000 + numero * 37;
        List<string> erreurs = new List<string>();
        Application.logMessageReceived += (message, pile, type) =>
        {
            if ((type == LogType.Exception || type == LogType.Error) && erreurs.Count < 30)
                erreurs.Add(type + " : " + message + " | " + (pile ?? "").Replace("\n", " / "));
        };
        yield return new WaitForSecondsRealtime(1.5f);

        string[] arguments = System.Environment.GetCommandLineArgs();
        // « -sansgroupes » coupe le regroupement des pièces de bâtiments, pour mesurer ce qu'il apporte.
        if (System.Array.IndexOf(arguments, "-sansgroupes") >= 0) PiecesGroupees.Actif = false;
        if (System.Array.IndexOf(arguments, "-sanslots") >= 0) Lots.Actif = false;
        if (System.Array.IndexOf(arguments, "-sansscenes") >= 0) Scenes.Actif = false;
        bool duel = System.Array.IndexOf(arguments, "-duel") >= 0 && System.Array.IndexOf(arguments, "-duel") + 1 < arguments.Length;
        // « -mode sprint|austerite|marathon|bacasable » joue un autre mode ; « -mois N » borne la partie (le bac à sable n'a pas de chrono).
        ModeDeJeu mode = ModeDeJeu.ContreLaMontre;
        int iMode = System.Array.IndexOf(arguments, "-mode");
        if (iMode >= 0 && iMode + 1 < arguments.Length)
        {
            string m = arguments[iMode + 1].ToLowerInvariant();
            mode = m == "sprint" ? ModeDeJeu.Sprint : m == "austerite" ? ModeDeJeu.Austerite : m == "marathon" ? ModeDeJeu.Marathon : m == "bacasable" ? ModeDeJeu.BacASable : ModeDeJeu.ContreLaMontre;
        }
        int moisMax = mode == ModeDeJeu.BacASable ? 240 : 100000;
        int iMois = System.Array.IndexOf(arguments, "-mois");
        if (iMois >= 0 && iMois + 1 < arguments.Length) int.TryParse(arguments[iMois + 1], out moisMax);
        bool sansChrono = !ConfigPartie.Pour(mode).AUneLimiteDeTemps;
        // En duel, c'est le départ donné par l'hôte qui lance la partie, chez les deux instances.
        if (duel) yield return PartieDuel.LancerPourEssai(arguments, numero, vitesse);
        else FindObjectOfType<Manager>().StartGame(mode == ModeDeJeu.ContreLaMontre ? ConfigPartie.Pour(mode) : ConfigPartie.PourJouer(mode, Manager.GraineForcee ?? 1));
        yield return new WaitForSecondsRealtime(1.5f);
        GameManager gm = FindObjectOfType<GameManager>();
        Ville ville = gm.ville;
        MouseRayCast souris = FindObjectOfType<MouseRayCast>();
        if (souris != null) souris.enabled = false;
        Pietons pietons = FindObjectOfType<Pietons>();
        RapportEssai rapport = new RapportEssai();
        if (pietons != null) pietons.Rapport = rapport;

        JoueurAutomatique joueur = new JoueurAutomatique(ville, numero);
        gm.Play();
        gm.Vitesse = vitesse;

        int dernierMois = -1, imagesLentes = 0, images = 0;
        float debut = Time.realtimeSinceStartup, pireImage = 0f;
        StringBuilder suivi = new StringBuilder();
        HashSet<TypeEvenement> vus = new HashSet<TypeEvenement>();
        // Chaque type d'événement est joué au moins une fois : ceux que la partie n'a pas tirés sont provoqués.
        Dictionary<int, TypeEvenement> provoques = new Dictionary<int, TypeEvenement>
        {
            { 34, TypeEvenement.Festival }, { 52, TypeEvenement.Greve }, { 68, TypeEvenement.VisiteOfficielle },
            { 84, TypeEvenement.Canicule }, { 96, TypeEvenement.Incendie }, { 104, TypeEvenement.VisiteOfficielle }, { 112, TypeEvenement.Festival },
        };
        string prochaineCapture = null;
        float attente = 0f;
        int capturesDeParc = 0, capturesDeMatch = 0;
        float prochainParc = 0f, prochainMatch = 0f;
        HashSet<string> parcsVus = new HashSet<string>(), parcsRevus = new HashSet<string>();

        int imagesNormales = 0;
        float tempsNormal = 0f;
        float caisseApresJeu = ville.Argent;
        int populationAvant = 0;
        float caisseLaPlusBasse = ville.Argent, caisseLaPlusHaute = ville.Argent;
        int moisDansLeRouge = 0, populationLaPlusHaute = 0;
        while ((sansChrono || ville.TempsRestant > 4) && !gm.PartieTerminee && dernierMois < moisMax)
        {
            images++;
            float image = Time.unscaledDeltaTime;
            // Les dernières secondes se jouent à vitesse normale : c'est la fluidité que le joueur aura dans cette ville.
            bool fin = sansChrono ? dernierMois >= moisMax - 1 : ville.TempsRestant <= 20;
            if (fin && !duel)
            {
                if (gm.Vitesse != 1)
                {
                    gm.Vitesse = 1;
                    rapport.sansControle = true;
                    Mesures.Ouvrir();
                }
                else { imagesNormales++; tempsNormal += image; Mesures.Relever(); }
                // Toujours la même vue pendant la mesure, pour comparer une partie à l'autre : toute la ville, de haut.
                if (prochaineCapture == null) VueDEnsemble(ville);
            }
            if (images > 30) { pireImage = Mathf.Max(pireImage, image); if (image > 0.1f) imagesLentes++; }
            if (ville.EvenementEnCours != null) vus.Add(ville.EvenementEnCours.Type);
            if (!rapport.sansControle) ControlerLesAnimations(ville, rapport);

            if (ville.NumeroTour != dernierMois)
            {
                dernierMois = ville.NumeroTour;
                Controler(ville, rapport, dernierMois, caisseApresJeu, populationAvant);
                caisseLaPlusBasse = Mathf.Min(caisseLaPlusBasse, ville.Argent);
                caisseLaPlusHaute = Mathf.Max(caisseLaPlusHaute, ville.Argent);
                populationLaPlusHaute = Mathf.Max(populationLaPlusHaute, ville.Population);
                if (ville.Argent < 0) moisDansLeRouge++;
                foreach (Amenagement depot in ville.Amenagements)
                    if (depot is CompagnieTransport && depot.EstConnecte) { moisAvecDepot++; break; }
                populationAvant = ville.Population;
                if (!duel && (dernierMois == 60 || dernierMois == 150)) ControlerLaSauvegarde(ville, rapport, dernierMois);
                joueur.JouerUnMois();
                caisseApresJeu = ville.Argent;
                TypeEvenement aProvoquer;
                if (provoques.TryGetValue(dernierMois, out aProvoquer) && ville.EvenementEnCours == null && ville.Population >= 50)
                    ville.DeclencherEvenement(aProvoquer);
                if (dernierMois % 10 == 0)
                    suivi.AppendLine("  mois " + dernierMois + " : " + ville.Population + " habitants, " + Texte.Nombre(ville.Argent) + " en caisse, bonheur " + Texte.Pourcent(ville.Bonheur)
                        + ", " + (pietons != null ? pietons.NombreRecenses + " personnes suivies dont " + pietons.NombreVisibles + " visibles" : "") + ", " + (1f / Mathf.Max(0.001f, image)).ToString("0") + " images/s");
                if (dernierMois == 40) prochaineCapture = "-a-mois-40";
                if (duel && dernierMois == 20) prochaineCapture = "-duel-mois-20";
                if (dernierMois == 80) prochaineCapture = "-b-mois-80";
                if (dernierMois == 116) prochaineCapture = "-c-fin";
            }

            // Une capture : on se place au-dessus d'une personne visible, de préférence dans un attroupement.
            if (prochaineCapture != null && pietons != null)
            {
                attente += Time.unscaledDeltaTime;
                Transform sujet = pietons.UnePersonneVisible(true) ?? (attente > 1.5f ? pietons.UnePersonneVisible(false) : null);
                if (sujet != null || attente > 6f)
                {
                    Vector3 cible = sujet != null ? sujet.position : Placement.CentreCase(8, Ville.SortieY, 0f);
                    Viser(cible + new Vector3(22f, 30f, -34f), cible);
                    yield return Capturer(prochaineCapture);
                    Viser(cible + new Vector3(90f, 150f, -130f), cible);
                    yield return Capturer(prochaineCapture + "-large");
                    prochaineCapture = null;
                    attente = 0f;
                }
            }
            // Une voiture entre au parking d'un bâtiment, ou en sort : on va la voir (trois fois par partie au plus).
            if (prochaineCapture == null && Circulation.Instance != null && Time.unscaledTime > prochainParc)
            {
                string nomDuParc;
                Transform manoeuvre = Circulation.Instance.UneManoeuvreAuParc(parcsVus, out nomDuParc);
                if (manoeuvre != null)
                {
                    capturesDeParc++;
                    // Un parking déjà photographié le sera encore une fois, pas plus : place aux autres.
                    if (!parcsRevus.Add(nomDuParc)) parcsVus.Add(nomDuParc);
                    prochainParc = Time.unscaledTime + 3f;
                    Viser(manoeuvre.position + new Vector3(16f, 26f, -24f), manoeuvre.position);
                    yield return Capturer("-parc-" + capturesDeParc + "-" + nomDuParc.Replace(' ', '-').Replace("é", "e").Replace("à", "a"));
                }
            }
            // Le match du stade : une vue du terrain pendant qu'on y joue.
            if (capturesDeMatch < 2 && prochaineCapture == null && Scenes.Instance != null && Time.unscaledTime > prochainMatch)
            {
                Transform joueurDeFoot = Scenes.Instance.UnFigurant(Scenes.Role.Arbitre);
                if (joueurDeFoot != null)
                {
                    capturesDeMatch++;
                    prochainMatch = Time.unscaledTime + 2.5f;
                    Viser(joueurDeFoot.position + new Vector3(30f, 46f, -44f), joueurDeFoot.position);
                    yield return Capturer("-match-" + capturesDeMatch);
                }
            }
            yield return null;
        }

        // Le rapport.
        float duree = Time.realtimeSinceStartup - debut;
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("ESSAI " + numero + " — " + joueur.Description);
        sb.AppendLine("Mode : " + ConfigPartie.Pour(mode).Nom + " ; caisse de " + Texte.Nombre(caisseLaPlusBasse) + " à " + Texte.Nombre(caisseLaPlusHaute) + ", " + moisDansLeRouge + " mois dans le rouge ; population la plus haute " + populationLaPlusHaute);
        if (!duel) ControlerLaSauvegarde(ville, rapport, dernierMois);
        if (tempsNormal > 1f)
        {
            sb.AppendLine("À vitesse ×1 en fin de partie : " + (imagesNormales / tempsNormal).ToString("0") + " images par seconde (" + imagesNormales + " images en " + tempsNormal.ToString("0.0") + " s), soit " + (1000f * tempsNormal / imagesNormales).ToString("0.0") + " ms par image");
            sb.Append(Mesures.Bilan());
            int rendus, ombres;
            RecenserLAffichage(sb, out rendus, out ombres);
            sb.AppendLine("  scène : " + FindObjectsOfType<Transform>().Length + " objets, " + rendus + " pièces affichées dont " + ombres + " portent une ombre, " + FindObjectsOfType<Collider>().Length + " volumes de collision, "
                + FindObjectsOfType<Animator>().Length + " animateurs, " + FindObjectsOfType<ParticleSystem>().Length + " systèmes de particules, " + FindObjectsOfType<Light>().Length + " lumières ; qualité « "
                + QualitySettings.names[QualitySettings.GetQualityLevel()] + " », ombres jusqu'à " + QualitySettings.shadowDistance.ToString("0") + ", écran " + Screen.width + "×" + Screen.height);
        }
        Mesures.Fermer();
        sb.AppendLine("Partie de " + dernierMois + " mois jouée en " + duree.ToString("0") + " s (vitesse demandée ×" + vitesse + ", réelle ×" + (dernierMois * Regles.DureeTourSecondes / Mathf.Max(1f, duree)).ToString("0.0") + ")");
        sb.AppendLine("Images : " + images + ", la plus lente " + (pireImage * 1000f).ToString("0") + " ms, " + imagesLentes + " au-dessus de 100 ms");
        sb.AppendLine("Ville : " + ville.Population + " habitants, " + ville.Amenagements.Count + " aménagements, " + joueur.Construits + " bâtiments posés par le joueur automatique, bonheur " + Texte.Pourcent(ville.Bonheur));
        int nonRelies = 0;
        foreach (Amenagement a in ville.Amenagements) if (!(a is Route) && !a.EstConnecte) nonRelies++;
        sb.AppendLine("Bâtiments non reliés à la fin : " + nonRelies);
        sb.AppendLine("Habitants : " + rapport.maxSuivis + " personnes suivies au plus, " + rapport.maxVisibles + " visibles à la fois au plus, " + rapport.maxSurPlace + " à vue sur un lieu au plus");
        sb.AppendLine("Trajets à pied : " + rapport.trajets + " ; trajets trop longs faits en voiture : " + rapport.enVoiture + " ; sorties refusées faute de place à l'écran : " + rapport.refusFauteDePlace);
        sb.AppendLine("Trajets d'habitants vus en voiture : " + rapport.trajetsEnVoiture + " ; véhicules sur les routes à la fois, au plus : " + rapport.maxVoitures);
        sb.AppendLine("Nœuds de circulation défaits par un passage forcé : " + rapport.deblocages);
        float roulage = Mathf.Max(1f, rapport.secondesDeRoulage);
        sb.AppendLine("Chevauchements : sur " + rapport.secondesDeRoulage.ToString("0") + " s de véhicule en mouvement, " + rapport.secondesEmpilees.ToString("0.0") + " s dans un autre véhicule ("
            + (100f * rapport.secondesEmpilees / roulage).ToString("0.00") + " %), " + rapport.secondesDansUneGaree.ToString("0.0") + " s dans une voiture garée (" + (100f * rapport.secondesDansUneGaree / roulage).ToString("0.00") + " %)");
        sb.AppendLine("Voitures garées le long des rues à la fois, au plus : " + rapport.maxGarees);
        sb.AppendLine("Piétons et véhicules : sur " + rapport.secondesDeMarche.ToString("0") + " s de marche, " + rapport.secondesDePietonDansUnVehicule.ToString("0.0") + " s dans la carrosserie d'un véhicule ("
            + (100f * rapport.secondesDePietonDansUnVehicule / Mathf.Max(1f, rapport.secondesDeMarche)).ToString("0.000") + " %) ; " + rapport.pietonsQuiOntAttendu + " attentes au bord de la chaussée, dont " + rapport.pietonsPasses + " à bout de patience");
        if (Scenes.Instance != null) sb.AppendLine("Scènes des bâtiments : " + Scenes.Instance.Bilan());
        if (Circulation.Instance != null) sb.AppendLine("Parkings des bâtiments : " + Circulation.Instance.NombreDeParcs + " en service ; " + Circulation.Instance.EntreesAuParc + " voitures y sont entrées se garer, "
            + Circulation.Instance.SortiesDuParc + " en sont ressorties ; " + Circulation.Instance.MaxAuParc + " garées à la fois au plus");
        if (Circulation.Instance != null) sb.Append(Circulation.Instance.BilanDesParcs(ville));
        foreach (string ligne in joueur.JournalDesParkings) sb.AppendLine("  pose : " + ligne);
        int rues = 0, saturees = 0, chargees = 0, vides = 0;
        foreach (Amenagement a in ville.Amenagements)
        {
            Route r = a as Route;
            if (r == null || r.EstSortie) continue;
            rues++;
            float sat = ville.SaturationEn(r.PosX, r.PosY);
            if (sat > 1f) saturees++; else if (sat > 0.8f) chargees++;
            if (ville.ChargeEn(r.PosX, r.PosY) <= 0f) vides++;
        }
        sb.AppendLine("Trafic à la fin : embouteillage " + ville.Embouteillage.ToString("0.0") + " ; sur " + rues + " cases de rue, " + saturees + " saturées, " + chargees + " chargées à plus de 80 %, " + vides + " sans aucun passage");
        sb.AppendLine("Budget du dernier mois : revenu " + Texte.NombreSigne(ville.Revenu) + " (recettes " + Texte.Nombre(ville.RecettesDuMois) + ", dépenses " + Texte.Nombre(ville.DepensesDuMois) + ") ; arrivées possibles par mois : " + ville.ArriveesMaxParMois + " ; caisse qui dort : -" + ville.MalusDeCagnotte.ToString("0.#") + " bonheur");
        foreach (KeyValuePair<PosteBudget, float> ligne in ville.DetailDuBudget())
            sb.AppendLine("  " + Ville.NomDuPoste(ligne.Key) + " : " + Texte.NombreSigne(ligne.Value));
        BilanDesAnimations(ville, rapport, sb);
        ville.CloreLeMandat();
        if (duel && PartieDuel.Session != null)
        {
            // Le score final part vers l'autre instance ; on laisse le temps au sien d'arriver.
            gm.FinDePartie();
            float limite = Time.realtimeSinceStartup + 25f;
            while (!PartieDuel.Session.TousOntFini && Time.realtimeSinceStartup < limite) yield return null;
            yield return new WaitForSecondsRealtime(4f);
            yield return Capturer("-duel-fin");
            SessionDuel session = PartieDuel.Session;
            sb.AppendLine("DUEL");
            sb.AppendLine("  Rôle : " + (session.EstHote ? "hôte" : "invité") + ", joueur n° " + session.MonNumero + ", graine " + session.Graine + ", phase " + session.Phase + (session.Motif != null ? " (" + session.Motif + ")" : ""));
            sb.AppendLine("  Verdicts reçus : " + PartieDuel.VerdictsRecus + " ; mois avec échange à la bourse : " + PartieDuel.MoisAvecEchange + " ; cumul de la bourse : " + Texte.NombreSigne(ville.CumulDeLaBourse)
                + " ; part migratoire de ×" + PartieDuel.MigrationLaPlusBasse.ToString("0.00") + " à ×" + PartieDuel.MigrationLaPlusHaute.ToString("0.00"));
            if (session.DernierVerdict != null)
                foreach (Jalon jalon in session.DernierVerdict.Jalons)
                    sb.AppendLine("  Jalon « " + Region.NomDuJalon(jalon.Type, ville.Options.NombreDeTours) + " » : " + (jalon.Detenteur < 0 ? "à prendre" : jalon.NomDuDetenteur + " au mois " + jalon.Tour));
            int rangDuel = 0;
            foreach (JoueurDeDuel j in session.Classement())
                sb.AppendLine("  " + (++rangDuel) + ". " + j.Nom + (j.Resume != null ? " : " + j.Resume.Score + " points, " + j.Resume.Population + " habitants, bonheur " + Texte.Pourcent(j.Resume.Bonheur) + ", mois " + j.Resume.Tour + (j.Resume.Termine ? ", mandat clos" : ", pas fini") : " : aucun résumé"));
            sb.AppendLine("  Mon score local : " + ville.CalculerScore().Total + " (jalons " + ville.CalculerScore().PointsJalons + ")");
        }
        sb.AppendLine("PHASE 3");
        foreach (Prix prix in ville.PrixDuJury)
            sb.AppendLine("  " + (prix.Secret ? "[secret] " : "") + prix.Nom + " : " + (prix.Obtenu ? "DÉCERNÉ +" + prix.Points : "non décerné") + " (" + prix.Mesure + ")");
        sb.AppendLine("  Rues : " + ville.Rues.Trajets + " trajets dont " + ville.Rues.TrajetsBloques + " bloqués (fluidité " + ville.Rues.Fluidite + " %), " + ville.Rues.PartAPied + " % des trajets vers le travail à pied");
        Gazette gazette = ville.RedigerLaGazette();
        sb.AppendLine("  Gazette : " + gazette.Manchette + " | " + gazette.TitreDuPortrait + " : " + gazette.Portrait);
        System.Collections.Generic.List<string> tampons = new System.Collections.Generic.List<string>();
        foreach (BilanDeTrimestre bilan in ville.Bilans) tampons.Add("T" + bilan.Numero + " " + (bilan.Tampon == TamponDeTrimestre.Florissant ? "florissant" : "sous tension (" + string.Join(", ", bilan.Reproches.ToArray()) + ")"));
        sb.AppendLine("  Trimestres : " + (tampons.Count > 0 ? string.Join(" ; ", tampons.ToArray()) : "aucun bilan"));
        sb.AppendLine("  Cartes de l'UE retenues : " + (ville.CartesRetenues.Count > 0 ? string.Join(", ", ville.CartesRetenues.ConvertAll(c => c.ToString()).ToArray()) : "aucune"));
        foreach (Promesse promesse in ville.Promesses)
            sb.AppendLine("  Promesse (" + promesse.Crise + ", mois " + promesse.Echeance + ") : " + promesse.Texte + " -> " + promesse.Etat);
        if (ville.Promesses.Count == 0) sb.AppendLine("  Promesses : aucune proposée");
        sb.AppendLine("PHASE 2");
        sb.AppendLine("  Pointages du matin : " + rapport.matins + " matins, " + rapport.pointages + " personnes attendues, " + rapport.retards + " en retard (" + (rapport.pointages > 0 ? (100f * rapport.retards / rapport.pointages).ToString("0") : "0") + " %), " + rapport.employeursPenalises + " journées d'employeur sous 75 % de ponctualité");
        sb.AppendLine("  Sorties culturelles du soir : " + rapport.sortiesDuSoir + " dont " + rapport.sortiesDuSoirEnVoiture + " en voiture ; camions de commerce partis pendant la soirée : " + rapport.livraisonsDuSoir);
        sb.AppendLine("  Bourse à l'emploi : " + ville.Registre.Echanges + " échanges de postes ; embourgeoisement : " + ville.Embourgeoisements + " immeubles, " + ville.Registre.Evictions + " personnes repoussées plus loin");
        sb.AppendLine("  Demandes d'habitants : " + ville.Demandes.Count + " reçues, " + ville.DemandesTenues + " tenues" + (ville.Demandes.Count > 0 ? " ; dernière : " + ville.Demandes[ville.Demandes.Count - 1].Texte + " [" + ville.Demandes[ville.Demandes.Count - 1].Etat + "]" : ""));
        sb.AppendLine("  Façades à la fin : " + (Facades.Instance != null ? Facades.Instance.Fleuries + " fleuries, " + Facades.Instance.Degradees + " dégradées" : "non suivies"));
        Registre registre = ville.Registre;
        sb.AppendLine("Registre des habitants : " + registre.Habitants.Count + " suivis à la fin ; " + registre.Arrivees + " arrivées, " + registre.Departs + " départs, " + registre.Demenagements + " déménagements, " + registre.Embauches + " embauches, " + registre.EmploisPerdus + " emplois perdus");
        int secours = 0;
        foreach (KeyValuePair<string, int> s in rapport.secours) secours += s.Value;
        sb.AppendLine("TÉLÉPORTATIONS DE SECOURS (objectif : aucune) : " + secours);
        foreach (KeyValuePair<string, int> s in rapport.secours) sb.AppendLine("  " + s.Value + " × " + s.Key);
        sb.AppendLine("ATTENTES AVANT DE PARTIR");
        foreach (KeyValuePair<string, int> s in rapport.attentes) sb.AppendLine("  " + s.Value + " × " + s.Key);
        sb.AppendLine("Livraisons : " + ville.LivraisonsRecues + " camions arrivés ; " + ville.MoisDArret + " mois passés à l'arrêt par des bâtiments ; " + ville.BatimentsALArret + " à l'arrêt à la fin");
        sb.AppendLine("VÉHICULES RETIRÉS AVANT D'ARRIVER");
        foreach (KeyValuePair<string, int> s in rapport.vehiculesPerdus) sb.AppendLine("  " + s.Value + " × " + s.Key);
        sb.AppendLine("VÉHICULES MIS EN CIRCULATION");
        foreach (KeyValuePair<string, int> v in rapport.vehicules) sb.AppendLine("  " + v.Value + " × " + v.Key);
        sb.AppendLine();
        sb.AppendLine("ANOMALIES (" + rapport.anomalies.Count + " sortes)");
        foreach (KeyValuePair<string, int> a in rapport.anomalies)
            sb.AppendLine("  " + a.Value + " × " + a.Key + "   [ex. : " + rapport.exemples[a.Key] + "]");
        if (rapport.traversees.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("PIÉTONS VUS DANS UN VÉHICULE (les " + rapport.traversees.Count + " premiers)");
            foreach (string t in rapport.traversees) sb.AppendLine("  " + t);
        }
        if (erreurs.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("ERREURS DU JEU (" + erreurs.Count + ")");
            foreach (string e in erreurs) sb.AppendLine("  " + (e.Length > 400 ? e.Substring(0, 400) : e));
        }
        sb.AppendLine();
        sb.AppendLine("ÉVÉNEMENTS vus : " + string.Join(", ", new List<TypeEvenement>(vus).ConvertAll(t => t.ToString()).ToArray()));
        foreach (KeyValuePair<string, int> f in rapport.foules) sb.AppendLine("  plus grand attroupement pendant " + f.Key + " : " + f.Value);
        sb.AppendLine("SORTIES");
        foreach (KeyValuePair<string, int> s in rapport.sorties) sb.AppendLine("  " + s.Value + " × " + s.Key);
        sb.AppendLine("ENTRÉES À PIED PAR TYPE DE BÂTIMENT");
        Dictionary<string, int> poses = new Dictionary<string, int>();
        foreach (Amenagement a in ville.Amenagements) if (!(a is Route)) RapportEssai.Compter(poses, a.NomAffiche);
        foreach (KeyValuePair<string, int> p in poses)
        {
            int n;
            rapport.entrees.TryGetValue(p.Key, out n);
            sb.AppendLine("  " + p.Key + " (" + p.Value + " posés) : " + n + " entrées");
        }
        sb.AppendLine("SUIVI");
        sb.Append(suivi);
        File.WriteAllText(Nom(".txt"), sb.ToString(), Encoding.UTF8);
        File.WriteAllText(Nom("-termine.txt"), "ok");
        Application.Quit();
    }
}

/// <summary>
/// Joueur automatique des parties d'essai : il construit la ville rue par rue en suivant des priorités simples
/// (ressources, emplois, culture, logements), pose les modèles 3D comme le fait la souris, et joue différemment
/// selon son numéro : écartement des rues, traverses qui créent des carrefours, rythme, goût pour les services,
/// et une liste de bâtiments à essayer qui tourne d'une partie à l'autre pour que tous les types finissent posés.
/// </summary>
public class JoueurAutomatique
{
    class Rangee
    {
        public int Y;
        public int CurseurHaut = 1, CurseurBas = 1;
        public int Longueur;
    }

    readonly Ville v;
    readonly System.Random hasard;
    readonly List<Rangee> rangees = new List<Rangee>();
    readonly List<string> aEssayer = new List<string>();
    readonly Dictionary<string, GameObject> modeles = new Dictionary<string, GameObject>();
    GameObject modeleRoute;
    readonly int clics, ecart, traverse;
    readonly bool services, culture, tourisme, propre, grandeFerme;
    int actions;
    bool mairie;
    readonly bool riche;

    public int Construits { get; private set; }
    public string Description { get; private set; }

    public JoueurAutomatique(Ville ville, int numero)
    {
        v = ville;
        hasard = new System.Random(numero * 7919 + 17);
        clics = 3 + numero % 6;
        ecart = new[] { 14, 18, 22, 26 }[numero % 4];
        traverse = new[] { 0, 13, 17, 9 }[(numero / 2) % 4];
        services = numero % 3 != 1;
        culture = numero % 5 != 3;
        tourisme = numero % 7 != 5;
        propre = numero % 2 == 0;
        grandeFerme = numero % 4 == 2;
        float impots = new[] { 0f, 0f, 2f, 3f, -2f }[numero % 5];
        v.CoefImpotAisee += impots;
        v.CoefImpotMoyenne += impots;
        v.CoefImpotOuvriere += impots;
        // Une partie sur cinq est jouée avec une caisse très garnie, pour voir une grande ville et des rues pleines.
        riche = numero % 5 == 0;
        if (riche) v.Argent += 45000000f;

        // Rues parallèles de part et d'autre de la sortie, reliées par la colonne x = 0.
        int[] decalages = { 0, 1, -1, 2, -2, 3 };
        foreach (int d in decalages)
        {
            int y = Ville.SortieY + d * ecart;
            if (y > 12 && y < Regles.TailleCarte - 12) rangees.Add(new Rangee { Y = y });
        }

        BanqueInterface banque = BanqueInterface.Instance;
        List<string> tous = new List<string>();
        foreach (BanqueInterface.Batiment entree in banque.batiments)
        {
            AmenagementPrefab lien = entree != null && entree.prefab != null ? entree.prefab.GetComponent<AmenagementPrefab>() : null;
            if (lien == null) continue;
            if (lien.nom == "Route") { modeleRoute = entree.prefab; continue; }
            modeles[lien.nom] = entree.prefab;
            if (Catalogue.Contient(lien.nom) && Catalogue.Creer(lien.nom).Taille <= 10) tous.Add(lien.nom);
        }
        // Douze types à essayer en plus du nécessaire, pris à tour de rôle dans tout le catalogue.
        for (int i = 0; i < 12 && tous.Count > 0; i++) aEssayer.Add(tous[(numero * 12 + i * 5 + numero) % tous.Count]);

        Description = clics + " poses par mois, rues tous les " + ecart + " cases, " + (traverse > 0 ? "traverses tous les " + traverse + " cases" : "pas de traverses")
            + (services ? ", services" : "") + (culture ? ", culture" : "") + (tourisme ? ", tourisme" : "") + (propre ? ", énergie propre" : ", charbon") + (grandeFerme ? ", grande ferme à deux entrées" : "")
            + ", impôts " + (impots >= 0 ? "+" : "") + impots + (riche ? ", caisse de 60 millions" : "") + " ; à essayer : " + string.Join(", ", aEssayer.ToArray());
    }

    /// <summary>« -parkings » : la partie pose aussi les six bâtiments qui ont un parking, une rue devant chaque portail.</summary>
    static readonly bool Parkings = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-parkings") >= 0;
    readonly List<string> parkingsAPoser = new List<string> { "SuperMarché", "Centre 2C Minaire", "Centrale à Charbon", "Poor Dream", "Usine A Monsieur Cocktail", "Groupe Hama Stade" };
    public readonly List<string> JournalDesParkings = new List<string>();

    void PoserUnBatimentAParking()
    {
        string nom = parkingsAPoser[0];
        parkingsAPoser.RemoveAt(0);
        Amenagement modele = Catalogue.Creer(nom);
        v.PopulationMax = Mathf.Max(v.PopulationMax, modele.PopulationRequise);
        v.Argent += modele.Prix + 600000f;
        // Une case libre de chaque côté : c'est là que passera la rue d'un portail latéral.
        foreach (Rangee r in rangees) { r.CurseurHaut++; r.CurseurBas++; }
        int avant = v.Amenagements.Count;
        bool pose = Construire(nom);
        foreach (Rangee r in rangees) { r.CurseurHaut++; r.CurseurBas++; }
        if (!pose) { v.Argent -= modele.Prix + 600000f; JournalDesParkings.Add(nom + " : pas posé"); return; }
        Amenagement a = null;
        for (int i = v.Amenagements.Count - 1; i >= 0 && a == null; i--) if (v.Amenagements[i].Nom == nom) a = v.Amenagements[i];
        Vector2Int entree, sortie;
        if (a == null || !Circulation.CasesDesPortails(a, out entree, out sortie)) return;
        string suite = "";
        foreach (Vector2Int portail in new[] { entree, sortie })
        {
            if (Reseau.EstRoute(v.Map, portail.x, portail.y)) continue;
            // Le portail donne sur le côté : une rue descend de là jusqu'à la rue de la façade.
            Rangee rue = null;
            foreach (Rangee r in rangees) if (rue == null || Mathf.Abs(r.Y - portail.y) < Mathf.Abs(rue.Y - portail.y)) rue = r;
            bool trace = rue != null && Tracer(new Vector2Int(portail.x, rue.Y), portail);
            suite += ", rue tracée vers le portail " + portail + (trace ? "" : " (refusée)");
        }
        JournalDesParkings.Add(nom + " : posé en (" + a.PosX + ", " + a.PosY + "), portails " + entree + " et " + sortie + suite);
    }

    public void JouerUnMois()
    {
        if (Parkings && parkingsAPoser.Count > 0 && v.NumeroTour >= 10 && v.NumeroTour % 4 == 2) PoserUnBatimentAParking();
        // Le mandat : une carte dès qu'elles sont proposées, un décret si le bilan le permet, et toutes les promesses.
        if (v.CartesProposees.Count > 0) v.RetenirLaCarte(v.CartesProposees[0].Type);
        if (v.DecretDisponible) v.Decreter(v.Argent < 1000000f ? TypeDecret.EmpruntDUrgence : TypeDecret.TreveSociale);
        if (v.PromesseEnCours != null && v.PromesseEnCours.Etat == EtatPromesse.Proposee) v.Promettre();
        actions = clics;
        for (int garde = 0; garde < 30 && actions > 0; garde++)
            if (!UneAction()) break;
        ReglerLaProduction();
    }

    bool Possede(string nom)
    {
        foreach (Amenagement a in v.Amenagements) if (a.Nom == nom) return true;
        return false;
    }

    bool UneAction()
    {
        int capacite = v.CapaciteLogement;
        int cible = Mathf.Max(capacite, 100);
        float eauMax = 0, energieMax = 0, nourritureMax = 0, eauActivites = 0, energieActivites = 0;
        int postesAises = 0, postesMoyens = 0, postesOuvriers = 0, niveauCulture = 0, niveauTourisme = 0;
        foreach (Amenagement a in v.Amenagements)
        {
            if (a is CompagnieEau) eauMax += (a as CompagnieEau).ProductionMax;
            if (a is CompagnieElectricite) energieMax += (a as CompagnieElectricite).ProductionMax * (a is FermeSolaire ? 1f : a.Pollution > 0 ? 0.9f : Regles.ProductionEolienneMin);
            if (a is Primaire) nourritureMax += (a as Primaire).ProductionMax * 0.85f;
            IEmployable e = a as IEmployable;
            if (e != null) { postesAises += e.NbrEmployeMaxAise; postesMoyens += e.NbrEmployeMaxMoyenne; postesOuvriers += e.NbrEmployeMaxOuvriere; }
            Bureau b = a as Bureau;
            if (b != null) { postesAises += (int)(b.MaxPlacesDisponible * 0.8f) * Regles.EmploisAisesParPlace; postesMoyens += (int)(b.MaxPlacesDisponible * 0.8f) * Regles.EmploisMoyensParPlace; }
            if (a is Culture) niveauCulture += (a as Culture).NiveauCulture;
            if (a is Tourisme) niveauTourisme += (a as Tourisme).ImpactTourisme;
            eauActivites += Ville.EauConsommeePar(a);
            energieActivites += Ville.EnergieConsommeePar(a);
        }
        float besoinEau = cible * Regles.EauParHabitant + eauActivites;
        float besoinEnergie = cible * Regles.EnergieParHabitant + energieActivites;
        float besoinNourriture = cible * Regles.NourritureParHabitant;

        if (eauMax < besoinEau) return Construire(v.Argent > 4000000f ? "Tous Allo" : "Chateau d'O") || Construire("Chateau d'O");
        if (energieMax < besoinEnergie)
        {
            if (propre) return Construire(besoinEnergie > 3000000f && v.Argent > 8000000f ? "Centrale Nucléaire" : hasard.Next(3) == 0 ? "Ferme solaire" : "Parc Eolienne") || Construire("Parc Eolienne");
            return Construire(besoinEnergie > 1000000f && v.Argent > 3000000f ? "Centrale à Charbon" : "Parc Eolienne") || Construire("Parc Eolienne");
        }
        if (propre && v.Pollution >= 12f) return Construire("Foret");
        if (nourritureMax < besoinNourriture && !SansFerme)
        {
            if (grandeFerme && besoinNourriture > 3000 && v.Argent > 5000000f && !Possede("Ferme Eau Jé Aime")) return ConstruireLaGrandeFerme();
            return Construire(besoinNourriture > 2500 && v.Argent > 2000000f ? "Ferme t'a Bouc Heu" : "Ferme Bio") || Construire("Ferme Bio");
        }
        if (!mairie && capacite > Regles.PopulationMaxSansMairie * 0.7f)
        {
            if (!Construire("Merry Chrismas")) return false;
            mairie = Possede("Merry Chrismas");
            return true;
        }
        if (v.Population >= 350 && !Possede("Parking") && v.Argent > 2500000f && Construire("Parking")) return true;
        if (postesOuvriers < v.CapaciteLogementOuvriere) return Construire(v.Argent > 4000000f ? "Usine de Aime ST" : "Usine De recyclage") || Construire("Usine De recyclage");
        if (postesMoyens < v.CapaciteLogementMoyenne) return Construire(v.Argent > 3000000f ? "SuperMarché" : hasard.Next(2) == 0 ? "Caffe" : "Draugueux") || Construire("Caffe");
        if (postesAises < v.CapaciteLogementAisee) return Construire(v.Argent > 5000000f ? "Moyen Bureau" : "Petit Bureau") || Construire("Petit Bureau");

        // Un bâtiment de la liste à essayer, quand la caisse le permet et que la ville l'a débloqué.
        if (v.NumeroTour >= 12 && v.NumeroTour % 3 == 0 && aEssayer.Count > 0)
        {
            string nom = aEssayer[0];
            Amenagement essai = Catalogue.Creer(nom);
            if (Possede(nom) && Ville.EstUnique(essai)) aEssayer.RemoveAt(0);
            else
            {
                // Ces essais ne doivent dépendre ni de la caisse ni des paliers : le bâtiment est offert et débloqué.
                aEssayer.RemoveAt(0);
                v.PopulationMax = Mathf.Max(v.PopulationMax, essai.PopulationRequise);
                v.Argent += essai.Prix;
                if (Construire(nom)) return true;
                v.Argent -= essai.Prix;
            }
        }
        if (services)
        {
            string[] liste = { "Marché couvert", "Médiathèque", "Caserne de pompiers", "Station d'épuration", "Palace Hôtel", "Tapage Hôtel", "Hôpital", "Gare routière", "Banque" };
            int[] seuils = { 300, 500, 400, 600, 800, 1000, 1200, 1000 };
            for (int i = 0; i < liste.Length; i++)
                if (v.Population >= seuils[i] && !Possede(liste[i]) && v.Argent > Catalogue.Creer(liste[i]).Prix + 1000000f && Construire(liste[i])) return true;
        }
        if (culture && niveauCulture < (cible + Regles.HabitantsParPointDeCulture) / (float)Regles.HabitantsParPointDeCulture * 0.8f)
        {
            // Ce qui n'est pas encore débloqué ne doit pas arrêter le joueur : il se rabat sur plus simple.
            if (Construire(v.Argent > 3000000f ? "Cinéma" : hasard.Next(2) == 0 ? "Ecole" : "Gym")) return true;
            if (v.Population < 300 && niveauCulture == 0 && Construire("Gym")) return true;
        }
        if (tourisme && niveauTourisme < (cible + Regles.HabitantsParPointDeTourisme) / (float)Regles.HabitantsParPointDeTourisme * 0.5f)
        {
            if (Construire(v.Argent > 6000000f ? "Le Buisson" : hasard.Next(2) == 0 ? "Petit parc" : "Foret")) return true;
            if (niveauTourisme == 0 && Construire("Petit parc")) return true;
        }

        if (capacite - v.Population < Mathf.Max(80, v.Population * 0.3f)) return ConstruireUnLogement();
        return false;
    }

    bool ConstruireUnLogement()
    {
        int total = v.CapaciteLogement + 50;
        float manqueAises = Regles.PartAisee * total - v.CapaciteLogementAisee;
        float manqueMoyens = Regles.PartMoyenne * total - v.CapaciteLogementMoyenne;
        float manqueOuvriers = Regles.PartOuvriere * total - v.CapaciteLogementOuvriere;
        bool riche = v.Argent > 3000000f;
        int de = hasard.Next(3);
        if (manqueOuvriers >= manqueMoyens && manqueOuvriers >= manqueAises)
            return Construire(riche ? "Immeuble d'Ouvriers" : de == 0 ? "maison d'ouvrier" : "Résidence Ouvrière") || Construire("maison d'ouvrier");
        if (manqueMoyens >= manqueAises)
            return Construire(riche ? "Immeuble Moyenne" : de == 0 ? "Maison Moyenne 2" : de == 1 ? "Maison Moyenne 3" : "Résidence Moyenne") || Construire("Maison Moyenne 2");
        return Construire(riche ? "Immeuble de Luxe" : "Maison Aisée") || Construire("Maison Aisée");
    }

    /// <summary>Duel d'essai : ce maire ne bâtit aucune ferme et compte sur la bourse (« -duel-sans-ferme »).</summary>
    static readonly bool SansFerme = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-duel-sans-ferme") >= 0;

    void ReglerLaProduction()
    {
        if (v.EnDuel && !SansFerme)
        {
            // En duel, tout ce qui dépasse les besoins se vend à la bourse : on produit à plein.
            foreach (Amenagement a in v.Amenagements)
            {
                if (a is Primaire) (a as Primaire).NourritureProduite = (int)(a as Primaire).ProductionMax;
                else if (a is CompagnieElectricite) (a as CompagnieElectricite).EnergieProduite = (int)(a as CompagnieElectricite).ProductionMax;
                else if (a is CompagnieEau) (a as CompagnieEau).EauProduite = (int)(a as CompagnieEau).ProductionMax;
            }
            return;
        }
        float prevue = v.Population * 1.25f + 60f;
        float nourriture = prevue * Regles.NourritureParHabitant;
        foreach (Amenagement a in v.Amenagements)
        {
            Primaire p = a as Primaire;
            if (p == null) continue;
            p.NourritureProduite = (int)Mathf.Min(p.ProductionMax, Mathf.Max(0f, nourriture / Mathf.Max(0.3f, v.Rendement(p))));
            nourriture -= v.ProductionReelle(p);
        }
        float energie = prevue * Regles.EnergieParHabitant;
        foreach (Amenagement a in v.Amenagements) energie += Ville.EnergieConsommeePar(a);
        foreach (Amenagement a in v.Amenagements)
        {
            CompagnieElectricite c = a as CompagnieElectricite;
            if (c == null) continue;
            c.EnergieProduite = (int)Mathf.Min(c.ProductionMax, Mathf.Max(0f, energie / Mathf.Max(0.3f, v.Rendement(c) * 0.85f)));
            energie -= v.ProductionReelle(c);
        }
        float eau = prevue * Regles.EauParHabitant;
        foreach (Amenagement a in v.Amenagements) eau += Ville.EauConsommeePar(a);
        foreach (Amenagement a in v.Amenagements)
        {
            CompagnieEau c = a as CompagnieEau;
            if (c == null) continue;
            c.EauProduite = (int)Mathf.Min(c.ProductionMax, Mathf.Max(0f, eau));
            eau -= c.EauProduite;
        }
    }

    #region Pose sur la carte

    /// <summary>Trace des routes comme le fait le joueur (ponts compris) et pose leurs modèles. Faux si le tracé est impossible.</summary>
    bool Tracer(Vector2Int de, Vector2Int a)
    {
        DevisRoute devis = Reseau.Evaluer(v, Reseau.TraceEnEquerre(de, a), "Route");
        if (devis.Nouvelles.Count == 0) return devis.Bloquees.Count == 0;
        if (!devis.Constructible || devis.Cout > v.Argent - 200000f) return false;
        foreach (Amenagement route in Reseau.Construire(v, devis))
        {
            if (modeleRoute == null) continue;
            GameObject go = Object.Instantiate(modeleRoute);
            go.GetComponent<AmenagementPrefab>().Amenagement = route;
            Placement.Poser(go, route);
        }
        return true;
    }

    /// <summary>Prolonge la rue d'une rangée jusqu'à la colonne voulue, et la relie à la sortie si elle est neuve.</summary>
    bool Desservir(Rangee r, int jusquA)
    {
        jusquA = Mathf.Min(jusquA, Regles.TailleCarte - 2);
        if (r.Longueur >= jusquA) return true;
        if (r.Longueur == 0 && r.Y != Ville.SortieY && !Tracer(new Vector2Int(0, Ville.SortieY), new Vector2Int(0, r.Y))) return false;
        if (!Tracer(new Vector2Int(r.Longueur, r.Y), new Vector2Int(jusquA, r.Y))) return false;
        // Les traverses relient cette rue à la précédente : elles font des carrefours.
        if (traverse > 0)
            for (int x = traverse; x <= jusquA; x += traverse)
            {
                if (x <= r.Longueur) continue;
                foreach (Rangee autre in rangees)
                    if (autre != r && Mathf.Abs(autre.Y - r.Y) == ecart && autre.Longueur >= x) Tracer(new Vector2Int(x, r.Y), new Vector2Int(x, autre.Y));
            }
        r.Longueur = jusquA;
        return true;
    }

    bool SurUneTraverse(int x, int taille)
    {
        if (traverse <= 0) return false;
        for (int i = x; i < x + taille; i++) if (i % traverse == 0) return true;
        return false;
    }

    void PoserLeModele(Amenagement a)
    {
        GameObject prefab;
        if (!modeles.TryGetValue(a.Nom, out prefab) || prefab == null) return;
        GameObject go = Object.Instantiate(prefab);
        go.name = a.Nom;
        go.GetComponent<AmenagementPrefab>().Amenagement = a;
        Placement.Poser(go, a);
        Habillage.Installer(go, a);
    }

    bool Construire(string nom)
    {
        if (!Catalogue.Contient(nom)) return false;
        Amenagement a = Catalogue.Creer(nom);
        if (a.Prix > v.Argent - 150000f || !v.EstDebloque(a)) return false;
        if (Ville.EstUnique(a) && v.DejaPose(a)) return false;
        if (a.Taille > ecart - 2) return false;

        foreach (Rangee r in rangees)
        {
            for (int essai = 0; essai < 6; essai++)
            {
                bool haut = r.CurseurHaut <= r.CurseurBas;
                int curseur = haut ? r.CurseurHaut : r.CurseurBas;
                while (SurUneTraverse(curseur, a.Taille)) curseur++;
                if (curseur + a.Taille >= Regles.TailleCarte - 2) break;
                if (!Desservir(r, curseur + a.Taille + 1)) return false;
                a.PosX = curseur;
                a.PosY = haut ? r.Y - a.Taille : r.Y + 1;
                v.OrienterALaPose(a);
                string refus = v.RaisonDuRefus(a);
                if (refus == null && v.PlacerUnAmenagement(a))
                {
                    if (haut) r.CurseurHaut = curseur + a.Taille; else r.CurseurBas = curseur + a.Taille;
                    PoserLeModele(a);
                    actions--;
                    Construits++;
                    return true;
                }
                // Emplacement pris, sur l'eau ou dans le relief : on essaie un peu plus loin.
                if (haut) r.CurseurHaut = curseur + 1; else r.CurseurBas = curseur + 1;
            }
        }
        return false;
    }

    /// <summary>
    /// La grande ferme a deux entrées, une devant et une derrière : on la pose le long d'une rue et on lui
    /// trace un chemin de contournement jusqu'à son entrée arrière.
    /// </summary>
    bool ConstruireLaGrandeFerme()
    {
        Amenagement a = Catalogue.Creer("Ferme Eau Jé Aime");
        if (a.Taille > ecart - 3 || a.Prix > v.Argent - 800000f || !v.EstDebloque(a)) return Construire("Ferme t'a Bouc Heu");
        foreach (Rangee r in rangees)
        {
            int curseur = r.CurseurHaut + 1;
            while (SurUneTraverse(curseur - 1, a.Taille + 2)) curseur++;
            if (curseur + a.Taille + 2 >= Regles.TailleCarte) continue;
            if (!Desservir(r, curseur + a.Taille + 2)) return false;
            a.PosX = curseur;
            a.PosY = r.Y - a.Taille;
            v.OrienterALaPose(a);
            if (v.RaisonDuRefus(a) != null) { r.CurseurHaut = curseur + 1; continue; }
            // Le contournement : une colonne à gauche de la ferme, puis la rue arrière sur toute sa largeur.
            int arriere = a.PosY - 1;
            if (!Tracer(new Vector2Int(curseur - 1, r.Y), new Vector2Int(curseur - 1, arriere))) { r.CurseurHaut = curseur + 1; continue; }
            if (!Tracer(new Vector2Int(curseur - 1, arriere), new Vector2Int(curseur + a.Taille - 1, arriere))) { r.CurseurHaut = curseur + 1; continue; }
            if (!v.PlacerUnAmenagement(a)) return false;
            r.CurseurHaut = curseur + a.Taille;
            PoserLeModele(a);
            actions--;
            Construits++;
            return true;
        }
        return false;
    }

    #endregion
}
