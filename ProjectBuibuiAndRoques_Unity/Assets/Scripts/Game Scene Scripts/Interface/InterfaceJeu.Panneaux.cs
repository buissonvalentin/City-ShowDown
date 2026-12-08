using System;
using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Suite de l'interface de la partie : panneaux latéraux, fiche du bâtiment sélectionné,
/// écran de fin et habillage du menu de pause.
/// </summary>
public partial class InterfaceJeu
{
    // Panneaux latéraux
    RectTransform cadrePanneau;
    Text titrePanneau;
    readonly Dictionary<string, GameObject> panneaux = new Dictionary<string, GameObject>();
    readonly Dictionary<string, string> titres = new Dictionary<string, string>();
    readonly Dictionary<string, Button> boutonsPanneau = new Dictionary<string, Button>();
    readonly List<Action> miseAJourVille = new List<Action>();
    readonly List<Action> miseAJourLois = new List<Action>();
    readonly List<Action> miseAJourBonus = new List<Action>();
    readonly List<Action> miseAJourDefis = new List<Action>();
    Text textePointsBonus;
    RectTransform listeJournal;
    string panneauOuvert;

    // Fiche du bâtiment sélectionné
    RectTransform fiche;
    Text ficheNom, ficheEtat;
    Image ficheLogo;
    RectTransform ficheReglages;
    Amenagement amenagementFiche;
    Button boutonAmeliorer;
    Text texteDemolir;
    Text texteDeplacer;
    readonly List<Action> miseAJourFiche = new List<Action>();

    // Écran de fin
    RectTransform ecranFin;
    Text finTitre, finScore, finRecord, finDetail;

    #region Panneaux latéraux

    void ConstruirePanneaux()
    {
        // Boutons d'ouverture, en bas à droite
        RectTransform barre = UiRuntime.CreerPanneau(racine, "BarrePanneaux", UiRuntime.Fond, 20);
        UiRuntime.Placer(barre, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 14), new Vector2(372, 104));
        string[] noms = { "Ville", "Lois", "Mandat", "Journal", "Aide" };
        string[] icones = { "Stats", "FileDocument", "Star", "List", "Info" };
        string[] aides =
        {
            "<b>Ville</b>\nPopulation par classe, ressources, bonheur et réglage des impôts.",
            "<b>Lois</b>\nOnze lois, chacune avec un effet et une contrepartie.",
            "<b>Mandat</b>\nLe bilan de chaque trimestre, les cartes de l'Union européenne et les décrets d'urgence.",
            "<b>Journal</b>\nLes derniers événements de la ville.",
            "<b>Aide</b>\nLa légende : ce que veut dire chaque pictogramme du bandeau, des cartes et des bulles.",
        };
        for (int i = 0; i < noms.Length; i++)
        {
            string nom = noms[i];
            Sprite sprite = Icone(icones[i]);
            bool pictogramme = true;
            RectTransform b = UiRuntime.CreerVide(barre, nom);
            UiRuntime.Placer(b, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8 + i * 72, 0), new Vector2(68, 92));
            Image fond = b.gameObject.AddComponent<Image>();
            fond.sprite = UiRuntime.Arrondi(14);
            fond.type = Image.Type.Sliced;
            Button bouton = b.gameObject.AddComponent<Button>();
            UiRuntime.Teinter(bouton, new Color(1, 1, 1, 0.001f));
            Image rond = UiRuntime.CreerIcone(b, "Rond", UiRuntime.Cercle, UiRuntime.FondLeger);
            UiRuntime.Placer(rond.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(54, 54));
            if (pictogramme)
            {
                Image picto = UiRuntime.CreerIcone(rond.transform, "Picto", sprite, UiRuntime.Clair);
                UiRuntime.Etirer(picto.rectTransform, 13, 13);
            }
            Text libelle = UiRuntime.CreerTexte(b, "Libelle", nom, 17, TextAnchor.MiddleCenter, UiRuntime.Clair);
            UiRuntime.Placer(libelle.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(72, 24));
            bouton.onClick.AddListener(() => BasculerPanneau(nom));
            Infobulle.Ajouter(bouton, aides[i]);
            boutonsPanneau[nom] = bouton;
            reperes["Bouton:" + nom] = b;
        }

        // Cadre commun
        cadrePanneau = UiRuntime.CreerPanneau(racine, "Panneau", UiRuntime.Fond, 20);
        cadrePanneau.anchorMin = new Vector2(1, 0);
        cadrePanneau.anchorMax = new Vector2(1, 1);
        cadrePanneau.pivot = new Vector2(1, 0.5f);
        cadrePanneau.offsetMin = new Vector2(-534, 132);
        cadrePanneau.offsetMax = new Vector2(-14, -142);
        titrePanneau = UiRuntime.CreerTexte(cadrePanneau, "Titre", "", 28, TextAnchor.MiddleLeft, UiRuntime.Clair);
        UiRuntime.Placer(titrePanneau.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -18), new Vector2(400, 44));
        Button fermer = UiRuntime.CreerBoutonIcone(cadrePanneau, "Fermer", Icone("Close"), () => FermerPanneaux(), UiRuntime.FondLeger, 11);
        UiRuntime.Placer(fermer.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(40, 40));
        cadrePanneau.gameObject.SetActive(false);
        reperes["Panneau"] = cadrePanneau;

        ConstruireVille(NouveauPanneau("Ville", "Ville"));
        ConstruireLois(NouveauPanneau("Lois", "Lois"));
        ConstruireMandat(NouveauPanneau("Mandat", "Mandat"));
        ConstruireDefis(NouveauPanneau("Defis", "Défis"));
        listeJournal = NouveauPanneau("Journal", "Journal");
        ConstruireAide(NouveauPanneau("Aide", "Légende"));
    }

    void LigneDAide(Transform liste, string icone, Color couleur, string texte)
    {
        RectTransform ligne = UiRuntime.CreerVide(liste, "Legende");
        Image rond = UiRuntime.CreerIcone(ligne, "Rond", UiRuntime.Cercle, UiRuntime.FondLeger);
        UiRuntime.Placer(rond.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(34, 34));
        Image picto = UiRuntime.CreerIcone(rond.transform, "Picto", Icone(icone), couleur);
        UiRuntime.Etirer(picto.rectTransform, 7, 7);
        Text t = UiRuntime.CreerTexte(ligne, "Texte", texte, 16, TextAnchor.MiddleLeft, UiRuntime.Clair);
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        UiRuntime.Etirer(t.rectTransform, 0, 0);
        t.rectTransform.offsetMin = new Vector2(46, 0);
        UiRuntime.Hauteur(ligne, texte.Length > 52 ? 44 : 36);
    }

    /// <summary>La légende du jeu : chaque pictogramme et ce qu'il veut dire, en une ligne.</summary>
    void ConstruireAide(RectTransform liste)
    {
        SousTitre(liste, "Le bandeau du haut");
        LigneDAide(liste, "Coin", UiRuntime.Or, "<b>Caisse</b>, et dessous ce que la ville gagne ou perd par mois.");
        LigneDAide(liste, "MultiPlayer", UiRuntime.Bleu, "<b>Habitants</b>, et dessous les places de logement.");
        LigneDAide(liste, "SmileyHappy", UiRuntime.Vert, "<b>Bonheur</b>. Sous " + Equilibrage.BonheurMinPourArriver + " % plus personne n'arrive ; sous " + Equilibrage.BonheurDepart + " % on s'en va.");
        LigneDAide(liste, "Culture", UiRuntime.Bleu, "<b>Culture</b> : écoles, cinémas, lieux de vie.");
        LigneDAide(liste, "Tourisme", UiRuntime.Orange, "<b>Attractivité</b> : parcs, monuments, hôtels.");
        LigneDAide(liste, "Water", UiRuntime.Bleu, "<b>Eau, électricité, nourriture</b> : consommé / produit. La barre se remplit avec l'usage ; rouge, il en manque.");
        LigneDAide(liste, "Hammer", UiRuntime.Gris, "<b>Emploi</b> : habitants sans travail, ou emplois offerts sur une carte.");
        SousTitre(liste, "La fiche d'un bâtiment à construire");
        LigneDAide(liste, "Coin", UiRuntime.Or, "<b>Prix</b>, puis l'emprise en cases et l'entretien par mois.");
        LigneDAide(liste, "Map", UiRuntime.Gris, "<b>Emprise</b> : le nombre de cases de côté.");
        LigneDAide(liste, "Wrench", UiRuntime.Gris, "<b>Entretien</b>, payé chaque mois.");
        LigneDAide(liste, "ResidenceOuvriere", UiRuntime.Gris, "<b>Classe ouvrière</b> : habitants logés, ou emplois derrière le marteau.");
        LigneDAide(liste, "Home", UiRuntime.Bleu, "<b>Classe moyenne</b>.");
        LigneDAide(liste, "ResidenceAise", UiRuntime.Or, "<b>Classe aisée</b>.");
        LigneDAide(liste, "Energy", UiRuntime.Orange, "<b>Électricité</b> (ou eau) : en vert ce qu'il produit, en rouge ce qu'il consomme.");
        LigneDAide(liste, "SmileyHappy", UiRuntime.Vert, "<b>Voisinage</b> : jusqu'où il valorise (sourire) ou gêne (grimace) les logements.");
        LigneDAide(liste, "Cloud", UiRuntime.Orange, "<b>Pollution</b> : pèse sur le bonheur et l'attractivité.");
        SousTitre(liste, "Les bulles sur la carte");
        LigneDAide(liste, "Chat", UiRuntime.Bleu, "<b>Demande d'un habitant</b> et son délai. Un clic l'ouvre et y mène.");
        LigneDAide(liste, "Chainlink", UiRuntime.Rouge, "<b>Sans route</b> : le bâtiment ne sert à rien tant qu'aucune route ne passe devant son entrée.");
        LigneDAide(liste, "Sandclock", UiRuntime.Orange, "<b>À l'arrêt</b> : son camion de livraison n'arrive pas.");
        SousTitre(liste, "Les cartes de construction");
        LigneDAide(liste, "SmileyHappy", UiRuntime.Vert, "<b>Valorise</b> les logements à ce nombre de cases (zone verte au sol).");
        LigneDAide(liste, "SmileyUnhappy", UiRuntime.Rouge, "<b>Gêne</b> les logements à ce nombre de cases (zone rouge au sol).");
        LigneDAide(liste, "ResidenceAise", UiRuntime.Or, "Logement de la <b>classe aisée</b>.");
        LigneDAide(liste, "Home", UiRuntime.Bleu, "Logement de la <b>classe moyenne</b>.");
        LigneDAide(liste, "ResidenceOuvriere", UiRuntime.Gris, "Logement de la <b>classe ouvrière</b>.");
        Note(liste, "Carte pâle : trop chère pour l'instant. Carte hachurée « verrouillé » : survolez-la pour savoir quand elle se débloque.");
        SousTitre(liste, "Sur la carte");
        Note(liste, "Cliquez un bâtiment : son rayon d'effet s'affiche au sol, les logements gênés en rouge, valorisés en vert. À la pose, ces logements sourient ou grimacent un instant.");
    }

    RectTransform NouveauPanneau(string nom, string titre)
    {
        RectTransform conteneur = UiRuntime.CreerVide(cadrePanneau, nom);
        UiRuntime.Etirer(conteneur, 0, 0);
        RectTransform liste = UiRuntime.CreerListe(conteneur, 24, 70, 24, 22, 8);
        conteneur.gameObject.SetActive(false);
        panneaux[nom] = conteneur.gameObject;
        titres[nom] = titre;
        return liste;
    }

    public void BasculerPanneau(string nom)
    {
        if (panneauOuvert == nom) FermerPanneaux();
        else OuvrirPanneau(nom);
    }

    public void OuvrirPanneau(string nom)
    {
        if (!panneaux.ContainsKey(nom)) return;
        // Un seul volet à la fois : le plateau de construction se referme, les encarts de droite s'effacent.
        FermerPlateau();
        prochainesPlaintes = 0f;
        foreach (KeyValuePair<string, GameObject> p in panneaux) p.Value.SetActive(p.Key == nom);
        panneauOuvert = nom;
        titrePanneau.text = titres[nom];
        cadrePanneau.gameObject.SetActive(true);
        RafraichirPanneau();
    }

    /// <summary>Ferme le panneau latéral et le plateau de construction. Renvoie vrai si quelque chose était ouvert.</summary>
    public bool FermerPanneaux()
    {
        bool ouvert = panneauOuvert != null || familleOuverte != null;
        panneauOuvert = null;
        prochainesPlaintes = 0f;
        cadrePanneau.gameObject.SetActive(false);
        FermerPlateau();
        return ouvert;
    }

    void RafraichirPanneau()
    {
        foreach (KeyValuePair<string, Button> paire in boutonsPanneau)
            UiRuntime.Teinter(paire.Value, paire.Key == panneauOuvert ? UiRuntime.Selection : new Color(1, 1, 1, 0.001f));
        if (panneauOuvert == null) return;
        List<Action> actions = panneauOuvert == "Ville" ? miseAJourVille : panneauOuvert == "Lois" ? miseAJourLois : panneauOuvert == "Mandat" ? miseAJourBonus : panneauOuvert == "Defis" ? miseAJourDefis : null;
        if (actions != null) foreach (Action a in actions) a();
        if (panneauOuvert == "Journal") EcrireLeJournal();
    }

    Text SousTitre(Transform liste, string texte)
    {
        Text t = UiRuntime.CreerTexte(liste, "Titre", texte, 21, TextAnchor.LowerLeft, UiRuntime.AccentClair);
        UiRuntime.Hauteur(t, 40);
        return t;
    }

    /// <summary>Ligne « libellé ..... valeur » ; renvoie le texte de la valeur.</summary>
    Text Ligne(Transform liste, string libelle, out RectTransform ligne)
    {
        ligne = UiRuntime.CreerPanneau(liste, libelle, UiRuntime.FondLeger, 10);
        UiRuntime.Hauteur(ligne, 38);
        ligne.GetComponent<Image>().raycastTarget = true;
        Text l = UiRuntime.CreerTexte(ligne, "Libelle", libelle, 18, TextAnchor.MiddleLeft, UiRuntime.Clair);
        UiRuntime.Etirer(l.rectTransform, 14, 0);
        Text v = UiRuntime.CreerTexte(ligne, "Valeur", "", 18, TextAnchor.MiddleRight, UiRuntime.Clair);
        UiRuntime.Etirer(v.rectTransform, 14, 0);
        return v;
    }

    Text Note(Transform liste, string texte)
    {
        Text t = UiRuntime.CreerTexte(liste, "Note", texte, 16, TextAnchor.UpperLeft, UiRuntime.Gris);
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static string Colore(string texte, Color c)
    {
        return "<color=" + UiRuntime.Hex(c) + ">" + texte + "</color>";
    }

    void ConstruireVille(RectTransform liste)
    {
        RectTransform l;
        SousTitre(liste, "Croissance");
        Text croissance = Ligne(liste, "Habitants ce mois", out l);
        Text arrivees = Ligne(liste, "Arrivées possibles par mois", out l);
        Text freins = Note(liste, "");

        SousTitre(liste, "Population");
        Text aises = Ligne(liste, "Classe aisée", out l);
        Text moyens = Ligne(liste, "Classe moyenne", out l);
        Text ouvriers = Ligne(liste, "Classe ouvrière", out l);
        Note(liste, "habitants / places de logement  ·  sans emploi dans cette classe");
        Text chomage = Ligne(liste, "Chômage, toutes classes", out l);

        SousTitre(liste, "Ressources (consommé / produit)");
        Text eau = Ligne(liste, "Eau", out l);
        Text energie = Ligne(liste, "Électricité", out l);
        Text nourriture = Ligne(liste, "Nourriture", out l);

        SousTitre(liste, "Impôts");
        Action aise = LigneImpot(liste, "Classe aisée", () => V.CoefImpotAisee, x => V.CoefImpotAisee = x, Equilibrage.SeuilImpotAisee, 0);
        Action moyen = LigneImpot(liste, "Classe moyenne", () => V.CoefImpotMoyenne, x => V.CoefImpotMoyenne = x, Equilibrage.SeuilImpotMoyenne, 1);
        Action ouvrier = LigneImpot(liste, "Classe ouvrière", () => V.CoefImpotOuvriere, x => V.CoefImpotOuvriere = x, Equilibrage.SeuilImpotOuvriere, 2);
        Action entreprise = LigneImpot(liste, "Entreprises", () => V.CoefImpotEntreprise, x => V.CoefImpotEntreprise = x, Equilibrage.SeuilImpotEntreprise, 3);
        Note(liste, "Au-delà du seuil (en orange), chaque point d'impôt coûte " + Equilibrage.BonheurPerduParPointImpot + " points de bonheur à la classe concernée ; pour les entreprises, il réduit les embauches. En dessous, le bonheur monte un peu.");

        SousTitre(liste, "Bonheur : d'où il vient");
        List<Text> facteurs = new List<Text>();
        foreach (Ville.FacteurBonheur f in V.DetailBonheur()) facteurs.Add(Ligne(liste, f.Nom, out l));
        Text bonheurAise = Ligne(liste, "Total classe aisée", out l);
        Text bonheurMoyen = Ligne(liste, "Total classe moyenne", out l);
        Text bonheurOuvrier = Ligne(liste, "Total classe ouvrière", out l);
        Text pollution = Ligne(liste, "Pollution de la ville", out l);

        SousTitre(liste, "Budget du mois");
        Text revenu = Ligne(liste, "Revenu mensuel", out l);
        Array postesDuBudget = Enum.GetValues(typeof(PosteBudget));
        Text[] postes = new Text[postesDuBudget.Length];
        foreach (PosteBudget p in postesDuBudget) postes[(int)p] = Ligne(liste, Ville.NomDuPoste(p), out l);
        Note(liste, "Voirie, propreté, police, administration : rien jusqu'à " + Texte.Nombre(Equilibrage.PopulationSansServicesMunicipaux) + " habitants, puis chaque habitant coûte d'autant plus cher que la ville est grande (jusqu'à " + Texte.Euros(Equilibrage.CoutServicesParHabitant) + " par mois à " + Texte.Nombre(Equilibrage.PopulationServicesComplets) + " habitants).");
        Text cagnotte = Ligne(liste, "Caisse qui dort", out l);
        Note(liste, "Au-delà de " + Texte.Euros(Equilibrage.CagnotteToleree) + " en caisse, l'argent ne rapporte plus de points au score et les habitants s'agacent d'être imposés pour rien : un point de bonheur perdu par tranche de " + Texte.Euros(Equilibrage.EurosParPointDeGrogne) + ", " + Texte.Nombre(Equilibrage.BonheurPerduCagnotteMax) + " au plus. Investissez ou baissez les impôts. Sans effet en bac à sable.");
        Text batiments = Ligne(liste, "Aménagements", out l);

        miseAJourVille.Add(() =>
        {
            Ville v = V;
            croissance.text = Colore(Texte.NombreSigne(v.VariationPopulation), v.VariationPopulation > 0 ? UiRuntime.Vert : v.VariationPopulation < 0 ? UiRuntime.Rouge : UiRuntime.Orange);
            string moyens_darriver = "route" + (v.GaresFerroviaires > 0 ? " + " + Mathf.Min(v.GaresFerroviaires, Equilibrage.GaresComptees) + (v.GaresFerroviaires > 1 ? " gares" : " gare") : "") + (v.AUnAeroport ? " + aéroport" : "");
            arrivees.text = Colore(v.ArriveesMaxParMois.ToString(), v.ArriveesRefusees > 0 ? UiRuntime.Orange : UiRuntime.Clair) + Colore("  (" + moyens_darriver + ")", UiRuntime.Gris);
            List<string> liste_freins = v.FreinsCroissance();
            freins.text = liste_freins.Count == 0
                ? Colore("Rien ne freine la croissance.", UiRuntime.Vert)
                : Colore("Ce qui la freine :", UiRuntime.Orange) + "\n- " + string.Join("\n- ", liste_freins.ToArray());
            List<Ville.FacteurBonheur> detail = v.DetailBonheur();
            for (int i = 0; i < facteurs.Count && i < detail.Count; i++)
            {
                Ville.FacteurBonheur f = detail[i];
                Color c = f.Points < -0.5f ? UiRuntime.Rouge : f.Max > 0 && f.Points < f.Max * 0.75f ? UiRuntime.Orange : UiRuntime.Vert;
                facteurs[i].text = Colore((f.Points < 0 ? "" : "+") + f.Points.ToString("0"), c) + (f.Max > 0 ? Colore("  sur " + f.Max.ToString("0"), UiRuntime.Gris) : "");
            }
            pollution.text = Colore(Texte.Nombre(v.Pollution) + " / 100", v.Pollution >= 40f ? UiRuntime.Rouge : v.Pollution >= 15f ? UiRuntime.Orange : UiRuntime.Vert);
            aises.text = Texte.Nombre(v.PopulationAisee) + " / " + Texte.Nombre(v.CapaciteLogementAisee) + "   ·   " + SansEmploi(v.PersonneChomageAisee, v.PopulationAisee);
            moyens.text = Texte.Nombre(v.PopulationMoyenne) + " / " + Texte.Nombre(v.CapaciteLogementMoyenne) + "   ·   " + SansEmploi(v.PersonneChomageMoyenne, v.PopulationMoyenne);
            ouvriers.text = Texte.Nombre(v.PopulationOuvriere) + " / " + Texte.Nombre(v.CapaciteLogementOuvriere) + "   ·   " + SansEmploi(v.PersonneChomageOuvriere, v.PopulationOuvriere);
            float taux = v.Population > 0 ? 100f * v.PersonneChomage / v.Population : 0f;
            chomage.text = Colore(Texte.Nombre(v.PersonneChomage) + "  (" + Texte.Pourcent(taux) + ")", taux > 15f ? UiRuntime.Orange : UiRuntime.Clair);
            eau.text = Colore(Texte.Nombre(v.EauConsomme) + " / " + Texte.Nombre(v.EauProduite), v.EauProduite < v.EauConsomme && !v.RessourcesGaranties ? UiRuntime.Rouge : UiRuntime.Vert);
            energie.text = Colore(Texte.Nombre(v.EnergieConsomme) + " / " + Texte.Nombre(v.EnergieProduite), v.EnergieProduite < v.EnergieConsomme && !v.RessourcesGaranties ? UiRuntime.Rouge : UiRuntime.Vert);
            nourriture.text = Colore(Texte.Nombre(v.NourritureConsomme) + " / " + Texte.Nombre(v.NourritureProduite), v.NourritureProduite < v.NourritureConsomme && !v.RessourcesGaranties ? UiRuntime.Rouge : UiRuntime.Vert);
            aise(); moyen(); ouvrier(); entreprise();
            bonheurAise.text = Texte.Pourcent(v.BonheurAisee);
            bonheurMoyen.text = Texte.Pourcent(v.BonheurMoyenne);
            bonheurOuvrier.text = Texte.Pourcent(v.BonheurOuvriere);
            revenu.text = Colore(Texte.EurosSigne(v.Revenu), v.Revenu >= 0 ? UiRuntime.Vert : UiRuntime.Rouge);
            foreach (PosteBudget p in postesDuBudget)
            {
                float montant = v.Budget(p);
                postes[(int)p].text = Mathf.Abs(montant) < 0.5f ? Colore("—", UiRuntime.Gris) : Colore(Texte.EurosSigne(montant), montant > 0f ? UiRuntime.Vert : UiRuntime.Orange);
            }
            float grogne = v.MalusDeCagnotte;
            cagnotte.text = grogne > 0f
                ? Colore(Texte.Euros(v.Argent - Equilibrage.CagnotteToleree) + " de trop : -" + grogne.ToString("0.#") + " bonheur", UiRuntime.Orange)
                : Colore("rien à signaler", UiRuntime.Gris);
            batiments.text = v.Amenagements.Count.ToString();
        });
    }

    static string SansEmploi(int chomeurs, int population)
    {
        if (population <= 0) return Colore("—", UiRuntime.Gris);
        float taux = 100f * chomeurs / population;
        return Colore(Texte.Nombre(chomeurs) + " sans emploi (" + Texte.Pourcent(taux) + ")", taux > 15f ? UiRuntime.Orange : UiRuntime.Gris);
    }

    /// <summary>
    /// Ligne d'impôt avec ses boutons - et +, et dessous ce que cet impôt rapporte ce mois-ci ;
    /// renvoie l'action qui met la ligne à jour.
    /// </summary>
    Action LigneImpot(Transform liste, string libelle, Func<float> lire, Action<float> ecrire, float seuil, int rang)
    {
        RectTransform ligne;
        Text valeur = Ligne(liste, libelle, out ligne);
        UiRuntime.Hauteur(ligne, 60);
        Text nom = ligne.Find("Libelle").GetComponent<Text>();
        nom.alignment = TextAnchor.UpperLeft;
        nom.rectTransform.offsetMax = new Vector2(-14, -7);
        valeur.alignment = TextAnchor.UpperRight;
        valeur.rectTransform.offsetMax = new Vector2(-104, -7);
        Text recette = UiRuntime.CreerTexte(ligne, "Recette", "", 16, TextAnchor.LowerLeft, UiRuntime.Gris);
        UiRuntime.Etirer(recette.rectTransform, 14, 0);
        recette.rectTransform.offsetMin = new Vector2(14, 7);
        // Le changement se voit tout de suite dans les comptes, sans attendre la fin du mois.
        Button moins = UiRuntime.CreerBouton(ligne, "Moins", "-", 22, () => { ecrire(lire() - 1f); V.RafraichirLesComptes(); RafraichirPanneau(); }, UiRuntime.Accent);
        UiRuntime.Placer(moins.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-52, 0), new Vector2(40, 34));
        Button plus = UiRuntime.CreerBouton(ligne, "Plus", "+", 22, () => { ecrire(lire() + 1f); V.RafraichirLesComptes(); RafraichirPanneau(); }, UiRuntime.Accent);
        UiRuntime.Placer(plus.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(40, 34));
        reperes["Impot:" + libelle] = ligne;
        return () =>
        {
            valeur.text = Colore(Texte.Pourcent(lire()), lire() > seuil ? UiRuntime.Orange : UiRuntime.Clair) + Colore("   seuil " + seuil + " %", UiRuntime.Gris);
            recette.text = "rapporte " + Colore("+" + Texte.Euros(V.RecettesDesImpots()[rang]), UiRuntime.Or) + " par mois";
        };
    }

    /// <summary>Bloc d'une liste : un titre, une description et un bouton d'action, dont la hauteur suit le texte.</summary>
    RectTransform Bloc(Transform liste, string titre, string description, out Text texteTitre, out Text texteDescription, out Button bouton)
    {
        RectTransform bloc = UiRuntime.CreerPanneau(liste, titre, UiRuntime.FondLeger, 12);
        VerticalLayoutGroup pile = bloc.gameObject.AddComponent<VerticalLayoutGroup>();
        pile.padding = new RectOffset(18, 18, 14, 16);
        pile.spacing = 6;
        pile.childControlHeight = true;
        pile.childControlWidth = true;
        pile.childForceExpandHeight = false;
        pile.childForceExpandWidth = true;
        texteTitre = UiRuntime.CreerTexte(bloc, "Titre", titre, 20, TextAnchor.MiddleLeft, UiRuntime.Clair);
        texteDescription = UiRuntime.CreerTexte(bloc, "Description", description, 16, TextAnchor.UpperLeft, UiRuntime.Gris);
        bouton = UiRuntime.CreerBouton(bloc, "Action", "", 17, null);
        UiRuntime.Hauteur(bouton, 36);
        return bloc;
    }

    void ConstruireLois(RectTransform liste)
    {
        Note(liste, "Une loi se paie à l'adoption, puis chaque mois. L'abroger coûte la moitié de son prix.");
        foreach (Legislation modele in V.LoisExistantes)
        {
            string nom = modele.Nom;
            Text titre, description;
            Button bouton;
            Bloc(liste, nom, modele.Resume(), out titre, out description, out bouton);
            Text libelle = bouton.GetComponentInChildren<Text>();
            bouton.onClick.AddListener(() =>
            {
                Legislation loi = V.TrouverLoi(nom);
                if (loi == null) return;
                if (loi.Active)
                {
                    if (!V.DesactiverLegislation(nom)) Annoncer("Pas assez d'argent pour abroger « " + nom + " » (" + Texte.Euros(loi.PrixAnnulation) + ").");
                }
                else if (!V.ActiverLegislation(nom)) Annoncer("Pas assez d'argent pour adopter « " + nom + " » (" + Texte.Euros(loi.PrixLoi) + ").");
                RafraichirPanneau();
            });
            miseAJourLois.Add(() =>
            {
                Legislation loi = V.TrouverLoi(nom);
                if (loi == null) return;
                titre.text = loi.Active ? nom + Colore("   en vigueur", UiRuntime.Vert) : nom;
                libelle.text = loi.Active ? "Abroger  ·  " + Texte.Euros(loi.PrixAnnulation) : "Adopter  ·  " + Texte.Euros(loi.PrixLoi);
                UiRuntime.Teinter(bouton, loi.Active ? UiRuntime.FondSurvol : UiRuntime.Accent);
                bouton.interactable = V.Argent >= (loi.Active ? loi.PrixAnnulation : loi.PrixLoi);
            });
        }
    }

    /// <summary>
    /// Le mandat en quatre trimestres : le tampon du dernier bilan, les cartes de l'UE (trois proposées, une retenue)
    /// et les décrets d'urgence. Dans le bac à sable, sans trimestres, on retrouve les anciens bonus.
    /// </summary>
    void ConstruireMandat(RectTransform liste)
    {
        if (V.DureeDuTrimestre <= 0)
        {
            ConstruireBonus(liste);
            return;
        }
        Text etat = SousTitre(liste, "");
        Text detail = Note(liste, "");
        miseAJourBonus.Add(() =>
        {
            Ville v = V;
            BilanDeTrimestre b = v.DernierBilan;
            etat.text = "Trimestre " + v.Trimestre + " sur 4" + (b == null ? "" : "   ·   " + (b.Tampon == TamponDeTrimestre.Florissant
                ? Colore("MANDAT FLORISSANT", UiRuntime.Vert) : Colore("MANDAT SOUS TENSION", UiRuntime.Rouge)));
            string suite = v.MoisAvantLeBilan > 0 ? "Prochain bilan dans " + v.MoisAvantLeBilan + " mois." : "Dernier trimestre : c'est la fin du mandat qui jugera.";
            if (b == null)
                detail.text = "À la fin de chacun des trois premiers trimestres, un bilan tamponne la ville. Florissant (bonheur d'au moins " + Equilibrage.BonheurFlorissant
                    + " %, comptes dans le vert, population en hausse) : les arrivées augmentent de " + Mathf.RoundToInt((Equilibrage.ImmigrationFlorissante - 1f) * 100f)
                    + " % pendant un trimestre. Sous tension : un décret d'urgence devient disponible. " + suite;
            else if (b.Tampon == TamponDeTrimestre.Florissant)
                detail.text = "Bilan du trimestre " + b.Numero + " : la ville fait envie." + (v.MoisFlorissants > 0 ? " Arrivées d'habitants +" + Mathf.RoundToInt((Equilibrage.ImmigrationFlorissante - 1f) * 100f) + " % encore " + v.MoisFlorissants + " mois." : "") + " " + suite;
            else
                detail.text = "Bilan du trimestre " + b.Numero + " : " + string.Join(", ", b.Reproches.ToArray()) + ". " + suite;
        });

        SousTitre(liste, "Cartes de l'Union européenne");
        Text noteCartes = Note(liste, "");
        miseAJourBonus.Add(() =>
        {
            Ville v = V;
            string enVigueur = v.CarteActive != null
                ? "En vigueur : " + Colore("<b>" + v.CarteActive.Nom + "</b>", UiRuntime.Vert) + ", encore " + v.MoisDeCarteRestants + " mois. " + v.CarteActive.Effet
                : "Aucune carte en vigueur.";
            noteCartes.text = enVigueur + "\n" + (v.CartesProposees.Count > 0
                ? "Trois cartes sont proposées, choisies d'après l'état de la ville : <b>une seule</b> peut être retenue, pour " + v.DureeDuTrimestre + " mois" + (v.CarteActive != null ? " (elle remplace la carte en vigueur)" : "") + ". L'offre tient jusqu'au prochain bilan."
                : v.MoisAvantLeBilan > 0 ? "Prochain tirage avec le bilan, dans " + v.MoisAvantLeBilan + " mois." : "Plus de tirage d'ici la fin du mandat.");
        });
        for (int k = 0; k < 3; k++)
        {
            int index = k;
            Text titre, description;
            Button bouton;
            RectTransform bloc = Bloc(liste, "Carte" + k, "", out titre, out description, out bouton);
            Text libelle = bouton.GetComponentInChildren<Text>();
            libelle.text = "Retenir cette carte";
            bouton.onClick.AddListener(() =>
            {
                if (index < V.CartesProposees.Count) V.RetenirLaCarte(V.CartesProposees[index].Type);
                RafraichirPanneau();
            });
            miseAJourBonus.Add(() =>
            {
                bool proposee = index < V.CartesProposees.Count;
                bloc.gameObject.SetActive(proposee);
                if (!proposee) return;
                ProjectRoquesAndBuiBui.Carte c = V.CartesProposees[index];
                titre.text = c.Nom;
                description.text = c.Effet + (c.Pourquoi != null ? "\n" + Colore("Proposée parce que : " + c.Pourquoi + ".", UiRuntime.Orange) : "");
            });
        }

        SousTitre(liste, "Décrets d'urgence");
        Text noteDecrets = Note(liste, "");
        miseAJourBonus.Add(() =>
        {
            Ville v = V;
            noteDecrets.text = v.DecretDisponible ? Colore("Mandat sous tension : un décret, au choix, peut être pris d'ici le prochain bilan.", UiRuntime.Orange)
                : v.DecretPris != null ? "Le décret de ce trimestre est pris."
                : "Réservés aux trimestres « sous tension » : un seul décret, une seule fois par trimestre."
                + (v.DetteDUrgence > 0f ? "" : "");
            if (v.DetteDUrgence > 0f) noteDecrets.text += " Emprunt d'urgence : reste " + Texte.Euros(v.DetteDUrgence) + " à rembourser.";
        });
        foreach (Decret modele in Ville.Decrets)
        {
            TypeDecret type = modele.Type;
            Text titre, description;
            Button bouton;
            Bloc(liste, modele.Nom, modele.Effet + "\n" + Colore("En échange : " + modele.Contrepartie, UiRuntime.Gris), out titre, out description, out bouton);
            Text libelle = bouton.GetComponentInChildren<Text>();
            bouton.onClick.AddListener(() =>
            {
                V.Decreter(type);
                RafraichirPanneau();
            });
            miseAJourBonus.Add(() =>
            {
                bool pris = V.DecretPris != null && V.DecretPris.Value == type;
                libelle.text = pris ? "Décret pris" : "Décréter";
                bouton.interactable = V.DecretDisponible;
            });
        }
    }

    void ConstruireBonus(RectTransform liste)
    {
        textePointsBonus = SousTitre(liste, "");
        Note(liste, "Chaque bonus dure " + Equilibrage.DureeBonusTours + " mois et ne sert qu'une fois.");
        foreach (Bonus modele in V.BonusExistant)
        {
            string nom = modele.Nom;
            Text titre, description;
            Button bouton;
            Bloc(liste, nom, modele.Description, out titre, out description, out bouton);
            Text libelle = bouton.GetComponentInChildren<Text>();
            bouton.onClick.AddListener(() =>
            {
                if (!V.ActiverBonus(nom)) Annoncer("Impossible d'activer « " + nom + " » : pas assez de points de bonus.");
                RafraichirPanneau();
            });
            miseAJourBonus.Add(() =>
            {
                Bonus b = V.TrouverBonus(nom);
                if (b == null) return;
                bool epuise = !b.Active && b.DureeBonus <= 0;
                titre.text = b.Active ? nom + Colore("   actif, encore " + b.DureeBonus + " mois", UiRuntime.Vert) : nom;
                libelle.text = b.Active ? "En cours" : epuise ? "Déjà utilisé" : "Activer  ·  " + b.CoutBonus + " point" + (b.CoutBonus > 1 ? "s" : "");
                bouton.interactable = !b.Active && !epuise && V.QuotaPointBonus >= b.CoutBonus;
            });
        }
        miseAJourBonus.Add(() => textePointsBonus.text = "Points de bonus : " + V.QuotaPointBonus);
    }

    void ConstruireDefis(RectTransform liste)
    {
        if (V.PrixDuJury.Count > 0)
        {
            Note(liste, "<b>Prix du Jury d'urbanisme</b> : trois prix jugés à la fin du mandat, sur la ville telle qu'elle sera ce jour-là. Deux sont connus, le troisième reste secret jusqu'au bilan.");
            for (int i = 0; i < V.PrixDuJury.Count; i++)
            {
                int index = i;
                RectTransform bloc = UiRuntime.CreerPanneau(liste, "Prix" + i, UiRuntime.FondLeger, 12);
                UiRuntime.Hauteur(bloc, 84);
                Image tampon = UiRuntime.CreerIcone(bloc, "Tampon", Icone("Trophy"), UiRuntime.Or);
                UiRuntime.Placer(tampon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(30, 30));
                Text texte = UiRuntime.CreerTexte(bloc, "Texte", "", 19, TextAnchor.MiddleLeft, UiRuntime.Clair);
                UiRuntime.Etirer(texte.rectTransform, 56, 4);
                texte.rectTransform.offsetMax = new Vector2(-12, -4);
                miseAJourDefis.Add(() =>
                {
                    if (index >= V.PrixDuJury.Count) return;
                    Prix prix = V.PrixDuJury[index];
                    if (prix.Secret && !V.MandatClos)
                    {
                        tampon.color = new Color(0, 0, 0, 0.15f);
                        texte.text = "<b>Prix secret</b>\n<size=16>" + Colore("Révélé à la fin du mandat. De 350 à 500 points.", UiRuntime.Gris) + "</size>";
                        return;
                    }
                    string mesure;
                    bool merite = V.Merite(prix, out mesure);
                    tampon.color = merite ? UiRuntime.Or : new Color(0, 0, 0, 0.15f);
                    texte.text = "<b>" + prix.Nom + "</b>  " + Colore("+" + prix.Points, UiRuntime.Or) + "\n<size=16>" + Colore(prix.Critere, UiRuntime.Gris)
                        + "\n" + Colore("Aujourd'hui : " + mesure, merite ? UiRuntime.Vert : UiRuntime.Orange) + "</size>";
                });
            }
        }
        Note(liste, "Chaque défi remporté rapporte " + Texte.Nombre(Equilibrage.PointsParDefi) + " points. Un défi gagné le reste, même si la ville recule ensuite.");
        for (int i = 0; i < V.Defis.Count; i++)
        {
            int index = i;
            RectTransform bloc = UiRuntime.CreerPanneau(liste, "Defi" + i, UiRuntime.FondLeger, 12);
            UiRuntime.Hauteur(bloc, 66);
            Image coche = UiRuntime.CreerIcone(bloc, "Coche", Icone("Confirm"), UiRuntime.Vert);
            UiRuntime.Placer(coche.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(30, 30));
            Text texte = UiRuntime.CreerTexte(bloc, "Texte", "", 19, TextAnchor.MiddleLeft, UiRuntime.Clair);
            UiRuntime.Etirer(texte.rectTransform, 56, 4);
            texte.rectTransform.offsetMax = new Vector2(-12, -4);
            miseAJourDefis.Add(() =>
            {
                if (index >= V.Defis.Count) return;
                Defi d = V.Defis[index];
                coche.color = d.Remporte ? UiRuntime.Vert : new Color(0, 0, 0, 0.15f);
                texte.text = (d.Remporte ? Colore("<b>" + d.Nom + "</b>", UiRuntime.Vert) : "<b>" + d.Nom + "</b>") + "\n<size=16>" + Colore(d.Description, UiRuntime.Gris) + "</size>";
            });
        }
    }

    struct Nouvelle
    {
        public int mois;
        public string texte;
    }

    readonly List<Nouvelle> journal = new List<Nouvelle>();
    bool journalAJour;

    /// <summary>Le journal ne garde que les nouvelles de la ville, rangées par mois, les plus récentes en haut.</summary>
    void AjouterAuJournal(string message)
    {
        int mois = V.NumeroTour + 1;
        // Une même nouvelle répétée dans le mois n'est notée qu'une fois.
        for (int i = journal.Count - 1; i >= 0 && journal[i].mois == mois; i--)
            if (journal[i].texte == message) return;
        journal.Add(new Nouvelle { mois = mois, texte = message });
        if (journal.Count > 120) journal.RemoveAt(0);
        journalAJour = false;
    }

    void EcrireLeJournal()
    {
        if (journalAJour || listeJournal == null) return;
        journalAJour = true;
        for (int i = listeJournal.childCount - 1; i >= 0; i--) Destroy(listeJournal.GetChild(i).gameObject);
        if (journal.Count == 0)
        {
            Note(listeJournal, "Rien à signaler pour l'instant. Les événements de la ville s'inscriront ici, mois par mois.");
            return;
        }
        int k = journal.Count - 1;
        while (k >= 0)
        {
            int mois = journal[k].mois;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int debut = k;
            while (debut >= 0 && journal[debut].mois == mois) debut--;
            for (int i = debut + 1; i <= k; i++)
            {
                if (sb.Length > 0) sb.Append("\n");
                string t = journal[i].texte;
                // Le premier mot avant le tiret ou les deux-points sert de titre : on le met en gras.
                int coupe = t.IndexOf(" — ");
                if (coupe < 0 || coupe > 40) coupe = t.IndexOf(" : ");
                if (coupe > 0 && coupe <= 40) t = "<b>" + t.Substring(0, coupe) + "</b>" + t.Substring(coupe);
                sb.Append("·  ").Append(t);
            }
            SousTitre(listeJournal, "Mois " + mois);
            Text bloc = UiRuntime.CreerTexte(listeJournal, "Nouvelles", sb.ToString(), 17, TextAnchor.UpperLeft, UiRuntime.Clair);
            bloc.lineSpacing = 1.15f;
            bloc.verticalOverflow = VerticalWrapMode.Overflow;
            k = debut;
        }
    }

    #endregion

    #region Fiche du bâtiment sélectionné

    void ConstruireFiche()
    {
        fiche = UiRuntime.CreerPanneau(racine, "Fiche", UiRuntime.Fond, 20);
        UiRuntime.Placer(fiche, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(430, 300));
        VerticalLayoutGroup pile = fiche.gameObject.AddComponent<VerticalLayoutGroup>();
        pile.padding = new RectOffset(24, 24, 20, 22);
        pile.spacing = 8;
        pile.childControlHeight = true;
        pile.childControlWidth = true;
        pile.childForceExpandHeight = false;
        fiche.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform entete = UiRuntime.CreerVide(fiche, "Entete");
        UiRuntime.Hauteur(entete, 44);
        Image rondFiche = UiRuntime.CreerIcone(entete, "Logo", UiRuntime.Cercle, UiRuntime.FondLeger);
        UiRuntime.Placer(rondFiche.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(42, 42));
        ficheLogo = UiRuntime.CreerIcone(rondFiche.transform, "Picto", null, UiRuntime.Clair);
        UiRuntime.Etirer(ficheLogo.rectTransform, 9, 9);
        ficheNom = UiRuntime.CreerTexte(entete, "Nom", "", 24, TextAnchor.MiddleLeft, UiRuntime.Clair);
        UiRuntime.Etirer(ficheNom.rectTransform, 0, 0);
        ficheNom.rectTransform.offsetMin = new Vector2(52, 0);
        ficheNom.rectTransform.offsetMax = new Vector2(-44, 0);
        ficheNom.resizeTextForBestFit = true;
        ficheNom.resizeTextMaxSize = 24;
        ficheNom.resizeTextMinSize = 14;
        Button fermer = UiRuntime.CreerBoutonIcone(entete, "Fermer", Icone("Close"), () => souris.Deselectionner(), UiRuntime.FondLeger, 10);
        UiRuntime.Placer(fermer.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(36, 36));

        ficheEtat = UiRuntime.CreerTexte(fiche, "Etat", "", 18, TextAnchor.UpperLeft, UiRuntime.Clair);
        ficheEtat.lineSpacing = 1.1f;

        ficheReglages = UiRuntime.CreerVide(fiche, "Reglages");
        VerticalLayoutGroup reglages = ficheReglages.gameObject.AddComponent<VerticalLayoutGroup>();
        reglages.spacing = 6;
        reglages.childControlHeight = true;
        reglages.childControlWidth = true;
        reglages.childForceExpandHeight = false;

        boutonAmeliorer = UiRuntime.CreerBouton(fiche, "Ameliorer", "", 15, () => souris.AmeliorerSelection());
        UiRuntime.Hauteur(boutonAmeliorer, 36);
        Infobulle.Ajouter(boutonAmeliorer, () => amenagementFiche != null ? (V.RaisonDuRefusDAmelioration(amenagementFiche) ?? "Remplace le bâtiment par sa version supérieure, au même endroit. Les habitants restent.") : "");

        Button tourner = UiRuntime.CreerBouton(fiche, "Tourner", "Tourner d'un quart de tour", 15, () => souris.TournerSelection());
        UiRuntime.Hauteur(tourner, 32);
        Infobulle.Ajouter(tourner, () => "Fait pivoter le bâtiment sur place : son entrée change de côté (touche " + Touches.Nom(FindObjectOfType<Manager>().Settings.shortcutKeyRotate) + "). Les cases marquées au sol sont celles où la route doit passer.");
        Button deplacer = UiRuntime.CreerBouton(fiche, "Deplacer", "Déplacer", 15, () => souris.DeplacerSelection());
        texteDeplacer = deplacer.GetComponentInChildren<Text>();
        UiRuntime.Hauteur(deplacer, 32);
        Infobulle.Ajouter(deplacer, "Saisit le bâtiment pour le reposer ailleurs, pour " + Mathf.Round(Equilibrage.PartPrixDeplacement * 100f) + " % de son prix. Habitants, employés, stock et réglages le suivent : personne ne déménage, rien ne s'arrête. Il doit rester relié à une route.");
        Button demolir = UiRuntime.CreerBouton(fiche, "Demolir", "Démolir", 18, () => souris.DemolirSelection(), new Color(0.86f, 0.62f, 0.56f));
        texteDemolir = demolir.GetComponentInChildren<Text>();
        UiRuntime.Hauteur(demolir, 36);
        fiche.gameObject.SetActive(false);
        reperes["Fiche"] = fiche;
    }

    /// <summary>Affiche la fiche d'un bâtiment posé sur la carte.</summary>
    public void MontrerFiche(Amenagement a)
    {
        if (a == null) { CacherFiche(); return; }
        if (a == amenagementFiche && fiche.gameObject.activeSelf) return;
        amenagementFiche = a;
        ficheNom.text = a.NomAffiche;
        ficheLogo.sprite = Icone(Fiche.Pictogramme(a));
        ficheLogo.color = Fiche.Teinte(a);
        ficheLogo.enabled = ficheLogo.sprite != null;

        for (int i = ficheReglages.childCount - 1; i >= 0; i--) Destroy(ficheReglages.GetChild(i).gameObject);
        miseAJourFiche.Clear();
        List<Fiche.Reglage> reglages = Fiche.Reglages(a);
        foreach (Fiche.Reglage r in reglages) CreerReglage(r);
        if (reglages.Count > 0)
        {
            Button tous = UiRuntime.CreerBouton(ficheReglages, "Tous", "Appliquer à tous les « " + a.NomAffiche + " »", 15, () => AppliquerATous(a), UiRuntime.FondSurvol);
            UiRuntime.Hauteur(tous, 32);
        }
        ficheReglages.gameObject.SetActive(reglages.Count > 0);
        fiche.gameObject.SetActive(true);
        RafraichirFiche();
    }

    public void CacherFiche()
    {
        amenagementFiche = null;
        fiche.gameObject.SetActive(false);
    }

    void CreerReglage(Fiche.Reglage r)
    {
        RectTransform ligne = UiRuntime.CreerVide(ficheReglages, r.Libelle);
        UiRuntime.Hauteur(ligne, 54);
        Text libelle = UiRuntime.CreerTexte(ligne, "Libelle", "", 16, TextAnchor.UpperLeft, UiRuntime.Gris);
        UiRuntime.Etirer(libelle.rectTransform, 0, 0);

        // Curseur : une piste, une partie pleine, une poignée ronde.
        RectTransform piste = UiRuntime.CreerPanneau(ligne, "Curseur", new Color(0, 0, 0, 0.18f), 4);
        piste.anchorMin = new Vector2(0, 0);
        piste.anchorMax = new Vector2(1, 0);
        piste.pivot = new Vector2(0.5f, 0);
        piste.offsetMin = new Vector2(10, 10);
        piste.offsetMax = new Vector2(-10, 18);
        RectTransform zonePleine = UiRuntime.CreerVide(piste, "ZonePleine");
        UiRuntime.Etirer(zonePleine, 0, 0);
        RectTransform plein = UiRuntime.CreerPanneau(zonePleine, "Plein", UiRuntime.Accent, 4);
        plein.offsetMin = plein.offsetMax = Vector2.zero;
        RectTransform zonePoignee = UiRuntime.CreerVide(piste, "ZonePoignee");
        UiRuntime.Etirer(zonePoignee, 0, 0);
        RectTransform poignee = UiRuntime.CreerVide(zonePoignee, "Poignee");
        poignee.sizeDelta = new Vector2(22, 0);
        poignee.offsetMin = new Vector2(-11, -8);
        poignee.offsetMax = new Vector2(11, 8);
        Image rond = poignee.gameObject.AddComponent<Image>();
        rond.sprite = UiRuntime.Cercle;
        rond.color = UiRuntime.Clair;

        Slider curseur = piste.gameObject.AddComponent<Slider>();
        curseur.fillRect = plein;
        curseur.handleRect = poignee;
        curseur.targetGraphic = rond;
        curseur.direction = Slider.Direction.LeftToRight;
        curseur.minValue = r.Min;
        curseur.maxValue = Mathf.Max(r.Min, r.Max);
        curseur.wholeNumbers = r.Entier;
        curseur.SetValueWithoutNotify(r.Lire());
        curseur.onValueChanged.AddListener(v => r.Ecrire(v));

        miseAJourFiche.Add(() =>
        {
            float v = r.Lire();
            libelle.text = r.Libelle + " : " + Colore(r.Entier ? Texte.Nombre(v) : v.ToString("0.0"), UiRuntime.Clair) + Colore("   (" + Texte.Nombre(r.Min) + " à " + Texte.Nombre(r.Max) + ")", UiRuntime.Gris);
        });
    }

    /// <summary>Recopie les réglages du bâtiment affiché sur tous les bâtiments du même nom.</summary>
    void AppliquerATous(Amenagement source)
    {
        List<Fiche.Reglage> modele = Fiche.Reglages(source);
        int n = 0;
        foreach (Amenagement a in V.Amenagements)
        {
            if (a == source || a.Nom != source.Nom) continue;
            List<Fiche.Reglage> cible = Fiche.Reglages(a);
            for (int i = 0; i < cible.Count && i < modele.Count; i++) cible[i].Ecrire(modele[i].Lire());
            n++;
        }
        Annoncer("Réglages appliqués à " + n + " autre" + (n > 1 ? "s" : "") + " « " + source.NomAffiche + " ».");
    }

    void RafraichirFiche()
    {
        if (amenagementFiche == null || !fiche.gameObject.activeSelf) return;
        if (!V.Amenagements.Contains(amenagementFiche)) { CacherFiche(); return; }
        ficheEtat.text = Fiche.Etat(amenagementFiche);
        texteDemolir.text = "Démolir  ·  +" + Texte.Euros(V.ValeurDeReprise(amenagementFiche));
        texteDeplacer.text = "Déplacer  ·  −" + Texte.Euros(V.CoutDeDeplacement(amenagementFiche));
        Amenagement suivant = V.AmeliorationPossible(amenagementFiche);
        // L'amélioration sur place est retirée du jeu.
        suivant = null;
        boutonAmeliorer.gameObject.SetActive(false);
        if (suivant != null)
        {
            boutonAmeliorer.GetComponentInChildren<Text>().text = "Améliorer : " + suivant.NomAffiche + " · " + Texte.Euros(V.CoutAmelioration(amenagementFiche));
            boutonAmeliorer.interactable = V.RaisonDuRefusDAmelioration(amenagementFiche) == null;
        }
        foreach (Action a in miseAJourFiche) a();
        // La fiche s'écarte quand le plateau de construction passe par-dessus.
        fiche.anchoredPosition = new Vector2(14, familleOuverte != null ? 334 : 14);
    }

    #endregion

    #region Fin de partie

    Text finChapeau, finBreves, finPortrait, finFluidite, finLegende, finGraine;
    readonly Text[] finPrix = new Text[3];
    readonly RectTransform[] finTampons = new RectTransform[3];
    readonly RawImage[] finCourbes = new RawImage[3];
    readonly Text[] finTitresCourbes = new Text[3];
    RectTransform finExemplaire;
    Button finRejouer;

    static Text Encre(Transform parent, string nom, int taille, TextAnchor ancre, Color couleur, Vector2 position, Vector2 dimensions)
    {
        Text t = UiRuntime.CreerTexte(parent, nom, "", taille, ancre, couleur);
        UiRuntime.Placer(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), position, dimensions);
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    static void Filet(Transform parent, float x, float y, float largeur, float epaisseur)
    {
        RectTransform trait = UiRuntime.CreerPanneau(parent, "Filet", new Color(0.17f, 0.16f, 0.19f, 0.75f), 0);
        UiRuntime.Placer(trait, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(largeur, epaisseur));
    }

    /// <summary>La première page de la gazette : titre, manchette, brèves et portrait à gauche ; jury, score et courbes à droite.</summary>
    void ConstruireFin()
    {
        ecranFin = UiRuntime.CreerPanneau(racine, "Fin", new Color(0.12f, 0.10f, 0.08f, 0.70f), 0);
        UiRuntime.Etirer(ecranFin, 0, 0);
        RectTransform boite = UiRuntime.CreerPanneau(ecranFin, "Boite", UiRuntime.FondLeger, 14);
        UiRuntime.Placer(boite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1240, 810));

        Text journal = Encre(boite, "Journal", 44, TextAnchor.MiddleCenter, UiRuntime.Clair, new Vector2(30, -14), new Vector2(1180, 56));
        journal.text = "LA  GAZETTE  DU  MANDAT";
        Filet(boite, 30, -72, 1180, 3);
        finTitre = Encre(boite, "Date", 18, TextAnchor.MiddleLeft, UiRuntime.Gris, new Vector2(34, -78), new Vector2(700, 26));
        finGraine = Encre(boite, "Graine", 18, TextAnchor.MiddleRight, UiRuntime.Gris, new Vector2(710, -78), new Vector2(496, 26));
        Filet(boite, 30, -106, 1180, 1);

        // Colonne de gauche : la manchette et les articles.
        finDetail = Encre(boite, "Manchette", 36, TextAnchor.MiddleLeft, UiRuntime.Clair, new Vector2(34, -112), new Vector2(640, 84));
        finDetail.lineSpacing = 0.95f;
        finChapeau = Encre(boite, "Chapeau", 19, TextAnchor.UpperLeft, UiRuntime.Bleu, new Vector2(34, -204), new Vector2(640, 76));
        finChapeau.font = UiRuntime.PoliceManuscrite;
        finChapeau.gameObject.SetActive(false);
        // Les quatre chiffres du mandat, lisibles de loin : un pictogramme, une valeur, un mot.
        string[] iconesCles = { "MultiPlayer", "SmileyHappy", "Coin", "Trophy" };
        string[] motsCles = { "habitants", "de bonheur", "en caisse", "défis" };
        Color[] encresCles = { UiRuntime.Bleu, UiRuntime.Vert, UiRuntime.Or, UiRuntime.Orange };
        for (int k = 0; k < 4; k++)
        {
            RectTransform tuile = UiRuntime.CreerPanneau(boite, "Chiffre" + k, UiRuntime.Fond, 10);
            UiRuntime.Placer(tuile, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34 + k * 162, -202), new Vector2(154, 76));
            Image picto = UiRuntime.CreerIcone(tuile, "Icone", Icone(iconesCles[k]), encresCles[k]);
            UiRuntime.Placer(picto.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(34, 34));
            finChiffres[k] = UiRuntime.CreerTexte(tuile, "Valeur", "", 28, TextAnchor.MiddleLeft, UiRuntime.Clair);
            UiRuntime.Placer(finChiffres[k].rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(52, -8), new Vector2(98, 36));
            finChiffres[k].resizeTextForBestFit = true;
            finChiffres[k].resizeTextMinSize = 16;
            finChiffres[k].resizeTextMaxSize = 28;
            Text mot = UiRuntime.CreerTexte(tuile, "Mot", motsCles[k], 15, TextAnchor.MiddleLeft, UiRuntime.Gris);
            UiRuntime.Placer(mot.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(52, 8), new Vector2(98, 22));
        }
        Filet(boite, 34, -288, 640, 1);
        finBreves = Encre(boite, "Breves", 17, TextAnchor.UpperLeft, UiRuntime.Clair, new Vector2(34, -298), new Vector2(640, 278));
        finBreves.lineSpacing = 1.08f;
        Filet(boite, 34, -580, 640, 1);
        finPortrait = Encre(boite, "Portrait", 16, TextAnchor.UpperLeft, UiRuntime.Clair, new Vector2(34, -588), new Vector2(640, 102));
        finPortrait.lineSpacing = 1.05f;
        finFluidite = Encre(boite, "Fluidite", 17, TextAnchor.MiddleLeft, UiRuntime.Gris, new Vector2(34, -694), new Vector2(640, 30));
        finExemplaire = UiRuntime.CreerPanneau(boite, "Exemplaire", new Color(0, 0, 0, 0), 0);
        UiRuntime.Placer(finExemplaire, new Vector2(0, 1), new Vector2(0, 1), new Vector2(456, -688), new Vector2(204, 40));
        finExemplaire.localRotation = Quaternion.Euler(0, 0, -4f);
        Outline cadreExemplaire = finExemplaire.gameObject.AddComponent<Outline>();
        cadreExemplaire.effectColor = UiRuntime.Vert;
        Text exemplaire = UiRuntime.CreerTexte(finExemplaire, "Texte", "CIRCULATION EXEMPLAIRE", 15, TextAnchor.MiddleCenter, UiRuntime.Vert);
        UiRuntime.Etirer(exemplaire.rectTransform, 2, 2);
        RectTransform bordExemplaire = UiRuntime.CreerPanneau(finExemplaire, "Bord", new Color(0, 0, 0, 0), 0);
        UiRuntime.Etirer(bordExemplaire, 0, 0);
        foreach (Vector4 cote in new[] { new Vector4(0, 0, 204, 2), new Vector4(0, -38, 204, 2), new Vector4(0, 0, 2, 40), new Vector4(202, 0, 2, 40) })
        {
            RectTransform trait = UiRuntime.CreerPanneau(finExemplaire, "Trait", UiRuntime.Vert, 0);
            UiRuntime.Placer(trait, new Vector2(0, 1), new Vector2(0, 1), new Vector2(cote.x, cote.y), new Vector2(cote.z, cote.w));
        }

        // Colonne de droite : le jury, le score, les courbes.
        Filet(boite, 692, -116, 1, 606);
        Text titreJury = Encre(boite, "TitreJury", 20, TextAnchor.MiddleLeft, UiRuntime.Gris, new Vector2(710, -114), new Vector2(500, 28));
        titreJury.text = "PRIX DU JURY D'URBANISME";
        for (int k = 0; k < 3; k++)
        {
            finTampons[k] = UiRuntime.CreerPanneau(boite, "Prix" + k, UiRuntime.Fond, 10);
            UiRuntime.Placer(finTampons[k], new Vector2(0, 1), new Vector2(0, 1), new Vector2(710, -146 - k * 74), new Vector2(500, 68));
            finPrix[k] = UiRuntime.CreerTexte(finTampons[k], "Texte", "", 17, TextAnchor.MiddleLeft, UiRuntime.Clair);
            UiRuntime.Etirer(finPrix[k].rectTransform, 12, 4);
        }
        Filet(boite, 710, -372, 500, 1);
        finScore = Encre(boite, "Score", 62, TextAnchor.MiddleLeft, UiRuntime.Clair, new Vector2(710, -378), new Vector2(300, 76));
        finRecord = Encre(boite, "Record", 17, TextAnchor.MiddleRight, UiRuntime.Or, new Vector2(960, -378), new Vector2(250, 76));
        finLegende = Encre(boite, "Decompte", 16, TextAnchor.UpperLeft, UiRuntime.Gris, new Vector2(710, -456), new Vector2(500, 70));
        finLegende.lineSpacing = 1.1f;
        Filet(boite, 710, -530, 500, 1);
        string[] noms = { "Population", "Bonheur", "Caisse" };
        for (int k = 0; k < 3; k++)
        {
            finTitresCourbes[k] = Encre(boite, "TitreCourbe" + k, 15, TextAnchor.MiddleLeft, UiRuntime.Gris, new Vector2(710 + k * 170, -536), new Vector2(160, 22));
            finTitresCourbes[k].text = noms[k];
            GameObject go = new GameObject("Courbe" + k, typeof(RectTransform));
            go.transform.SetParent(boite, false);
            finCourbes[k] = go.AddComponent<RawImage>();
            UiRuntime.Placer(finCourbes[k].rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(710 + k * 170, -560), new Vector2(160, 104));
        }
        finClassement = Encre(boite, "Classement", 16, TextAnchor.UpperLeft, UiRuntime.Clair, new Vector2(710, -538), new Vector2(500, 128));
        finClassement.lineSpacing = 1.08f;
        finClassement.gameObject.SetActive(false);
        Text legendeCourbes = Encre(boite, "LegendeCourbes", 15, TextAnchor.MiddleLeft, UiRuntime.Gris, new Vector2(710, -668), new Vector2(500, 52));
        legendeCourbes.font = UiRuntime.PoliceManuscrite;
        legendeFantome = legendeCourbes;

        Button menu = UiRuntime.CreerBouton(boite, "Menu", "Retour au menu", 20, RetourAuMenu);
        UiRuntime.Placer(menu.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-450, 20), new Vector2(280, 50));
        finRejouer = UiRuntime.CreerBouton(boite, "Rejouer", "Rejouer cette carte", 20, RejouerLaGraine, UiRuntime.FondSurvol);
        UiRuntime.Placer(finRejouer.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 20), new Vector2(280, 50));
        Infobulle.Ajouter(finRejouer, "<b>Rejouer cette carte</b>\nMême mode, même carte, mêmes événements, mêmes Prix du Jury. À la fin, les courbes de cette partie-ci seront tracées au crayon sous les nouvelles.");
        Button retro = UiRuntime.CreerBouton(boite, "Retrospective", "Rétrospective", 20, () => MontrerLaRetrospective(true), new Color(0.80f, 0.86f, 0.92f));
        UiRuntime.Placer(retro.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(150, 20), new Vector2(280, 50));
        Infobulle.Ajouter(retro, "<b>Rétrospective</b>\nLa ville revue en accéléré, du premier mois au dernier, toujours sous le même angle.");
        Button voir = UiRuntime.CreerBouton(boite, "Voir", "Admirer la ville", 20, () => ecranFin.gameObject.SetActive(false), UiRuntime.FondSurvol);
        UiRuntime.Placer(voir.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(450, 20), new Vector2(280, 50));

        // La rétrospective : les photos du mandat, qui défilent par-dessus la gazette.
        ecranRetro = UiRuntime.CreerPanneau(ecranFin, "Retro", new Color(0.10f, 0.09f, 0.08f, 0.92f), 0);
        UiRuntime.Etirer(ecranRetro, 0, 0);
        ecranRetro.GetComponent<Image>().raycastTarget = true;
        RectTransform cadreRetro = UiRuntime.CreerPanneau(ecranRetro, "Cadre", UiRuntime.FondLeger, 12);
        UiRuntime.Placer(cadreRetro, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1320, 800));
        GameObject ecran = new GameObject("Photo", typeof(RectTransform));
        ecran.transform.SetParent(cadreRetro, false);
        photoRetro = ecran.AddComponent<RawImage>();
        UiRuntime.Placer(photoRetro.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(1280, 720));
        legendeRetro = UiRuntime.CreerTexte(cadreRetro, "Legende", "", 24, TextAnchor.MiddleLeft, UiRuntime.Clair);
        legendeRetro.font = UiRuntime.PoliceManuscrite;
        UiRuntime.Placer(legendeRetro.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(26, 10), new Vector2(900, 44));
        Button fermerRetro = UiRuntime.CreerBouton(cadreRetro, "Fermer", "Fermer", 20, () => MontrerLaRetrospective(false), UiRuntime.FondSurvol);
        UiRuntime.Placer(fermerRetro.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 8), new Vector2(200, 46));
        ecranRetro.gameObject.SetActive(false);
        ecranFin.gameObject.SetActive(false);
    }

    RectTransform ecranRetro;
    RawImage photoRetro;
    Text legendeRetro;
    Coroutine defilementRetro;

    public bool RetrospectiveAffichee { get { return ecranRetro != null && ecranRetro.gameObject.activeSelf; } }

    public void MontrerLaRetrospective(bool oui)
    {
        if (defilementRetro != null) StopCoroutine(defilementRetro);
        defilementRetro = null;
        ecranRetro.gameObject.SetActive(oui);
        if (oui)
        {
            ecranRetro.SetAsLastSibling();
            defilementRetro = StartCoroutine(DefilerLaRetrospective());
        }
    }

    System.Collections.IEnumerator DefilerLaRetrospective()
    {
        Retrospective album = Retrospective.Instance;
        if (album == null || album.Images.Count == 0)
        {
            legendeRetro.text = "Aucune photo n'a été prise pendant ce mandat.";
            yield break;
        }
        while (true)
        {
            for (int i = 0; i < album.Images.Count; i++)
            {
                Retrospective.Image image = album.Images[i];
                photoRetro.texture = image.photo;
                legendeRetro.text = "Mois " + (image.mois + 1) + "  ·  " + Texte.Nombre(image.population) + " habitants   (" + (i + 1) + " / " + album.Images.Count + ")";
                // Un temps d'arrêt sur la dernière image : la ville telle qu'on la laisse.
                yield return new WaitForSecondsRealtime(i == album.Images.Count - 1 ? 2.5f : 0.28f);
            }
        }
    }

    Text legendeFantome, finClassement;
    readonly Text[] finChiffres = new Text[4];

    /// <summary>Le premier mot en gras d'une brève passe à l'encre bleue : on repère le sujet avant de lire.</summary>
    static string AccrocheEnBleu(string breve)
    {
        int debut = breve.IndexOf("<b>"), fin = breve.IndexOf("</b>");
        if (debut < 0 || fin < debut) return breve;
        return breve.Substring(0, debut) + "<b><color=" + UiRuntime.Hex(UiRuntime.Bleu) + ">" + breve.Substring(debut + 3, fin - debut - 3) + "</color></b>" + breve.Substring(fin + 4);
    }
    Coroutine revelation;

    void RejouerLaGraine()
    {
        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null) Manager.ARelancer = gm.Config;
        RetourAuMenu();
    }

    /// <summary>
    /// Une courbe à l'encre, par-dessus celle de la tentative précédente au crayon (en pointillés). Les deux
    /// partagent la même échelle, pour que l'écart se lise mois par mois.
    /// </summary>
    static Texture2D TracerCourbe(List<float> actuelle, List<float> fantome, Color encre)
    {
        const int largeur = 320, hauteur = 208;
        Texture2D image = new Texture2D(largeur, hauteur, TextureFormat.RGBA32, false);
        Color32 papier = new Color(0.93f, 0.89f, 0.78f, 1f);
        Color32[] pixels = new Color32[largeur * hauteur];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = papier;
        float min = 0f, max = 1f;
        foreach (List<float> serie in new[] { actuelle, fantome })
            if (serie != null)
                foreach (float v in serie) { min = Mathf.Min(min, v); max = Mathf.Max(max, v); }
        int mois = Mathf.Max(2, Mathf.Max(actuelle != null ? actuelle.Count : 0, fantome != null ? fantome.Count : 0));
        System.Action<float, float, Color32, int> point = (x, y, couleur, rayon) =>
        {
            for (int dx = -rayon; dx <= rayon; dx++)
                for (int dy = -rayon; dy <= rayon; dy++)
                {
                    int px = Mathf.RoundToInt(x) + dx, py = Mathf.RoundToInt(y) + dy;
                    if (px >= 0 && py >= 0 && px < largeur && py < hauteur) pixels[py * largeur + px] = couleur;
                }
        };
        System.Func<int, float> enX = m => 6f + (largeur - 12f) * m / (mois - 1);
        System.Func<float, float> enY = v => 8f + (hauteur - 16f) * (v - min) / Mathf.Max(0.0001f, max - min);
        // La ligne du zéro, quand la caisse est passée dans le rouge.
        if (min < 0f) for (int x = 4; x < largeur - 4; x += 3) point(x, enY(0f), new Color32(120, 110, 110, 255), 0);
        System.Action<List<float>, Color32, int, bool> tracer = (serie, couleur, rayon, pointilles) =>
        {
            if (serie == null || serie.Count < 2) return;
            for (int m = 1; m < serie.Count; m++)
            {
                float x0 = enX(m - 1), y0 = enY(serie[m - 1]), x1 = enX(m), y1 = enY(serie[m]);
                int pas = Mathf.Max(2, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))));
                for (int s = 0; s <= pas; s++)
                {
                    float x = Mathf.Lerp(x0, x1, s / (float)pas);
                    if (pointilles && Mathf.FloorToInt(x / 5f) % 2 == 1) continue;
                    point(x, Mathf.Lerp(y0, y1, s / (float)pas), couleur, rayon);
                }
            }
        };
        tracer(fantome, new Color32(150, 142, 138, 255), 1, true);
        tracer(actuelle, encre, 1, false);
        image.SetPixels32(pixels);
        image.Apply();
        return image;
    }

    static void RetourAuMenu()
    {
        PartieDuel.Quitter();
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    public bool FinAffichee { get { return ecranFin.gameObject.activeSelf; } }

    public void AfficherFinDePartie(ConfigPartie config, Score score, int ancienRecord, bool nouveauRecord, Fantome precedent = null)
    {
        souris.Annuler();
        FermerPanneaux();
        Ville v = V;
        Gazette g = v.RedigerLaGazette();
        finTitre.text = g.Date + "  ·  " + config.Nom;
        finGraine.text = "";
        finDetail.text = "<b>" + g.Manchette + "</b>";
        finChapeau.text = g.Chapeau;
        List<string> breves = new List<string>();
        foreach (string breve in g.Breves) breves.Add(AccrocheEnBleu(breve));
        finBreves.text = string.Join("\n<size=7> </size>\n", breves.ToArray());
        finChiffres[0].text = Texte.Nombre(v.Population);
        finChiffres[1].text = Texte.Pourcent(v.Bonheur);
        finChiffres[1].color = v.Bonheur >= Equilibrage.BonheurMinPourArriver ? UiRuntime.Vert : UiRuntime.Rouge;
        finChiffres[2].text = (Fiche.Court(Mathf.Max(0f, v.Argent)) + " €").Replace(' ', '\u00A0');
        finChiffres[2].color = v.Argent >= 0 ? UiRuntime.Clair : UiRuntime.Rouge;
        finChiffres[3].text = v.NombreDefisRemportes + " / " + v.Defis.Count;
        finPortrait.text = g.Portrait != null ? "<b>Portrait : " + g.TitreDuPortrait + ".</b> " + g.Portrait : "<b>Portrait.</b> Aucun habitant n'a été suivi pendant ce mandat.";
        finFluidite.text = "Fluidité du réseau : <b>" + g.Fluidite + " %</b> de trajets sans blocage";
        finExemplaire.gameObject.SetActive(g.CirculationExemplaire);

        if (!config.ScoreEnregistre)
        {
            finRecord.text = "Mode sans score enregistré";
            finRecord.color = UiRuntime.Gris;
        }
        else if (nouveauRecord)
        {
            finRecord.text = ancienRecord > 0 ? "Nouveau record !\n(ancien : " + Texte.Nombre(ancienRecord) + ")" : "Premier record\ndans ce mode !";
            finRecord.color = UiRuntime.Or;
        }
        else
        {
            finRecord.text = "Record à battre :\n" + Texte.Nombre(ancienRecord);
            finRecord.color = UiRuntime.Gris;
        }

        Color[] encres = { UiRuntime.Bleu, UiRuntime.Vert, UiRuntime.Or };
        List<float>[] actuelles = { v.HistoriquePopulation, v.HistoriqueBonheur, v.HistoriqueArgent };
        List<float>[] fantomes = precedent != null ? new[] { precedent.Population, precedent.Bonheur, precedent.Argent } : new List<float>[] { null, null, null };
        for (int k = 0; k < 3; k++)
        {
            if (finCourbes[k].texture != null) Destroy(finCourbes[k].texture);
            finCourbes[k].texture = TracerCourbe(actuelles[k], fantomes[k], encres[k]);
        }
        legendeFantome.text = !config.AUneLimiteDeTemps ? ""
            : precedent != null ? "Au crayon, en pointillés : votre tentative précédente sur cette carte (" + Texte.Nombre(precedent.Score) + " points)."
            : "Première partie sur cette carte : rejouez-la pour comparer vos courbes, mois par mois.";
        finRejouer.gameObject.SetActive(config.AUneLimiteDeTemps);
        // En duel, le classement des maires prend la place des courbes.
        bool duel = PartieDuel.Lancee && PartieDuel.Session != null;
        for (int k = 0; k < 3; k++)
        {
            finCourbes[k].gameObject.SetActive(!duel);
            finTitresCourbes[k].gameObject.SetActive(!duel);
        }
        finClassement.gameObject.SetActive(duel);
        if (duel)
        {
            finRejouer.gameObject.SetActive(false);
            finRecord.text = "Duel à " + PartieDuel.Session.Joueurs.Count;
            finRecord.color = UiRuntime.Gris;
        }

        ecranFin.gameObject.SetActive(true);
        ecranFin.SetAsLastSibling();
        if (duel) StartCoroutine(SuivreLeClassement());
        if (revelation != null) StopCoroutine(revelation);
        revelation = StartCoroutine(ReveleLeJury(v, score));
    }

    /// <summary>Les scores des autres maires arrivent à mesure qu'ils closent leur mandat : le classement se complète tout seul.</summary>
    System.Collections.IEnumerator SuivreLeClassement()
    {
        while (FinAffichee && PartieDuel.Session != null)
        {
            SessionDuel s = PartieDuel.Session;
            string gris = UiRuntime.Hex(UiRuntime.Gris);
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int rang = 0, enCours = 0;
            foreach (JoueurDeDuel j in s.Classement())
            {
                rang++;
                bool moi = j.Numero == s.MonNumero;
                if (rang > 1) sb.Append("\n");
                sb.Append(rang).Append(". ").Append(moi ? "<b>" + j.Nom + " (vous)</b>" : "<b>" + j.Nom + "</b>");
                if (j.Resume == null) { sb.Append("  <color=").Append(gris).Append(">pas de nouvelles</color>"); continue; }
                bool clos = j.Resume.Termine;
                if (!clos && j.Present) enCours++;
                sb.Append("   ").Append(Texte.Nombre(j.Resume.Score)).Append(" points   <color=").Append(gris).Append(">")
                    .Append(Texte.Nombre(j.Resume.Population)).Append(" hab.  ·  ").Append(Texte.Pourcent(j.Resume.Bonheur));
                int jalons = 0;
                if (s.DernierVerdict != null) foreach (Jalon jalon in s.DernierVerdict.Jalons) if (jalon.Detenteur == j.Numero) jalons++;
                if (jalons > 0) sb.Append("  ·  ").Append(jalons).Append(jalons > 1 ? " jalons" : " jalon");
                sb.Append(clos ? "" : j.Present ? "  ·  joue encore (mois " + j.Resume.Tour + ")" : "  ·  parti au mois " + j.Resume.Tour).Append("</color>");
            }
            finClassement.text = sb.ToString();
            legendeFantome.text = enCours > 0 ? "Classement provisoire : " + enCours + (enCours > 1 ? " maires jouent encore." : " maire joue encore.")
                : "Classement final du duel. Les villes des autres maires n'ont pas été vues : seuls leurs chiffres ont voyagé.";
            yield return new WaitForSecondsRealtime(0.5f);
        }
    }

    /// <summary>
    /// Les prix sont dévoilés un à un — le secret en dernier — et le score ne s'affiche qu'ensuite : un tampon
    /// peut encore tout changer.
    /// </summary>
    System.Collections.IEnumerator ReveleLeJury(Ville v, Score score)
    {
        string gris = UiRuntime.Hex(UiRuntime.Gris);
        int sansJury = score.Total - score.PointsJury;
        finScore.text = "…";
        finLegende.text = "";
        for (int k = 0; k < 3; k++) finTampons[k].gameObject.SetActive(false);
        if (v.PrixDuJury.Count == 0)
        {
            finTampons[0].gameObject.SetActive(true);
            finPrix[0].text = Colore("Pas de jury dans ce mode.", UiRuntime.Gris);
        }
        int acquis = 0;
        for (int k = 0; k < v.PrixDuJury.Count && k < 3; k++)
        {
            yield return new WaitForSecondsRealtime(k == 2 ? 1.1f : 0.6f);
            Prix prix = v.PrixDuJury[k];
            finTampons[k].gameObject.SetActive(true);
            finTampons[k].GetComponent<Image>().color = prix.Obtenu ? new Color(0.90f, 0.86f, 0.66f, 1f) : UiRuntime.Fond;
            finPrix[k].text = (prix.Secret ? Colore("Prix secret  ·  ", UiRuntime.Rouge) : "") + "<b>" + prix.Nom + "</b>   "
                + (prix.Obtenu ? Colore("DÉCERNÉ  +" + prix.Points, UiRuntime.Vert) : Colore("non décerné", UiRuntime.Rouge))
                + "\n<size=15><color=" + gris + ">" + prix.Critere + "\nConstaté : " + prix.Mesure + "</color></size>";
            if (prix.Obtenu) acquis += prix.Points;
            finScore.text = Texte.Nombre(sansJury + acquis);
        }
        yield return new WaitForSecondsRealtime(0.5f);
        finScore.text = Texte.Nombre(score.Total);
        string or = UiRuntime.Hex(UiRuntime.Or);
        System.Func<int, string, string> ligne = (points, quoi) => "<b><color=" + or + ">+" + Texte.Nombre(points) + "</color></b> " + quoi;
        finLegende.text =
            ligne(score.PointsPopulation, "habitants") + "    " + ligne(score.PointsBonheur, "bonheur") + "    " + ligne(score.PointsArgent, "caisse") + "    " + ligne(score.PointsRevenu, "revenu") + "\n"
            + ligne(score.PointsDefis, "défis (" + score.DefisRemportes + "/" + v.Defis.Count + ")") + "    " + ligne(score.PointsDemandes, "demandes")
            + (score.PointsPromesses > 0 ? "    " + ligne(score.PointsPromesses, "promesses") : "") + (score.PointsJalons > 0 ? "    " + ligne(score.PointsJalons, "jalons") : "") + "\n"
            + ligne(score.PointsJury, "jury (" + score.PrixObtenus + "/" + v.PrixDuJury.Count + ")");
    }

    #endregion

    #region Ancienne interface

    /// <summary>
    /// L'interface dessinée dans la scène en 2019 est masquée ; seuls le menu de pause et les réglages
    /// en sont gardés, remis au style du jeu et placés au-dessus de la nouvelle interface.
    /// </summary>
    void AdapterMenuPause()
    {
        Menu ancien = FindObjectOfType<Menu>(true);
        if (ancien == null) return;
        Transform canvas = ancien.transform;
        foreach (string nom in new[] { "BarreNavigation", "InfoBoxVilleContainer", "Timer", "NewsBox", "BoxLois", "BoxBonus", "EndBox", "AmenagementSelectionMenu",
            "MenuSelectionLogement", "MenuSelectionPrimaire", "MenuSelectionSecondaire", "MenuSelectionTertiaire", "InfoBoxAmenagement", "InfoBoxAmenagement1Para", "InfoBoxAmenagementMultiPara" })
        {
            Transform t = canvas.Find(nom);
            if (t != null) t.gameObject.SetActive(false);
        }
        Canvas c = canvas.GetComponent<Canvas>();
        if (c != null) c.sortingOrder = 20;
        UiRuntime.AppliquerPolice(canvas);

        PauseBox pause = canvas.GetComponentInChildren<PauseBox>(true);
        if (pause == null) return;
        Image fond = pause.GetComponent<Image>();
        if (fond != null)
        {
            fond.sprite = UiRuntime.Arrondi(20);
            fond.type = Image.Type.Sliced;
            fond.color = UiRuntime.Fond;
        }
        Transform titre = pause.transform.Find("Title");
        if (titre != null && titre.GetComponent<Text>() != null) titre.GetComponent<Text>().text = "Pause";
        if (pause.quitter != null)
        {
            Text libelle = pause.quitter.GetComponentInChildren<Text>();
            if (libelle != null) libelle.text = "Retour au menu";
            pause.quitter.onClick.AddListener(RetourAuMenu);
        }
    }

    #endregion
}
