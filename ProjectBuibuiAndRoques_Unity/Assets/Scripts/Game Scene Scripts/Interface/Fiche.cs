using System.Collections.Generic;
using System.Text;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Textes qui décrivent un aménagement au joueur : ce qu'il apporte avant l'achat,
/// et son état une fois posé. Tout est rédigé à partir des chiffres de la simulation.
/// </summary>
public static class Fiche
{
    public static readonly string[] Familles = { "Routes", "Logements", "Ressources", "Emplois", "Culture", "Tourisme", "Services" };

    /// <summary>Famille du menu de construction où ranger un aménagement.</summary>
    public static string Famille(Amenagement a)
    {
        if (a is Route) return "Routes";
        if (a is Logement) return "Logements";
        if (a is Primaire || a is CompagnieEau || a is CompagnieElectricite || a is StationEpuration) return "Ressources";
        if (a is Usine || a is Commercant || a is Bureau) return "Emplois";
        if (a is Culture) return "Culture";
        if (a is Tourisme) return "Tourisme";
        return "Services";
    }

    public static string DescriptionFamille(string famille)
    {
        switch (famille)
        {
            case "Routes": return "<b>Routes</b>\nCliquez et glissez pour tracer. Chaque bâtiment veut une route devant son entrée.";
            case "Logements": return "<b>Logements</b>\nTrois classes : ouvrière, moyenne, aisée. On s'y installe si la ville est heureuse.";
            case "Ressources": return "<b>Ressources</b>\nEau, électricité, nourriture. Une pénurie fait chuter le bonheur.";
            case "Emplois": return "<b>Emplois</b>\nDu travail et des impôts. Ils consomment de l'électricité ; les usines polluent.";
            case "Culture": return "<b>Culture</b>\nÉcoles, cinémas, lieux de vie : elle pèse autant que la nourriture dans le bonheur.";
            case "Tourisme": return "<b>Tourisme</b>\nParcs et monuments attirent du monde et rapportent. Parcs et forêts absorbent la pollution.";
            default: return "<b>Services</b>\nMairie, secours, santé, transports, banque : chacun lève un frein de la ville.";
        }
    }

    /// <summary>Nom du logo coloré (dossier LogoTypeBatiment) associé à un aménagement.</summary>
    public static string Logo(Amenagement a)
    {
        Logement l = a as Logement;
        if (l != null) return l.Classe == ClasseSocial.aisee ? "ResidenceAise" : l.Classe == ClasseSocial.moyenne ? "ResidenceMoyenne" : "ResidenceOuvriere";
        if (a is Primaire) return "Ferme";
        if (a is CompagnieEau) return "Eau";
        if (a is CompagnieElectricite) return "Energie";
        if (a is CompagnieTransport) return "Transport";
        if (a is Usine) return "Usine";
        if (a is Commercant) return "Commerce";
        if (a is Bureau) return "Bureau";
        if (a is Culture) return "Culture";
        if (a is Tourisme) return "Tourisme";
        if (a is StationEpuration) return "Eau";
        if (a is GareRoutiere) return "Transport";
        if (a is BatimentAdministratif || a is Caserne || a is Hopital || a is Banque) return "Administration";
        return "";
    }

    /// <summary>Pictogramme à l'encre qui dit, d'un coup d'œil, à quelle sorte appartient un aménagement.</summary>
    public static string Pictogramme(Amenagement a)
    {
        Logement l = a as Logement;
        if (l != null) return l.Classe == ClasseSocial.aisee ? "ResidenceAise" : l.Classe == ClasseSocial.moyenne ? "Home" : "ResidenceOuvriere";
        if (a is Primaire) return "Ferme";
        if (a is CompagnieEau || a is StationEpuration) return "Water";
        if (a is CompagnieElectricite) return "Energy";
        if (a is CompagnieTransport || a is GareRoutiere) return "Transport";
        if (a is Usine) return "Usine";
        if (a is Commercant) return "Commerce";
        if (a is Bureau) return "Bureau";
        if (a is Culture) return "Culture";
        if (a is GareFerroviaire) return "Train";
        if (a is Aeroport) return "Avion";
        if (a is Tourisme) return "Tourisme";
        if (a is Caserne) return "Fire";
        if (a is Hopital) return "Heart";
        if (a is Banque) return "Coin";
        if (a is BatimentAdministratif) return "Administration";
        if (a is Route) return "Route";
        return "Star";
    }

    /// <summary>Couleur de crayon de ce pictogramme : la même partout où le type apparaît.</summary>
    public static Color Teinte(Amenagement a)
    {
        Logement l = a as Logement;
        if (l != null) return l.Classe == ClasseSocial.aisee ? UiRuntime.Or : l.Classe == ClasseSocial.moyenne ? UiRuntime.Bleu : UiRuntime.Gris;
        if (a is Primaire) return UiRuntime.Vert;
        if (a is CompagnieEau || a is StationEpuration || a is Bureau || a is Culture) return UiRuntime.Bleu;
        if (a is CompagnieElectricite || a is Tourisme) return UiRuntime.Orange;
        if (a is Commercant || a is Banque) return UiRuntime.Or;
        if (a is Caserne || a is Hopital || a is BatimentAdministratif) return UiRuntime.Rouge;
        return UiRuntime.Clair;
    }

    /// <summary>Un chiffre et son pictogramme : l'essentiel d'un bâtiment sans une phrase.</summary>
    public struct Picto
    {
        public string icone, texte;
        public Color couleur;
        public Picto(string icone, string texte, Color couleur) { this.icone = icone; this.texte = texte; this.couleur = couleur; }
    }

    /// <summary>Grand nombre en abrégé : 2 M, 87 k.</summary>
    public static string Court(float n)
    {
        if (n >= 1000000f) return (n / 1000000f).ToString("0.#").Replace('.', ',') + " M";
        if (n >= 1000f) return (n / 1000f).ToString("0.#").Replace('.', ',') + " k";
        return Mathf.RoundToInt(n).ToString();
    }

    /// <summary>
    /// Les trois chiffres qui résument un bâtiment sur sa carte : ce qu'il apporte (logés, production, culture,
    /// attractivité), ses emplois, puis ce qu'il coûte au voisinage (pollution, gêne) ou ce qu'il lui offre.
    /// </summary>
    public static List<Picto> Pictos(Amenagement a)
    {
        List<Picto> liste = new List<Picto>();
        Logement l = a as Logement;
        if (l != null) liste.Add(new Picto("MultiPlayer", l.CapaciteMax.ToString(), UiRuntime.Bleu));
        Primaire ferme = a as Primaire;
        if (ferme != null) liste.Add(new Picto("Leaf", "+" + Court(ferme.ProductionMax), UiRuntime.Vert));
        CompagnieEau eau = a as CompagnieEau;
        if (eau != null) liste.Add(new Picto("Water", "+" + Court(eau.ProductionMax), UiRuntime.Bleu));
        CompagnieElectricite elec = a as CompagnieElectricite;
        if (elec != null) liste.Add(new Picto("Energy", "+" + Court(elec.ProductionMax), UiRuntime.Orange));
        Culture culture = a as Culture;
        if (culture != null) liste.Add(new Picto("Culture", "+" + culture.NiveauCulture, UiRuntime.Bleu));
        Tourisme tourisme = a as Tourisme;
        if (tourisme != null) liste.Add(new Picto("Tourisme", "+" + tourisme.ImpactTourisme, UiRuntime.Orange));

        int emplois = 0;
        Entreprise e = a as Entreprise;
        if (ferme != null) emplois = ferme.NbrEmployeMaxAise + ferme.NbrEmployeMaxMoyenne + ferme.NbrEmployeMaxOuvriere;
        else if (e != null) emplois = e.NbrEmployeMaxAise + e.NbrEmployeMaxMoyenne + e.NbrEmployeMaxOuvriere;
        Bureau bureau = a as Bureau;
        if (bureau != null) emplois = bureau.MaxPlacesDisponible * (Equilibrage.EmploisAisesParPlace + Equilibrage.EmploisMoyensParPlace);
        if (emplois > 0) liste.Add(new Picto("Hammer", emplois.ToString(), UiRuntime.Gris));

        if (a.Pollution > 0) liste.Add(new Picto("Cloud", "+" + a.Pollution, UiRuntime.Rouge));
        else if (a.Pollution < 0) liste.Add(new Picto("Cloud", "−" + (-a.Pollution), UiRuntime.Vert));
        int nuisance = Ville.RayonDeNuisance(a);
        if (nuisance > 0) liste.Add(new Picto("SmileyUnhappy", nuisance.ToString(), UiRuntime.Rouge));
        int agrement = Ville.RayonDAgrement(a);
        if (agrement > 0) liste.Add(new Picto("SmileyHappy", agrement.ToString(), UiRuntime.Vert));
        if (liste.Count > 3) liste.RemoveRange(3, liste.Count - 3);
        return liste;
    }

    public static string NomClasse(ClasseSocial c)
    {
        return c == ClasseSocial.aisee ? "aisée" : c == ClasseSocial.moyenne ? "moyenne" : "ouvrière";
    }

    static string Emplois(int aises, int moyens, int ouvriers)
    {
        List<string> parts = new List<string>();
        if (ouvriers > 0) parts.Add(ouvriers + " ouvriers");
        if (moyens > 0) parts.Add(moyens + " classe moyenne");
        if (aises > 0) parts.Add(aises + " aisés");
        return (aises + moyens + ouvriers) + " emplois (" + string.Join(", ", parts.ToArray()) + ")";
    }

    /// <summary>Ce que le bâtiment apporte, en une ou deux lignes.</summary>
    public static string Apport(Amenagement a)
    {
        Logement l = a as Logement;
        if (l != null) return "Loge " + l.CapaciteMax + " habitants de la classe " + NomClasse(l.Classe) + ".";
        Primaire p = a as Primaire;
        if (p != null) return "Produit jusqu'à " + Texte.Nombre(p.ProductionMax) + " de nourriture (1 par habitant), moitié moins sans personnel, et moins encore si la ville manque d'eau.\n" + Emplois(p.NbrEmployeMaxAise, p.NbrEmployeMaxMoyenne, p.NbrEmployeMaxOuvriere) + ".";
        CompagnieEau eau = a as CompagnieEau;
        if (eau != null) return "Produit jusqu'à " + Texte.Nombre(eau.ProductionMax) + " d'eau, de quoi servir " + Texte.Nombre(eau.ProductionMax / Equilibrage.EauParHabitant) + " habitants.\n" + Emplois(eau.NbrEmployeMaxAise, eau.NbrEmployeMaxMoyenne, eau.NbrEmployeMaxOuvriere) + ".";
        CompagnieElectricite elec = a as CompagnieElectricite;
        if (elec is FermeSolaire) return "Produit " + Texte.Nombre(elec.ProductionMax) + " d'électricité par tous les temps, sans vent ni équipe à attendre, de quoi servir " + Texte.Nombre(elec.ProductionMax / Equilibrage.EnergieParHabitant) + " habitants. Ne pollue pas.\n" + Emplois(elec.NbrEmployeMaxAise, elec.NbrEmployeMaxMoyenne, elec.NbrEmployeMaxOuvriere) + ".";
        if (elec != null) return (elec.Pollution > 0 ? "Produit " + Texte.Nombre(elec.ProductionMax) + " d'électricité à plein effectif (moitié moins sans personnel)" : "Produit de " + Texte.Nombre(elec.ProductionMax * Equilibrage.ProductionEolienneMin) + " à " + Texte.Nombre(elec.ProductionMax) + " d'électricité selon le vent") + ", de quoi servir " + Texte.Nombre(elec.ProductionMax / Equilibrage.EnergieParHabitant) + " habitants.\n" + Emplois(elec.NbrEmployeMaxAise, elec.NbrEmployeMaxMoyenne, elec.NbrEmployeMaxOuvriere) + ".";
        Commercant com = a as Commercant;
        if (com is MarcheCouvert) return "Débouché des fermes : la nourriture produite en ville se vend " + System.Math.Round(Equilibrage.PrimeDuMarcheSurLaNourriture * 100f) + " % plus cher aux habitants (un seul marché suffit pour cela).\n" + Emplois(com.NbrEmployeMaxAise, com.NbrEmployeMaxMoyenne, com.NbrEmployeMaxOuvriere) + ". C'est aussi un commerce.";
        if (com != null) return Emplois(com.NbrEmployeMaxAise, com.NbrEmployeMaxMoyenne, com.NbrEmployeMaxOuvriere) + ".\nVend aux habitants : la ville touche une part des ventes.";
        Entreprise e = a as Entreprise;
        if (e != null) return Emplois(e.NbrEmployeMaxAise, e.NbrEmployeMaxMoyenne, e.NbrEmployeMaxOuvriere) + ".\nPaie l'impôt sur les entreprises.";
        Bureau b = a as Bureau;
        if (b != null) return b.MaxPlacesDisponible + " places louées à des entreprises : jusqu'à " + (b.MaxPlacesDisponible * Equilibrage.EmploisAisesParPlace) + " emplois aisés et " + (b.MaxPlacesDisponible * Equilibrage.EmploisMoyensParPlace) + " de classe moyenne.\nSe remplit si la ville est heureuse et peu taxée.";
        Culture c = a as Culture;
        if (c is Mediatheque) return "Culture +" + c.NiveauCulture + " (1 point couvre " + Equilibrage.HabitantsParPointDeCulture + " habitants).\nLa classe moyenne y gagne " + Equilibrage.BonheurMediatheque + " points de bonheur (une seule médiathèque suffit pour cela).";
        if (c != null) return "Culture +" + c.NiveauCulture + " (1 point couvre " + Equilibrage.HabitantsParPointDeCulture + " habitants).";
        Tourisme t = a as Tourisme;
        if (t is GareFerroviaire) return "Raccorde la ville au train : par la route seule, " + Equilibrage.ArriveesMaxParLaRoute + " habitants au plus s'installent chaque mois ; chaque gare reliée en laisse venir <b>" + Equilibrage.ArriveesMaxParGare + " de plus</b> et attire <b>+" + System.Math.Round(Equilibrage.ArriveesParGare * 100f) + " % de candidats</b> (" + Equilibrage.GaresComptees + " gares comptent au plus).\nAttractivité +" + t.ImpactTourisme + ". Elle se pose contre la voie ferrée, au bord est de la carte.";
        if (t is Aeroport) return "Laisse venir <b>" + Equilibrage.ArriveesMaxAvecAeroport + " habitants de plus</b> chaque mois (la route seule en amène " + Equilibrage.ArriveesMaxParLaRoute + " au plus) et attire <b>+" + System.Math.Round(Equilibrage.ArriveesAvecAeroport * 100f) + " % de candidats</b>. Attractivité +" + t.ImpactTourisme + ". Un seul par ville : il lui faut une grande parcelle, loin des logements.";
        if (t is Hotel) return "Attractivité +" + t.ImpactTourisme + " et recettes touristiques.\nFait profiter des événements : un festival donne +" + Equilibrage.AttractiviteFestivalAvecHotel + " d'attractivité au lieu de +" + Equilibrage.AttractiviteFestival + ", une visite officielle réussie rapporte " + System.Math.Round((Equilibrage.PrimeVisiteAvecHotel - 1f) * 100f) + " % de plus.";
        if (t != null) return "Attractivité +" + t.ImpactTourisme + " (1 point couvre " + Equilibrage.HabitantsParPointDeTourisme + " habitants) et recettes touristiques.";
        if (a is BatimentAdministratif) return "Sans mairie, la ville plafonne à " + Texte.Nombre(Equilibrage.PopulationMaxSansMairie) + " habitants.";
        if (a is Caserne) return "Contient les incendies : " + System.Math.Round((1f - Equilibrage.DegatsIncendieAvecCaserne) * 100f) + " % de dégâts en moins, et le moral ne baisse pas.";
        if (a is Hopital) return "Santé : +" + Equilibrage.BonheurHopital + " de bonheur pour tous. Pendant une canicule, le moral ne baisse pas (sans hôpital : -" + Equilibrage.MoralPerduCanicule + ").";
        if (a is GareRoutiere) return "Les cars retirent " + System.Math.Round(Equilibrage.TraficRetireParLaGare * 100f) + " % des véhicules de toutes les routes : moins d'embouteillages.";
        if (a is Banque) return "Verse chaque mois " + (Equilibrage.TauxInteretBancaire * 100f).ToString("0.##") + " % de la caisse de la ville, dans la limite de " + Texte.Euros(Equilibrage.InteretsBancairesMax) + ".";
        if (a is StationEpuration) return "Rend à la ville " + System.Math.Round(Equilibrage.PartDEauRecyclee * 100f) + " % de l'eau consommée, jusqu'à " + Texte.Nombre(Equilibrage.EauRecycleeMaxParStation) + " par station.";
        if (a is CompagnieTransport) return "Transports en commun : jusqu'à +" + Equilibrage.BonheurTransportMax + " de bonheur, et des recettes de billets.";
        if (a is Route) return "Relie les bâtiments à la sortie de la ville.";
        return "";
    }

    /// <summary>Contreparties d'un bâtiment : ce qu'il consomme et ce qu'il pollue. Chaîne vide s'il n'en a pas.</summary>
    public static string Contreparties(Amenagement a)
    {
        List<string> parts = new List<string>();
        float eau = Ville.EauConsommeePar(a);
        Primaire ferme = a as Primaire;
        // Une ferme pas encore posée ne produit rien : on annonce sa consommation à pleine production.
        if (ferme != null) eau = ferme.ProductionMax * Equilibrage.EauParNourriture;
        CompagnieElectricite centrale = a as CompagnieElectricite;
        if (centrale != null && centrale.Pollution > 0) eau = centrale.ProductionMax / 1000f * Equilibrage.EauParMillierEnergie;
        if (eau > 0) parts.Add(Texte.Nombre(eau) + " d'eau");
        float energie = Ville.EnergieConsommeePar(a);
        if (energie > 0) parts.Add(Texte.Nombre(energie) + " d'électricité");
        string texte = parts.Count > 0 ? "Consomme " + string.Join(" et ", parts.ToArray()) + " par mois." : "";
        if (a.Pollution > 0) texte += (texte == "" ? "" : "\n") + "<color=" + UiRuntime.Hex(UiRuntime.Orange) + ">Pollution +" + a.Pollution + "</color>";
        if (a.Pollution < 0) texte += (texte == "" ? "" : "\n") + "<color=" + UiRuntime.Hex(UiRuntime.Vert) + ">Absorbe " + (-a.Pollution) + " points de pollution.</color>";
        return texte;
    }

    /// <summary>Effet d'un bâtiment sur les logements voisins, en une phrase ; chaîne vide s'il n'en a pas.</summary>
    public static string Zone(Amenagement a)
    {
        string texte = "";
        int nuisance = Ville.RayonDeNuisance(a);
        if (nuisance > 0) texte = "<color=" + UiRuntime.Hex(UiRuntime.Orange) + ">Gêne les logements à moins de " + nuisance + " cases.</color>";
        int agrement = Ville.RayonDAgrement(a);
        if (agrement > 0) texte += (texte == "" ? "" : "\n") + "<color=" + UiRuntime.Hex(UiRuntime.Vert) + ">Valorise les logements à moins de " + agrement + " cases.</color>";
        if (a is Logement) texte = "Son bonheur dépend du voisinage : loin des usines, près des parcs et de la culture.";
        Route r = a as Route;
        if (r != null) texte = "Débit : " + Texte.Nombre(r.Capacite) + " véhicules par mois avant embouteillage. Sur l'eau, c'est un pont : " + Equilibrage.MultiplicateurPont + " fois le prix.";
        return texte;
    }

    public static string NomAgrement(float agrement)
    {
        return agrement >= 25f ? "très recherché" : agrement >= 5f ? "agréable" : agrement > -5f ? "neutre" : agrement > -25f ? "gêné" : "invivable";
    }

    /// <summary>Dans une suite de chiffres, marque le retour à la ligne.</summary>
    static readonly Picto Ligne = new Picto(null, null, Color.clear);

    public static string IconeDeClasse(ClasseSocial c)
    {
        return c == ClasseSocial.aisee ? "ResidenceAise" : c == ClasseSocial.moyenne ? "Home" : "ResidenceOuvriere";
    }

    /// <summary>Emplois offerts à plein effectif, par classe : ouvriers, classe moyenne, aisés.</summary>
    public static void EmploisParClasse(Amenagement a, out int ouvriers, out int moyens, out int aises)
    {
        ouvriers = moyens = aises = 0;
        IEmployable e = a as IEmployable;
        if (e != null) { ouvriers = e.NbrEmployeMaxOuvriere; moyens = e.NbrEmployeMaxMoyenne; aises = e.NbrEmployeMaxAise; }
        Bureau bureau = a as Bureau;
        if (bureau != null) { moyens = bureau.MaxPlacesDisponible * Equilibrage.EmploisMoyensParPlace; aises = bureau.MaxPlacesDisponible * Equilibrage.EmploisAisesParPlace; }
    }

    /// <summary>
    /// Tout ce qu'il faut savoir avant d'acheter, en chiffres à pictogramme : le prix, l'emprise et l'entretien ;
    /// ce que le bâtiment apporte ; ses emplois par classe ; ce qu'il consomme, salit ou change au voisinage.
    /// </summary>
    public static List<Picto> Chiffres(Amenagement a)
    {
        List<Picto> l = new List<Picto>();
        Color encre = UiRuntime.Clair;
        l.Add(new Picto("Coin", Texte.Euros(a.Prix) + (a is Route ? " la case" : ""), UiRuntime.Or));
        if (!(a is Route)) l.Add(new Picto("Map", a.Taille + " × " + a.Taille, encre));
        Batiment bat = a as Batiment;
        if (bat != null) l.Add(new Picto("Wrench", Texte.Euros(bat.CoutMensuel) + " / mois", encre));
        l.Add(Ligne);

        // Ce qu'il apporte.
        Logement logement = a as Logement;
        if (logement != null) l.Add(new Picto(IconeDeClasse(logement.Classe), logement.CapaciteMax + " habitants, classe " + NomClasse(logement.Classe), encre));
        Primaire ferme = a as Primaire;
        if (ferme != null) l.Add(new Picto("Leaf", "+" + Texte.Nombre(ferme.ProductionMax), UiRuntime.Vert));
        CompagnieEau eau = a as CompagnieEau;
        if (eau != null) l.Add(new Picto("Water", "+" + Texte.Nombre(eau.ProductionMax), UiRuntime.Vert));
        CompagnieElectricite elec = a as CompagnieElectricite;
        if (elec != null) l.Add(new Picto("Energy", "+" + Texte.Nombre(elec.ProductionMax), UiRuntime.Vert));
        Culture culture = a as Culture;
        if (culture != null) l.Add(new Picto("Culture", "+" + culture.NiveauCulture, UiRuntime.Vert));
        Tourisme tourisme = a as Tourisme;
        if (tourisme != null) l.Add(new Picto("Tourisme", "+" + tourisme.ImpactTourisme, UiRuntime.Vert));
        int agrement = Ville.RayonDAgrement(a);
        if (agrement > 0) l.Add(new Picto("SmileyHappy", agrement + " cases", UiRuntime.Vert));
        if (a.Pollution < 0) l.Add(new Picto("Cloud", "−" + (-a.Pollution), UiRuntime.Vert));
        Route route = a as Route;
        if (route != null) l.Add(new Picto("Transport", Texte.Nombre(route.Capacite) + " véhicules / mois", encre));
        l.Add(Ligne);

        // Ses emplois, classe par classe.
        int ouvriers, moyens, aises;
        EmploisParClasse(a, out ouvriers, out moyens, out aises);
        if (ouvriers + moyens + aises > 0)
        {
            l.Add(new Picto("Hammer", "", encre));
            if (ouvriers > 0) l.Add(new Picto("ResidenceOuvriere", ouvriers.ToString(), encre));
            if (moyens > 0) l.Add(new Picto("Home", moyens.ToString(), encre));
            if (aises > 0) l.Add(new Picto("ResidenceAise", aises.ToString(), encre));
            l.Add(Ligne);
        }

        // Ce qu'il coûte à la ville.
        float soif = Ville.EauConsommeePar(a);
        if (ferme != null) soif = ferme.ProductionMax * Equilibrage.EauParNourriture;
        if (elec != null && elec.Pollution > 0) soif = elec.ProductionMax / 1000f * Equilibrage.EauParMillierEnergie;
        float courant = Ville.EnergieConsommeePar(a);
        if (courant > 0) l.Add(new Picto("Energy", "−" + Texte.Nombre(courant), UiRuntime.Rouge));
        if (soif > 0) l.Add(new Picto("Water", "−" + Texte.Nombre(soif), UiRuntime.Rouge));
        if (a.Pollution > 0) l.Add(new Picto("Cloud", "+" + a.Pollution, UiRuntime.Rouge));
        int nuisance = Ville.RayonDeNuisance(a);
        if (nuisance > 0) l.Add(new Picto("SmileyUnhappy", nuisance + " cases", UiRuntime.Rouge));
        return l;
    }

    /// <summary>Ce qu'un bâtiment a de particulier, en une ligne ; chaîne vide pour un bâtiment ordinaire.</summary>
    public static string Note(Amenagement a)
    {
        string note = "";
        if (a is Bureau) note = "Se remplit si la ville est heureuse et peu taxée.";
        else if (a is MarcheCouvert) note = "La nourriture de la ville se vend " + System.Math.Round(Equilibrage.PrimeDuMarcheSurLaNourriture * 100f) + " % plus cher. Un seul marché compte.";
        else if (a is Mediatheque) note = "Classe moyenne : +" + Equilibrage.BonheurMediatheque + " de bonheur. Une seule compte.";
        else if (a is GareFerroviaire) note = "+" + Equilibrage.ArriveesMaxParGare + " arrivées possibles par mois. Se pose contre la voie ferrée, à l'est.";
        else if (a is Aeroport) note = "+" + Equilibrage.ArriveesMaxAvecAeroport + " arrivées possibles par mois. Un seul par ville.";
        else if (a is Hotel) note = "Festivals et visites officielles rapportent davantage.";
        else if (a is BatimentAdministratif) note = "Sans elle, la ville plafonne à " + Texte.Nombre(Equilibrage.PopulationMaxSansMairie) + " habitants. Une seule par ville.";
        else if (a is Caserne) note = "Incendies : " + System.Math.Round((1f - Equilibrage.DegatsIncendieAvecCaserne) * 100f) + " % de dégâts en moins. Une seule par ville.";
        else if (a is Hopital) note = "+" + Equilibrage.BonheurHopital + " de bonheur pour tous ; protège des canicules. Un seul par ville.";
        else if (a is GareRoutiere) note = System.Math.Round(Equilibrage.TraficRetireParLaGare * 100f) + " % de véhicules en moins sur les routes. Une seule par ville.";
        else if (a is Banque) note = "Verse chaque mois " + (Equilibrage.TauxInteretBancaire * 100f).ToString("0.##") + " % de la caisse (" + Texte.Euros(Equilibrage.InteretsBancairesMax) + " au plus). Une seule par ville.";
        else if (a is StationEpuration) note = "Rend à la ville " + System.Math.Round(Equilibrage.PartDEauRecyclee * 100f) + " % de l'eau consommée.";
        else if (a is CompagnieTransport) note = "Jusqu'à +" + Equilibrage.BonheurTransportMax + " de bonheur, et des recettes de billets.";
        else if (a is FermeSolaire) note = "Production constante, par tous les temps.";
        else if (a is CompagnieElectricite && a.Pollution <= 0) note = "Production variable selon le vent.";
        else if (a is Route) note = "Sur l'eau, c'est un pont : " + Equilibrage.MultiplicateurPont + " fois le prix.";
        if (a.Entrees.Length > 1) note += (note == "" ? "" : "\n") + a.Entrees.Length + " entrées : une route devant chacune.";
        return note;
    }

    /// <summary>Titre de l'infobulle d'une carte du menu de construction ; les chiffres suivent, en pictogrammes.</summary>
    public static string Achat(Amenagement a)
    {
        return "<b><size=22>" + a.NomAffiche + "</size></b>";
    }

    /// <summary>État d'un bâtiment posé : ce qu'il fait en ce moment.</summary>
    public static string Etat(Amenagement a)
    {
        StringBuilder sb = new StringBuilder();
        Batiment bat = a as Batiment;
        if (!a.EstConnecte)
            sb.Append("<color=").Append(UiRuntime.Hex(UiRuntime.Rouge)).Append("><b>Non relié.</b> Une route doit passer devant ").Append(a.Entrees.Length > 1 ? "chacune de ses " + a.Entrees.Length + " entrées" : "son entrée").Append(".</color>\n");

        Ville laVille = GameManager.VilleActive;
        if (laVille != null && laVille.LivraisonsParLaRue && a.EstConnecte && Ville.TientUnStock(a))
        {
            string quoi = a is Commercant ? "Stock en rayon" : "Place à l'entrepôt";
            if (laVille.ALArret(a))
                sb.Append("<color=").Append(UiRuntime.Hex(UiRuntime.Rouge)).Append("><b>À l'arrêt :</b> son camion de livraison n'arrive pas.</color>\n");
            else if (laVille.AttendUnCamion(a))
                sb.Append(quoi).Append(" : ").Append(a.Autonomie.ToString("0")).Append(" mois <color=").Append(UiRuntime.Hex(UiRuntime.Orange)).Append(">(camion commandé)</color>\n");
            else
                sb.Append(quoi).Append(" : ").Append(a.Autonomie.ToString("0")).Append(" mois\n");
        }

        if (laVille != null && a.EstConnecte && a.Ponctualite < 0.999f)
        {
            int suivis = 0, retard = 0;
            bool pointe = Pietons.Instance != null && Pietons.Instance.PointageDe(a, out suivis, out retard);
            sb.Append("<color=").Append(UiRuntime.Hex(a.Ponctualite < 0.75f ? UiRuntime.Rouge : UiRuntime.Orange)).Append("><b>Retards ce matin :</b> ")
                .Append(pointe ? retard + " des " + suivis + " personnes suivies" : Texte.Pourcent(100f * (1f - a.Ponctualite)) + " du personnel")
                .Append(", productivité ").Append(Texte.Pourcent(100f * laVille.Productivite(a))).Append(" jusqu'à demain.</color>").Append('\n');
        }

        Logement l = a as Logement;
        Primaire p = a as Primaire;
        CompagnieEau eau = a as CompagnieEau;
        CompagnieElectricite elec = a as CompagnieElectricite;
        Commercant com = a as Commercant;
        Entreprise e = a as Entreprise;
        Bureau b = a as Bureau;
        Culture c = a as Culture;
        Tourisme t = a as Tourisme;
        CompagnieTransport tr = a as CompagnieTransport;

        if (l != null)
        {
            sb.Append("Logement de la classe ").Append(NomClasse(l.Classe)).Append(" : ").Append(l.CapaciteMax).Append(" places\n");
            Color teinte = l.Agrement >= 5f ? UiRuntime.Vert : l.Agrement > -5f ? UiRuntime.Gris : UiRuntime.Rouge;
            sb.Append("Voisinage : <color=").Append(UiRuntime.Hex(teinte)).Append(">").Append(l.Agrement >= 0 ? "+" : "").Append(l.Agrement.ToString("0")).Append(" (").Append(NomAgrement(l.Agrement)).Append(")</color>\n");
            if (laVille != null)
            {
                float ici = laVille.BonheurDuLogement(l);
                sb.Append("Bonheur ici : ").Append(Texte.Pourcent(ici)).Append('\n');
            }
            if (l.Gentrifie)
                sb.Append("<color=").Append(UiRuntime.Hex(UiRuntime.Gris)).Append(">Ancien immeuble ouvrier, embourgeoisé.</color>").Append('\n');
            else if (l.Embourgeoisement > 0 && l.Classe == ClasseSocial.ouvriere)
                sb.Append("<color=").Append(UiRuntime.Hex(UiRuntime.Orange)).Append(">Quartier recherché : s'embourgeoise (").Append(l.Embourgeoisement).Append(" mois sur ").Append(Equilibrage.MoisPourEmbourgeoiser).Append(").</color>").Append('\n');
        }
        if (p != null)
        {
            Ville ville = GameManager.VilleActive;
            sb.Append("Récolte : ").Append(Texte.Nombre(ville.ProductionReelle(p))).Append(" (réglage ").Append(Texte.Nombre(p.NourritureProduite)).Append(", rendement ").Append(Texte.Pourcent(100f * ville.Rendement(p))).Append(")\n");
            sb.Append("Employés : ").Append(p.NbrEmployeActuelAise + p.NbrEmployeActuelMoyenne + p.NbrEmployeActuelOuvriere).Append(" / ").Append(p.NbrEmployeMaxAise + p.NbrEmployeMaxMoyenne + p.NbrEmployeMaxOuvriere).Append("\n");
        }
        if (eau != null) sb.Append("Eau produite : ").Append(Texte.Nombre(eau.EauProduite)).Append(" / ").Append(Texte.Nombre(eau.ProductionMax)).Append("\n");
        if (elec != null)
        {
            Ville ville = GameManager.VilleActive;
            sb.Append("Électricité : ").Append(Texte.Nombre(ville.ProductionReelle(elec))).Append(" sur ").Append(Texte.Nombre(elec.ProductionMax)).Append(" (rendement ").Append(Texte.Pourcent(100f * ville.Rendement(elec))).Append(")\n");
        }
        if (com != null)
        {
            sb.Append("Employés : ").Append(com.NbrEmployeActuelAise + com.NbrEmployeActuelMoyenne + com.NbrEmployeActuelOuvriere).Append(" / ").Append(com.NbrEmployeMaxAise + com.NbrEmployeMaxMoyenne + com.NbrEmployeMaxOuvriere).Append("\n");
            sb.Append("Ventes du mois : ").Append(Texte.Nombre(com.ProduitVendu)).Append(" · prix conseillé ").Append(com.PrixOptimal).Append(" €\n");
        }
        if (e != null) sb.Append("Employés : ").Append(e.NbrEmployeActuelAise + e.NbrEmployeActuelMoyenne + e.NbrEmployeActuelOuvriere).Append(" / ").Append(e.NbrEmployeMaxAise + e.NbrEmployeMaxMoyenne + e.NbrEmployeMaxOuvriere).Append("\n");
        if (b != null) sb.Append("Places louées : ").Append(b.PlacesOccupees).Append(" / ").Append(b.MaxPlacesDisponible).Append(" (").Append(b.EmploisAises + b.EmploisMoyens).Append(" emplois)\n");
        if (c != null) sb.Append("Culture +").Append(c.NiveauCulture).Append("\n");
        if (t != null) sb.Append("Attractivité +").Append(t.ImpactTourisme).Append("\n");
        if (tr != null) sb.Append("Voyageurs du mois : ").Append(Texte.Nombre(tr.Frequentation)).Append("\n");
        if (a is BatimentAdministratif) sb.Append("Lève le plafond de ").Append(Texte.Nombre(Equilibrage.PopulationMaxSansMairie)).Append(" habitants.\n");
        if (a is Caserne) sb.Append(a.EstConnecte ? "Les pompiers veillent : un incendie sera contenu.\n" : "Sans route, les pompiers ne peuvent pas sortir.\n");
        if (GameManager.VilleActive != null && a.EstConnecte)
        {
            Ville v = GameManager.VilleActive;
            if (a is Hopital) sb.Append("Santé : +").Append(Equilibrage.BonheurHopital).Append(" de bonheur pour tous.\n");
            if (a is Hotel) sb.Append("Festivals et visites officielles rapportent davantage.\n");
            if (a is StationEpuration) sb.Append("Eau rendue à la ville ce mois-ci : ").Append(Texte.Nombre(v.EauRecyclee)).Append(" (toutes stations confondues).\n");
            if (a is MarcheCouvert) sb.Append("La nourriture de la ville se vend ").Append(Texte.Euros(v.PrixDeLaNourriture)).Append(" au lieu de ").Append(Texte.Euros(Equilibrage.PrixNourriture)).Append(".\n");
            if (a is GareRoutiere) sb.Append("Les cars retirent ").Append(System.Math.Round(Equilibrage.TraficRetireParLaGare * 100f)).Append(" % des véhicules des routes.\n");
            if (a is Mediatheque) sb.Append("La classe moyenne y gagne ").Append(Equilibrage.BonheurMediatheque).Append(" points de bonheur.\n");
            if (a is Banque) sb.Append("Intérêts du mois : ").Append(Texte.Euros(v.InteretsBancaires)).Append(" (plafond ").Append(Texte.Euros(Equilibrage.InteretsBancairesMax)).Append(").\n");
        }
        string contreparties = Contreparties(a);
        if (contreparties != "") sb.Append(contreparties).Append("\n");
        if (bat != null) sb.Append("<color=").Append(UiRuntime.Hex(UiRuntime.Gris)).Append(">Entretien : ").Append(Texte.Euros(bat.CoutMensuel)).Append(" / mois</color>");
        return sb.ToString().TrimEnd('\n');
    }

    /// <summary>Un réglage du bâtiment que le joueur peut modifier avec un curseur.</summary>
    public class Reglage
    {
        public string Libelle;
        public float Min, Max;
        public bool Entier = true;
        public System.Func<float> Lire;
        public System.Action<float> Ecrire;
    }

    public static List<Reglage> Reglages(Amenagement a)
    {
        List<Reglage> liste = new List<Reglage>();
        Commercant com = a as Commercant;
        if (com != null) liste.Add(new Reglage { Libelle = "Prix de vente", Min = 0, Max = 100, Entier = true, Lire = () => com.PrixVente, Ecrire = v => com.PrixVente = v });
        // L'eau et la nourriture suivent d'elles-mêmes les besoins de la ville (Ville.ProductionAutomatique).
        CompagnieTransport tr = a as CompagnieTransport;
        if (tr != null)
        {
            liste.Add(new Reglage { Libelle = "Nombre de véhicules", Min = 0, Max = 100, Lire = () => tr.NombreTransport, Ecrire = v => tr.NombreTransport = (int)v });
            liste.Add(new Reglage { Libelle = "Places par véhicule", Min = 0, Max = 40, Lire = () => tr.CapaciteTransport, Ecrire = v => tr.CapaciteTransport = (int)v });
            liste.Add(new Reglage { Libelle = "Prix du billet", Min = 0, Max = Equilibrage.PrixTicketMax, Entier = false, Lire = () => tr.PrixTransport, Ecrire = v => tr.PrixTransport = v });
        }
        return liste;
    }
}
