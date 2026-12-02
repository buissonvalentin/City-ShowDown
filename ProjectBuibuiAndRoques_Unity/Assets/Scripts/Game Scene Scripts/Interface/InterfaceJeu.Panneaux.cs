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
        string[] noms = { "Ville", "Lois", "Bonus", "Journal" };
        string[] icones = { "Stats", "FileDocument", "Star", "List" };
        string[] aides =
        {
            "<b>Ville</b>\nPopulation par classe, ressources, bonheur et réglage des impôts.",
            "<b>Lois</b>\nOnze lois, chacune avec un effet et une contrepartie.",
            "<b>Bonus</b>\nDes coups de pouce temporaires, payés en points de bonus.",
            "<b>Journal</b>\nLes derniers événements de la ville.",
        };
        for (int i = 0; i < noms.Length; i++)
        {
            string nom = noms[i];
            Sprite sprite = Icone(icones[i]);
            bool pictogramme = true;
            RectTransform b = UiRuntime.CreerVide(barre, nom);
            UiRuntime.Placer(b, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12 + i * 88, 0), new Vector2(84, 92));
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
            UiRuntime.Placer(libelle.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(84, 24));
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
        ConstruireBonus(NouveauPanneau("Bonus", "Bonus"));
        ConstruireDefis(NouveauPanneau("Defis", "Défis"));
        listeJournal = NouveauPanneau("Journal", "Journal");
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
        cadrePanneau.gameObject.SetActive(false);
        FermerPlateau();
        return ouvert;
    }

    void RafraichirPanneau()
    {
        foreach (KeyValuePair<string, Button> paire in boutonsPanneau)
            UiRuntime.Teinter(paire.Value, paire.Key == panneauOuvert ? UiRuntime.Selection : new Color(1, 1, 1, 0.001f));
        if (panneauOuvert == null) return;
        List<Action> actions = panneauOuvert == "Ville" ? miseAJourVille : panneauOuvert == "Lois" ? miseAJourLois : panneauOuvert == "Bonus" ? miseAJourBonus : panneauOuvert == "Defis" ? miseAJourDefis : null;
        if (actions != null) foreach (Action a in actions) a();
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
        Text freins = Note(liste, "");

        SousTitre(liste, "Population");
        Text aises = Ligne(liste, "Classe aisée", out l);
        Text moyens = Ligne(liste, "Classe moyenne", out l);
        Text ouvriers = Ligne(liste, "Classe ouvrière", out l);
        Note(liste, "habitants / logements reliés, puis chômeurs");
        Text chomage = Ligne(liste, "Chômage", out l);

        SousTitre(liste, "Ressources (produit / consommé)");
        Text eau = Ligne(liste, "Eau", out l);
        Text energie = Ligne(liste, "Électricité", out l);
        Text nourriture = Ligne(liste, "Nourriture", out l);

        SousTitre(liste, "Impôts");
        Action aise = LigneImpot(liste, "Classe aisée", () => V.CoefImpotAisee, x => V.CoefImpotAisee = x, Equilibrage.SeuilImpotAisee);
        Action moyen = LigneImpot(liste, "Classe moyenne", () => V.CoefImpotMoyenne, x => V.CoefImpotMoyenne = x, Equilibrage.SeuilImpotMoyenne);
        Action ouvrier = LigneImpot(liste, "Classe ouvrière", () => V.CoefImpotOuvriere, x => V.CoefImpotOuvriere = x, Equilibrage.SeuilImpotOuvriere);
        Action entreprise = LigneImpot(liste, "Entreprises", () => V.CoefImpotEntreprise, x => V.CoefImpotEntreprise = x, Equilibrage.SeuilImpotEntreprise);
        Note(liste, "Au-delà du seuil (en orange), chaque point d'impôt coûte " + Equilibrage.BonheurPerduParPointImpot + " points de bonheur à la classe concernée ; pour les entreprises, il réduit les embauches. En dessous, le bonheur monte un peu.");

        SousTitre(liste, "Bonheur : d'où il vient");
        List<Text> facteurs = new List<Text>();
        foreach (Ville.FacteurBonheur f in V.DetailBonheur()) facteurs.Add(Ligne(liste, f.Nom, out l));
        Text bonheurAise = Ligne(liste, "Total classe aisée", out l);
        Text bonheurMoyen = Ligne(liste, "Total classe moyenne", out l);
        Text bonheurOuvrier = Ligne(liste, "Total classe ouvrière", out l);
        Text pollution = Ligne(liste, "Pollution de la ville", out l);

        SousTitre(liste, "Budget");
        Text revenu = Ligne(liste, "Revenu mensuel", out l);
        Text batiments = Ligne(liste, "Aménagements", out l);

        miseAJourVille.Add(() =>
        {
            Ville v = V;
            croissance.text = Colore(Texte.NombreSigne(v.VariationPopulation), v.VariationPopulation > 0 ? UiRuntime.Vert : v.VariationPopulation < 0 ? UiRuntime.Rouge : UiRuntime.Orange);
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
            aises.text = Texte.Nombre(v.PopulationAisee) + " / " + Texte.Nombre(v.CapaciteLogementAisee) + "   ·   " + Texte.Nombre(v.PersonneChomageAisee);
            moyens.text = Texte.Nombre(v.PopulationMoyenne) + " / " + Texte.Nombre(v.CapaciteLogementMoyenne) + "   ·   " + Texte.Nombre(v.PersonneChomageMoyenne);
            ouvriers.text = Texte.Nombre(v.PopulationOuvriere) + " / " + Texte.Nombre(v.CapaciteLogementOuvriere) + "   ·   " + Texte.Nombre(v.PersonneChomageOuvriere);
            float taux = v.Population > 0 ? 100f * v.PersonneChomage / v.Population : 0f;
            chomage.text = Colore(Texte.Nombre(v.PersonneChomage) + "  (" + Texte.Pourcent(taux) + ")", taux > 15f ? UiRuntime.Orange : UiRuntime.Clair);
            eau.text = Colore(Texte.Nombre(v.EauProduite) + " / " + Texte.Nombre(v.EauConsomme), v.EauProduite < v.EauConsomme ? UiRuntime.Rouge : UiRuntime.Vert);
            energie.text = Colore(Texte.Nombre(v.EnergieProduite) + " / " + Texte.Nombre(v.EnergieConsomme), v.EnergieProduite < v.EnergieConsomme ? UiRuntime.Rouge : UiRuntime.Vert);
            nourriture.text = Colore(Texte.Nombre(v.NourritureProduite) + " / " + Texte.Nombre(v.NourritureConsomme), v.NourritureProduite < v.NourritureConsomme ? UiRuntime.Rouge : UiRuntime.Vert);
            aise(); moyen(); ouvrier(); entreprise();
            bonheurAise.text = Texte.Pourcent(v.BonheurAisee);
            bonheurMoyen.text = Texte.Pourcent(v.BonheurMoyenne);
            bonheurOuvrier.text = Texte.Pourcent(v.BonheurOuvriere);
            revenu.text = Colore(Texte.NombreSigne(v.Revenu), v.Revenu >= 0 ? UiRuntime.Vert : UiRuntime.Rouge);
            batiments.text = v.Amenagements.Count.ToString();
        });
    }

    /// <summary>Ligne d'impôt avec ses boutons - et + ; renvoie l'action qui met la valeur à jour.</summary>
    Action LigneImpot(Transform liste, string libelle, Func<float> lire, Action<float> ecrire, float seuil)
    {
        RectTransform ligne;
        Text valeur = Ligne(liste, libelle, out ligne);
        valeur.rectTransform.offsetMax = new Vector2(-104, 0);
        Button moins = UiRuntime.CreerBouton(ligne, "Moins", "-", 22, () => ecrire(lire() - 1f), UiRuntime.Accent);
        UiRuntime.Placer(moins.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-52, 0), new Vector2(40, 30));
        Button plus = UiRuntime.CreerBouton(ligne, "Plus", "+", 22, () => ecrire(lire() + 1f), UiRuntime.Accent);
        UiRuntime.Placer(plus.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(40, 30));
        reperes["Impot:" + libelle] = ligne;
        return () => valeur.text = Colore(Texte.Pourcent(lire()), lire() > seuil ? UiRuntime.Orange : UiRuntime.Clair) + Colore("   seuil " + seuil + " %", UiRuntime.Gris);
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
                    if (!V.DesactiverLegislation(nom)) Annoncer("Pas assez d'argent pour abroger « " + nom + " » (" + Texte.Nombre(loi.PrixAnnulation) + ").");
                }
                else if (!V.ActiverLegislation(nom)) Annoncer("Pas assez d'argent pour adopter « " + nom + " » (" + Texte.Nombre(loi.PrixLoi) + ").");
                RafraichirPanneau();
            });
            miseAJourLois.Add(() =>
            {
                Legislation loi = V.TrouverLoi(nom);
                if (loi == null) return;
                titre.text = loi.Active ? nom + Colore("   en vigueur", UiRuntime.Vert) : nom;
                libelle.text = loi.Active ? "Abroger  ·  " + Texte.Nombre(loi.PrixAnnulation) : "Adopter  ·  " + Texte.Nombre(loi.PrixLoi);
                UiRuntime.Teinter(bouton, loi.Active ? UiRuntime.FondSurvol : UiRuntime.Accent);
                bouton.interactable = V.Argent >= (loi.Active ? loi.PrixAnnulation : loi.PrixLoi);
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

    void AjouterAuJournal(string message)
    {
        if (listeJournal == null) return;
        Text ligne = UiRuntime.CreerTexte(listeJournal, "Entree", Colore("Mois " + (V.NumeroTour + 1) + "   ", UiRuntime.AccentClair) + message, 17, TextAnchor.UpperLeft, UiRuntime.Clair);
        ligne.transform.SetAsFirstSibling();
        if (listeJournal.childCount > 40) Destroy(listeJournal.GetChild(listeJournal.childCount - 1).gameObject);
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
        ficheLogo = UiRuntime.CreerIcone(entete, "Logo", null, Color.white);
        UiRuntime.Placer(ficheLogo.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(42, 42));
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
        Infobulle.Ajouter(tourner, () => "Fait pivoter le bâtiment sur place : son entrée change de côté (touche " + FindObjectOfType<Manager>().Settings.shortcutKeyRotate + "). Les cases marquées au sol sont celles où la route doit passer.");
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
        ficheNom.text = a.Nom.Trim();
        ficheLogo.sprite = Icone(Fiche.Logo(a));
        ficheLogo.enabled = ficheLogo.sprite != null;

        for (int i = ficheReglages.childCount - 1; i >= 0; i--) Destroy(ficheReglages.GetChild(i).gameObject);
        miseAJourFiche.Clear();
        List<Fiche.Reglage> reglages = Fiche.Reglages(a);
        foreach (Fiche.Reglage r in reglages) CreerReglage(r);
        if (reglages.Count > 0)
        {
            Button tous = UiRuntime.CreerBouton(ficheReglages, "Tous", "Appliquer à tous les « " + a.Nom.Trim() + " »", 15, () => AppliquerATous(a), UiRuntime.FondSurvol);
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
        Annoncer("Réglages appliqués à " + n + " autre" + (n > 1 ? "s" : "") + " « " + source.Nom.Trim() + " ».");
    }

    void RafraichirFiche()
    {
        if (amenagementFiche == null || !fiche.gameObject.activeSelf) return;
        if (!V.Amenagements.Contains(amenagementFiche)) { CacherFiche(); return; }
        ficheEtat.text = Fiche.Etat(amenagementFiche);
        texteDemolir.text = "Démolir  ·  +" + Texte.Nombre(V.ValeurDeReprise(amenagementFiche));
        texteDeplacer.text = "Déplacer  ·  −" + Texte.Nombre(V.CoutDeDeplacement(amenagementFiche));
        Amenagement suivant = V.AmeliorationPossible(amenagementFiche);
        boutonAmeliorer.gameObject.SetActive(suivant != null);
        if (suivant != null)
        {
            boutonAmeliorer.GetComponentInChildren<Text>().text = "Améliorer : " + suivant.Nom.Trim() + " · " + Texte.Nombre(V.CoutAmelioration(amenagementFiche));
            boutonAmeliorer.interactable = V.RaisonDuRefusDAmelioration(amenagementFiche) == null;
        }
        foreach (Action a in miseAJourFiche) a();
        // La fiche s'écarte quand le plateau de construction passe par-dessus.
        fiche.anchoredPosition = new Vector2(14, familleOuverte != null ? 334 : 14);
    }

    #endregion

    #region Fin de partie

    void ConstruireFin()
    {
        ecranFin = UiRuntime.CreerPanneau(racine, "Fin", new Color(0.12f, 0.10f, 0.08f, 0.70f), 0);
        UiRuntime.Etirer(ecranFin, 0, 0);
        RectTransform boite = UiRuntime.CreerPanneau(ecranFin, "Boite", UiRuntime.Fond, 24);
        UiRuntime.Placer(boite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(820, 640));

        Image trophee = UiRuntime.CreerIcone(boite, "Trophee", Icone("Trophy"), UiRuntime.Or);
        UiRuntime.Placer(trophee.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(72, 72));
        finTitre = UiRuntime.CreerTexte(boite, "Titre", "", 30, TextAnchor.MiddleCenter, UiRuntime.Gris);
        UiRuntime.Placer(finTitre.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -104), new Vector2(760, 40));
        finScore = UiRuntime.CreerTexte(boite, "Score", "", 84, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Placer(finScore.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -146), new Vector2(760, 96));
        finRecord = UiRuntime.CreerTexte(boite, "Record", "", 24, TextAnchor.MiddleCenter, UiRuntime.Or);
        UiRuntime.Placer(finRecord.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -246), new Vector2(760, 36));
        finDetail = UiRuntime.CreerTexte(boite, "Detail", "", 22, TextAnchor.UpperCenter, UiRuntime.Clair);
        UiRuntime.Placer(finDetail.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(700, 230));
        finDetail.lineSpacing = 1.25f;

        Button menu = UiRuntime.CreerBouton(boite, "Menu", "Retour au menu", 22, RetourAuMenu);
        UiRuntime.Placer(menu.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 28), new Vector2(280, 52));
        Button voir = UiRuntime.CreerBouton(boite, "Voir", "Admirer la ville", 22, () => ecranFin.gameObject.SetActive(false), UiRuntime.FondSurvol);
        UiRuntime.Placer(voir.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(150, 28), new Vector2(280, 52));
        ecranFin.gameObject.SetActive(false);
    }

    static void RetourAuMenu()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    public bool FinAffichee { get { return ecranFin.gameObject.activeSelf; } }

    public void AfficherFinDePartie(ConfigPartie config, Score score, int ancienRecord, bool nouveauRecord)
    {
        souris.Annuler();
        FermerPanneaux();
        finTitre.text = "Partie terminée  ·  " + config.Nom;
        finScore.text = Texte.Nombre(score.Total);
        if (!config.ScoreEnregistre)
        {
            finRecord.text = "Mode sans score enregistré";
            finRecord.color = UiRuntime.Gris;
        }
        else if (nouveauRecord)
        {
            finRecord.text = ancienRecord > 0 ? "Nouveau record !  (ancien : " + Texte.Nombre(ancienRecord) + ")" : "Premier record dans ce mode !";
            finRecord.color = UiRuntime.Or;
        }
        else
        {
            finRecord.text = "Record à battre : " + Texte.Nombre(ancienRecord);
            finRecord.color = UiRuntime.Gris;
        }
        Ville v = V;
        string gris = UiRuntime.Hex(UiRuntime.Gris);
        finDetail.text =
            "Population   <b>" + Texte.Nombre(v.Population) + "</b> habitants   <color=" + gris + ">" + Texte.Nombre(score.PointsPopulation) + " points</color>\n" +
            "Caisse   <b>" + Texte.Nombre(v.Argent) + "</b>   <color=" + gris + ">" + Texte.Nombre(score.PointsArgent) + " points</color>\n" +
            "Revenu mensuel   <b>" + Texte.NombreSigne(v.Revenu) + "</b>   <color=" + gris + ">" + Texte.Nombre(score.PointsRevenu) + " points</color>\n" +
            "Bonheur   <b>" + Texte.Pourcent(v.Bonheur) + "</b>   <color=" + gris + ">" + Texte.Nombre(score.PointsBonheur) + " points</color>\n" +
            "Défis   <b>" + score.DefisRemportes + " / " + v.Defis.Count + "</b>   <color=" + gris + ">" + Texte.Nombre(score.PointsDefis) + " points</color>";
        ecranFin.gameObject.SetActive(true);
        ecranFin.SetAsLastSibling();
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
