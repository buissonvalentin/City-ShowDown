using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Atelier;

/// <summary>
/// Construit les modèles 3D des bâtiments de services : station d'épuration, marché couvert, gare routière,
/// ferme solaire, médiathèque, hôpital, banque et les deux hôtels, tous dessinés par le code (formes de l'atelier,
/// arbres et véhicules du pack). Chaque modèle devient un prefab ordinaire.
/// Relancer l'outil réécrit maillages, matériaux et prefabs sans changer leurs identifiants.
/// </summary>
public static class FabriqueServices
{
    const string Modeles = "Assets/Modeles";
    const string Materiaux = "Assets/Modeles/Materiaux";
    const string Pack = "Assets/SimplePoly World/Prefab/Urban/Buildings/SimplePoly Buildings/";
    const string Arbres = "Assets/SimplePoly World/Prefab/Natures/Tree/";
    const string Voitures = "Assets/Prefabs/Vehicules/Voitures/";
    /// <summary>Dessus de la dalle de chaque parcelle.</summary>
    const float sol = 0.3f;

    /// <summary>Palette commune : un matériau par nom, partagé par tous ces bâtiments.</summary>
    static readonly Dictionary<string, Color> couleurs = new Dictionary<string, Color>
    {
        { "Beton", new Color(0.62f, 0.62f, 0.63f) },
        { "Bitume", new Color(0.30f, 0.31f, 0.34f) },
        { "Pave", new Color(0.70f, 0.66f, 0.60f) },
        { "Enduit", new Color(0.90f, 0.88f, 0.83f) },
        { "Pierre", new Color(0.88f, 0.85f, 0.78f) },
        { "Brique", new Color(0.70f, 0.27f, 0.21f) },
        { "Bois", new Color(0.62f, 0.44f, 0.28f) },
        { "Toit", new Color(0.33f, 0.35f, 0.40f) },
        { "Tuile", new Color(0.72f, 0.36f, 0.25f) },
        { "Vitre", new Color(0.42f, 0.55f, 0.66f) },
        { "Sombre", new Color(0.20f, 0.20f, 0.23f) },
        { "Metal", new Color(0.55f, 0.57f, 0.60f) },
        { "Fonte", new Color(0.20f, 0.36f, 0.30f) },
        { "Bassin", new Color(0.30f, 0.52f, 0.66f) },
        { "Vase", new Color(0.45f, 0.42f, 0.30f) },
        { "Herbe", new Color(0.47f, 0.62f, 0.35f) },
        { "Haie", new Color(0.28f, 0.45f, 0.25f) },
        { "Gravier", new Color(0.72f, 0.70f, 0.64f) },
        { "Panneau", new Color(0.12f, 0.18f, 0.36f) },
        { "Jaune", new Color(0.88f, 0.74f, 0.26f) },
        { "Rouge", new Color(0.80f, 0.16f, 0.13f) },
        { "Blanc", new Color(0.95f, 0.95f, 0.93f) },
        { "Bleu", new Color(0.20f, 0.38f, 0.62f) },
        { "Orange", new Color(0.90f, 0.52f, 0.18f) },
        { "Vert", new Color(0.40f, 0.62f, 0.30f) },
        { "Creme", new Color(0.93f, 0.88f, 0.72f) },
        { "TuileOrange", new Color(0.82f, 0.43f, 0.27f) },
        { "Ocre", new Color(0.91f, 0.82f, 0.64f) },
        { "BoisClair", new Color(0.74f, 0.50f, 0.28f) },
        { "Zinc", new Color(0.44f, 0.54f, 0.53f) },
        { "VertEau", new Color(0.50f, 0.66f, 0.62f) },
        { "Lin", new Color(0.85f, 0.82f, 0.73f) },
        { "Terre", new Color(0.62f, 0.48f, 0.33f) },
        { "Compost", new Color(0.45f, 0.30f, 0.20f) },
        { "Ardoise", new Color(0.36f, 0.42f, 0.50f) },
        { "PierreChaude", new Color(0.80f, 0.72f, 0.60f) },
        { "Or", new Color(0.80f, 0.62f, 0.22f) },
        { "VertSombre", new Color(0.13f, 0.27f, 0.22f) },
        { "Garde", new Color(0.72f, 0.87f, 0.87f) },
        { "BrunNoir", new Color(0.24f, 0.19f, 0.17f) },
        { "BetonSale", new Color(0.56f, 0.54f, 0.50f) },
        { "Neon", new Color(0.95f, 0.32f, 0.18f) },
        { "Paille", new Color(0.74f, 0.62f, 0.36f) },
        { "Rouille", new Color(0.72f, 0.36f, 0.16f) },
    };

    /// <summary>Dessine un modèle, y ajoute ses éléments du pack, et l'enregistre comme prefab.</summary>
    static void Fabriquer(string dossier, string cheminPrefab, string nomCatalogue, int taille, int niveau, Type type, System.Action dessin, System.Action<Transform> ajouts = null)
    {
        Commencer();
        dessin();
        int sommets;
        GameObject racine = Assembler(dossier, Modeles + "/" + dossier, Materiaux, couleurs, out sommets);
        if (ajouts != null) ajouts(racine.transform);
        Enregistrer(racine, cheminPrefab, nomCatalogue, taille, niveau, type, sommets);
    }

    [MenuItem("City ShowDown/Construire les modèles des services")]
    public static void Construire()
    {
        Fabriquer("StationEpuration", "Assets/Prefabs/Tertiaire/Administratif/StationEpuration.prefab", "Station d'épuration", 3, 1, Type.BatimentAdministartif, DessinerLaStation, PlanterAutourDeLaStation);
        Fabriquer("MarcheCouvert", "Assets/Prefabs/Secondaire/Commerce/MarcheCouvert.prefab", "Marché couvert", 2, 1, Type.Commercant, DessinerLeMarche);
        Fabriquer("GareRoutiere", "Assets/Prefabs/Tertiaire/Administratif/GareRoutiere.prefab", "Gare routière", 3, 2, Type.BatimentAdministartif, DessinerLaGare, GarerLesCars);
        Fabriquer("FermeSolaire", "Assets/Prefabs/Secondaire/CompagnieElectricite/FermeSolaire.prefab", "Ferme solaire", 4, 1, Type.CompagnieElectricite, DessinerLaFermeSolaire, PlanterAutourDesPanneaux);
        Fabriquer("Mediatheque", "Assets/Prefabs/Tertiaire/Culture/Mediatheque.prefab", "Médiathèque", 2, 2, Type.Culture, DessinerLaMediatheque, PlanterDevantLaMediatheque);
        Fabriquer("Hopital", "Assets/Prefabs/Tertiaire/Administratif/Hopital.prefab", "Hôpital", 3, 2, Type.BatimentAdministartif, DessinerLHopital, InstallerLHopital);
        Fabriquer("Hotel", "Assets/Prefabs/Tertiaire/Tourisme/Hotel.prefab", "Palace Hôtel", 3, 2, Type.Tourisme, DessinerLePalace, PlanterLePalace);
        Fabriquer("TapageHotel", "Assets/Prefabs/Tertiaire/Tourisme/TapageHotel.prefab", "Tapage Hôtel", 2, 1, Type.Tourisme, DessinerLeTapage, InstallerLeTapage);
        Fabriquer("Banque", "Assets/Prefabs/Tertiaire/Administratif/Banque.prefab", "Banque", 2, 2, Type.BatimentAdministartif, DessinerLaBanque);
    }

    /// <summary>Tout ce que le code dessine : la caserne, puis les services.</summary>
    public static void ToutConstruire()
    {
        FabriqueCaserne.Construire();
        Construire();
    }

    #region Mobilier commun

    static void Lampadaire(float x, float z, float versX, float versZ)
    {
        Cylindre("Sombre", x, sol, z, 0.1f, 5.2f, 6);
        Pose("Sombre", x + versX * 0.6f, sol + 5.1f, z + versZ * 0.6f, 0.2f + Mathf.Abs(versX) * 1.2f, 0.12f, 0.2f + Mathf.Abs(versZ) * 1.2f);
        Pose("Jaune", x + versX * 1.1f, sol + 4.98f, z + versZ * 1.1f, 0.4f, 0.12f, 0.4f);
    }

    /// <summary>Un banc de bois à dossier ; « face » dit de quel côté on s'assoit (0 : vers la rue).</summary>
    static void Banc(float x, float z, float face = 0f)
    {
        Repere(x, z, face);
        Pose("Sombre", -0.8f, sol, 0f, 0.12f, 0.42f, 0.5f);
        Pose("Sombre", 0.8f, sol, 0f, 0.12f, 0.42f, 0.5f);
        Pose("Bois", 0f, sol + 0.4f, 0f, 2.0f, 0.09f, 0.55f);
        Pose("Bois", 0f, sol + 0.62f, 0.26f, 2.0f, 0.4f, 0.08f);
        RepereNormal();
    }

    /// <summary>Une jardinière de pierre, sa terre, ses fleurs.</summary>
    static void Jardiniere(float x, float z, float largeur, float profondeur, string fleurs)
    {
        Pose("Pierre", x, sol, z, largeur, 0.45f, profondeur);
        Pose("Haie", x, sol + 0.45f, z, largeur - 0.25f, 0.3f, profondeur - 0.25f);
        for (float dx = -largeur / 2f + 0.5f; dx <= largeur / 2f - 0.4f; dx += 0.8f)
            Pose(fleurs, x + dx, sol + 0.75f, z, 0.35f, 0.2f, Mathf.Min(0.35f, profondeur - 0.4f));
    }

    static void Pot(float x, float z)
    {
        Cylindre("TuileOrange", x, sol, z, 0.3f, 0.5f, 8);
        Cylindre("Haie", x, sol + 0.5f, z, 0.36f, 0.45f, 7);
    }

    static void Poubelle(float x, float z)
    {
        Cylindre("Fonte", x, sol, z, 0.27f, 0.85f, 8);
        Cylindre("Sombre", x, sol + 0.85f, z, 0.3f, 0.07f, 8);
    }

    static void Potelet(float x, float z)
    {
        Cylindre("Sombre", x, sol, z, 0.08f, 0.85f, 6);
    }

    static void Arbre(Transform racine, string essence, float taille, float x, float z, float cap = 0f)
    {
        AjouterModele(racine, Arbres + "SPW_Natures_" + essence + ".prefab", essence + " " + x + " " + z, taille, new Vector3(x, sol, z), cap);
    }

    /// <summary>Un étal : sa table, ses cageots, et un auvent de toile qui descend vers le chaland (local z négatif).</summary>
    static void Etal(float x, float z, float cap, string toile, int premierCageot)
    {
        string[] cageots = { "Orange", "Vert", "Rouge", "Jaune" };
        Repere(x, z, cap);
        Pose("Bois", 0f, sol, 0f, 2.6f, 0.85f, 1.1f);
        for (int i = 0; i < 3; i++)
            Pose(cageots[(premierCageot + i) % 4], -0.85f + i * 0.85f, sol + 0.85f, -0.05f, 0.7f, 0.28f + 0.06f * (i % 2), 0.8f);
        foreach (float dx in new[] { -1.4f, 1.4f })
        {
            Pose("Bois", dx, sol, -0.95f, 0.09f, 2.05f, 0.09f);
            Pose("Bois", dx, sol, 0.95f, 0.09f, 2.6f, 0.09f);
        }
        Incline(toile, "Bois", 0f, 0f, 3.1f, 2.3f, sol + 2.05f, sol + 2.62f);
        Pose(toile, 0f, sol + 1.82f, -1.15f, 3.1f, 0.24f, 0.05f);
        RepereNormal();
    }

    #endregion

    #region Station d'épuration (3 × 3 cases)

    static void Clarificateur(float x, float z, float r)
    {
        Cylindre("Beton", x, sol, z, r, 1.0f, 20);
        Cylindre("Bassin", x, sol + 1.0f, z, r - 0.35f, 0.04f, 20);
        Cylindre("Metal", x, sol + 1.0f, z, 0.45f, 0.75f, 8);
    }

    static void DessinerLaStation()
    {
        Pose("Herbe", 0f, 0f, 0f, 25.8f, sol, 25.8f);

        // Le chemin de service : il entre par la droite, puis longe l'arrière jusqu'aux cuves.
        Pose("Gravier", 10.4f, sol, -4.0f, 3.8f, 0.04f, 17.8f);
        Pose("Gravier", 6.65f, sol, 5.0f, 11.3f, 0.04f, 3.6f);

        // Quatre clarificateurs en losange, et deux passerelles en croix au-dessus.
        const float cx = -2.6f, cz = -3.1f, r = 3.2f;
        Clarificateur(cx - 5.6f, cz, r);
        Clarificateur(cx + 5.6f, cz, r);
        Clarificateur(cx, cz - 5.2f, r);
        Clarificateur(cx, cz + 5.2f, r);
        Pose("Beton", cx, sol, cz, 1.0f, 1.5f, 1.0f);
        Pose("Metal", cx, sol + 1.5f, cz, 11.8f, 0.1f, 0.8f);
        Pose("Metal", cx, sol + 1.5f, cz, 0.8f, 0.1f, 11.0f);
        foreach (float c in new[] { -0.4f, 0.4f })
        {
            Pose("Jaune", cx, sol + 2.35f, cz + c, 11.8f, 0.06f, 0.06f);
            Pose("Jaune", cx + c, sol + 2.35f, cz, 0.06f, 0.06f, 11.0f);
            for (float d = -5.6f; d <= 5.7f; d += 2.24f)
            {
                Pose("Jaune", cx + d, sol + 1.6f, cz + c, 0.06f, 0.75f, 0.06f);
                if (Mathf.Abs(d) < 5.3f) Pose("Jaune", cx + c, sol + 1.6f, cz + d, 0.06f, 0.75f, 0.06f);
            }
        }

        // La halle des pompes : bardage clair, toit de tôle à deux pans, grande porte.
        Pose("Beton", -6.0f, sol, 9.4f, 11.15f, 0.4f, 5.35f);
        Pose("Enduit", -6.0f, sol, 9.4f, 11f, 4.2f, 5.2f);
        Toit("Metal", "Enduit", -6.0f, sol + 4.2f, 9.4f, 11f, 5.2f, 1.6f);
        Pose("Toit", -6.0f, sol + 5.75f, 9.4f, 11.9f, 0.14f, 0.3f);
        Pose("Bleu", -6.0f, sol + 3.55f, 6.78f, 11f, 0.4f, 0.06f);
        Repere(-6.0f, 6.8f, 0f);
        Fenetre(-2.9f, sol + 1.9f, 0f, 3.8f, 1.1f, "Sombre", null, 0);
        Pose("Metal", 3.3f, sol, -0.05f, 2.8f, 3.1f, 0.1f);
        foreach (float y in new[] { 0.8f, 1.6f, 2.4f })
            Pose("Sombre", 3.3f, sol + y, -0.08f, 2.8f, 0.05f, 0.06f);
        Pose("Bleu", 0.7f, sol, -0.05f, 0.95f, 2.15f, 0.1f);
        Repere(-0.5f, 9.4f, -90f);
        Fenetre(0f, sol + 1.6f, 0f, 2.2f, 1.2f, "Sombre", null, 0);
        RepereNormal();

        // Le local de commande, à toit plat, avec son garde-corps.
        Pose("Enduit", -10.2f, sol, 4.9f, 4.4f, 3.0f, 3.8f);
        Pose("Beton", -10.2f, sol + 3.0f, 4.9f, 4.6f, 0.3f, 4.0f);
        Pose("Toit", -10.2f, sol + 3.3f, 4.9f, 4.0f, 0.04f, 3.4f);
        foreach (float c in new[] { -2.2f, 2.2f })
            Pose("Jaune", -10.2f + c, sol + 4.0f, 4.9f, 0.05f, 0.05f, 3.9f);
        Pose("Jaune", -10.2f, sol + 4.0f, 3.0f, 4.4f, 0.05f, 0.05f);
        foreach (float c in new[] { -2.2f, 0f, 2.2f })
            Pose("Jaune", -10.2f + c, sol + 3.3f, 3.0f, 0.05f, 0.7f, 0.05f);
        Repere(-10.2f, 3.0f, 0f);
        Pose("Sombre", -0.9f, sol, -0.05f, 1.0f, 2.1f, 0.1f);
        Fenetre(0.9f, sol + 1.1f, 0f, 1.3f, 1.2f, "Sombre", null, 0);
        Repere(-8.0f, 4.9f, -90f);
        Fenetre(0f, sol + 1.1f, 0f, 1.6f, 1.2f, "Sombre", null, 0);
        RepereNormal();

        // Deux cuves à boues, leur échelle, leur tuyauterie.
        foreach (float x in new[] { 3.4f, 7.6f })
        {
            Pose("Beton", x, sol, 9.9f, 4.2f, 0.25f, 4.2f);
            Cylindre("Blanc", x, sol + 0.25f, 9.9f, 1.9f, 6.0f, 14);
            foreach (float y in new[] { 2.2f, 4.2f })
                Cylindre("Metal", x, sol + y, 9.9f, 1.94f, 0.14f, 14);
            Cone("Metal", x, sol + 6.25f, 9.9f, 1.98f, 0.7f, 14);
            Cylindre("Rouge", x, sol + 6.85f, 9.9f, 0.32f, 0.25f, 8);
            Pose("Sombre", x, sol + 0.25f, 7.96f, 0.5f, 6.0f, 0.08f);
        }
        Pose("Fonte", 5.5f, sol + 1.0f, 9.9f, 1.0f, 0.4f, 0.4f);
        Pose("Fonte", 5.5f, sol + 3.0f, 9.9f, 1.0f, 0.3f, 0.3f);
        Pose("Fonte", -2.6f, sol, 6.0f, 0.5f, 0.5f, 1.8f);
        Pose("Fonte", 1.4f, sol, 9.9f, 0.5f, 0.5f, 0.5f);
        Pose("Fonte", 0.5f, sol, 9.9f, 2.2f, 0.4f, 0.4f);

        // Les tas de compost, quelques palettes.
        Cone("Compost", 11.2f, sol, 10.6f, 1.5f, 1.3f, 7);
        Cone("Compost", 11.4f, sol, 8.2f, 1.0f, 0.9f, 6);
        Pose("Bois", 9.9f, sol, 7.6f, 1.2f, 0.3f, 1.0f);
        Pose("Bois", 9.9f, sol + 0.3f, 7.7f, 1.2f, 0.3f, 1.0f);

        // Muret de pierre sur la rue, deux piliers au portail.
        Pose("Pierre", -2.35f, sol, -12.6f, 21.1f, 0.7f, 0.3f);
        Pose("Pierre", 8.3f, sol, -12.6f, 0.5f, 1.4f, 0.5f);
        Pose("Pierre", 12.5f, sol, -12.6f, 0.5f, 1.4f, 0.5f);
        Pose("Bleu", 7.2f, sol + 0.9f, -12.78f, 1.4f, 0.8f, 0.06f);
        Pose("Blanc", 7.2f, sol + 1.1f, -12.82f, 1.0f, 0.2f, 0.04f);
        Lampadaire(8.0f, -10.6f, 1f, 0f);
    }

    static void PlanterAutourDeLaStation(Transform racine)
    {
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Truck Tanker_Color02.prefab", "Citerne", 7.6f, new Vector3(5.6f, sol, 5.0f), 90f);
        Arbre(racine, "Tree_01", 3.0f, -11.3f, -11.2f);
        Arbre(racine, "Tree_02", 2.8f, -11.8f, -8.0f, 40f);
        Arbre(racine, "Tree_03", 2.6f, -7.0f, -11.4f, 80f);
        Arbre(racine, "Tree_01", 2.8f, 2.2f, -11.2f, 130f);
        Arbre(racine, "Tree_02", 2.6f, 6.4f, -9.4f, 20f);
        Arbre(racine, "Tree_03", 2.4f, 7.0f, 1.0f, 60f);
        Arbre(racine, "Tree_02", 2.4f, -11.9f, 0.4f, 200f);
        Arbre(racine, "Tree_01", 2.6f, 11.8f, 12.0f, 10f);
        Arbre(racine, "Tree_Fir_01", 2.0f, -12.0f, 11.6f);
        Arbre(racine, "Bush_01", 1.4f, -5.4f, -11.8f);
        Arbre(racine, "Bush_01", 1.2f, -0.6f, -11.9f, 70f);
        Arbre(racine, "Bush_01", 1.3f, 6.9f, -5.6f, 30f);
        Arbre(racine, "Bush_01", 1.2f, -6.6f, 3.6f, 110f);
        Arbre(racine, "Bush_01", 1.2f, 0.9f, 7.9f, 150f);
    }

    #endregion

    #region Marché couvert (2 × 2 cases)

    static void DessinerLeMarche()
    {
        Pose("Pave", 0f, 0f, 0f, 17.2f, sol, 17.2f);
        // La halle occupe le fond et la gauche ; devant, un parvis ; à droite, une ruelle d'étals.
        const float cx = -0.8f, cz = 2.1f, l = 11.6f, p = 11.4f;
        float gauche = cx - l / 2f, droite = cx + l / 2f, avant = cz - p / 2f, arriere = cz + p / 2f;

        // Soubassement de brique, cloisons de fonte verte au-dessus, piliers de brique.
        Pose("Brique", cx, sol, cz, l, 1.5f, p);
        Pose("Pierre", cx, sol + 1.5f, cz, l + 0.15f, 0.14f, p + 0.15f);
        Pose("VertEau", cx, sol + 1.64f, cz, l - 0.2f, 2.66f, p - 0.2f);
        Pose("VertEau", cx, sol + 4.3f, cz, l + 0.2f, 0.22f, p + 0.2f);
        float[] xs = { gauche, -3.8f, 2.2f, droite };
        float[] zs = { avant, avant + 3.8f, avant + 7.6f, arriere };
        foreach (float x in xs)
        {
            Pose("Brique", x, sol, avant, 0.5f, 4.3f, 0.5f);
            Pose("Brique", x, sol, arriere, 0.5f, 4.3f, 0.5f);
        }
        foreach (float z in zs)
        {
            Pose("Brique", gauche, sol, z, 0.5f, 4.3f, 0.5f);
            Pose("Brique", droite, sol, z, 0.5f, 4.3f, 0.5f);
        }
        foreach (float x in new[] { gauche, droite })
            foreach (float z in new[] { avant, arriere })
                Pyramide("Fonte", x, sol + 4.52f, z, 0.4f, 0.8f);

        // Les travées : une arche de persiennes claires dans chaque, sur les trois côtés et aux angles de la façade.
        System.Action<float, float> persienne = (u, largeur) =>
        {
            Arche("Lin", u, sol + 1.78f, 0.06f, largeur, 2.4f);
            for (int k = 0; k < 3; k++)
                Pose("VertEau", u, sol + 2.05f + k * 0.42f, 0.05f, largeur, 0.06f, 0.06f);
        };
        Repere(gauche, cz, 90f);
        foreach (float u in new[] { -3.8f, 0f, 3.8f }) persienne(u, 2.9f);
        Repere(droite, cz, -90f);
        foreach (float u in new[] { -3.8f, 0f, 3.8f }) persienne(u, 2.9f);
        Repere(cx, arriere, 180f);
        persienne(-4.4f, 2.2f); persienne(0f, 4.4f); persienne(4.4f, 2.2f);
        Repere(cx, avant, 0f);
        persienne(-4.4f, 2.2f); persienne(4.4f, 2.2f);

        // Le pignon de la nef, sur la rue : grande verrière en plein cintre, grille d'entrée.
        Pose("VertEau", 0f, sol + 1.64f, 0.02f, 5.6f, 5.1f, 0.1f);
        Arche("Fonte", 0f, sol + 2.75f, -0.07f, 4.9f, 4.95f, 12);
        Arche("Vitre", 0f, sol + 2.9f, -0.1f, 4.4f, 4.6f, 12);
        Pose("Fonte", 0f, sol + 2.9f, -0.13f, 0.1f, 4.6f, 0.06f);
        foreach (float u in new[] { -1.1f, 1.1f })
            Pose("Fonte", u, sol + 2.9f, -0.13f, 0.1f, 4.3f, 0.06f);
        Pose("Fonte", 0f, sol + 5.25f, -0.13f, 4.4f, 0.1f, 0.06f);
        Pose("Fonte", 0f, sol + 4.1f, -0.13f, 4.4f, 0.07f, 0.06f);
        Pose("Fonte", 0f, sol, -0.06f, 3.1f, 2.75f, 0.1f);
        Pose("Sombre", 0f, sol, -0.1f, 2.7f, 2.55f, 0.1f);
        foreach (float u in new[] { -0.9f, 0f, 0.9f })
            Pose("Fonte", u, sol, -0.14f, 0.06f, 2.55f, 0.06f);
        Pose("Creme", 0f, sol + 2.5f, -0.2f, 3.3f, 0.34f, 0.08f);
        RepereNormal();
        foreach (float x in new[] { -3.8f, 2.2f })
            Pose("Brique", x, sol + 4.3f, avant, 0.5f, 2.3f, 0.5f);

        // Bas-côtés sous leur toit en pente ; au-dessus, la nef, sa bande de vitres et son grand toit.
        Repere(gauche + 1.4f, cz, 90f);
        Incline("Lin", "VertEau", 0f, 0f, p + 0.5f, 3.1f, sol + 4.5f, sol + 5.05f);
        Repere(droite - 1.4f, cz, -90f);
        Incline("Lin", "VertEau", 0f, 0f, p + 0.5f, 3.1f, sol + 4.5f, sol + 5.05f);
        RepereNormal();
        Pose("VertEau", cx, sol + 4.5f, cz, 6.0f, 0.55f, p);
        Pose("Vitre", cx, sol + 5.05f, cz, 5.9f, 1.25f, p - 0.1f);
        for (float z = avant; z <= arriere + 0.05f; z += 1.9f)
            foreach (float x in new[] { -3.8f, 2.2f })
                Pose("VertEau", x, sol + 5.05f, z, 0.16f, 1.25f, 0.16f);
        Pose("VertEau", cx, sol + 6.3f, cz, 6.2f, 0.3f, p + 0.2f);
        Toit("Lin", "VertEau", cx, sol + 6.6f, cz, 6.0f, p, 2.0f, true, 0.35f);
        Pose("Fonte", cx, sol + 8.5f, cz, 0.3f, 0.22f, p + 0.8f);
        Pyramide("Fonte", cx, sol + 8.72f, avant - 0.3f, 0.3f, 0.9f);
        Pyramide("Fonte", cx, sol + 8.72f, arriere + 0.3f, 0.3f, 0.9f);

        // Les étals : deux dans la ruelle, deux sur le parvis ; ardoise, jardinières, lampadaire, potelets.
        Etal(6.9f, 0.4f, -90f, "Orange", 0);
        Etal(6.9f, 4.9f, -90f, "Orange", 2);
        Etal(4.6f, -6.3f, 0f, "Orange", 1);
        Etal(-5.6f, -6.1f, 0f, "Creme", 3);
        Pose("Sombre", 1.5f, sol, -4.3f, 0.6f, 0.95f, 0.12f);
        Pose("Creme", 1.5f, sol + 0.3f, -4.37f, 0.4f, 0.5f, 0.02f);
        Jardiniere(-3.3f, -4.2f, 1.3f, 0.6f, "Rouge");
        Pot(1.7f, -3.95f);
        Lampadaire(-8.0f, -7.8f, 1f, 0f);
        Poubelle(-2.9f, -7.6f);
        for (float x = -6.6f; x <= 8.1f; x += 2.1f)
            if (Mathf.Abs(x - cx) > 1.4f) Potelet(x, -8.25f);
    }

    #endregion

    #region Gare routière (3 × 3 cases)

    static void DessinerLaGare()
    {
        Pose("Pave", 0f, 0f, 0f, 25.8f, sol, 25.8f);

        // La voie des cars, le long de la rue : deux arrêts de part et d'autre du passage piéton.
        Pose("Bitume", 0f, sol, -7.9f, 25.8f, 0.04f, 9.4f);
        Pose("Pierre", 0f, sol, -3.05f, 25.8f, 0.16f, 0.3f);
        for (float x = -11.5f; x <= 11.6f; x += 2.3f)
            if (Mathf.Abs(x) > 1.6f) Pose("Blanc", x, sol + 0.04f, -9.7f, 1.3f, 0.02f, 0.14f);
        for (float z = -12.2f; z <= -3.6f; z += 1.0f)
            Pose("Blanc", 0f, sol + 0.04f, z, 2.4f, 0.02f, 0.5f);
        foreach (float x in new[] { -6.3f, 6.3f })
        {
            Pose("Jaune", x, sol + 0.04f, -6.9f, 9.6f, 0.02f, 0.14f);
            Pose("Jaune", x - 4.8f, sol + 0.04f, -5.1f, 0.14f, 0.02f, 3.7f);
            Pose("Jaune", x + 4.8f, sol + 0.04f, -5.1f, 0.14f, 0.02f, 3.7f);
        }

        // Le bâtiment des voyageurs : un corps à étage sous son toit de tuiles...
        Pose("Pierre", 3.6f, sol, 5.4f, 8.95f, 0.5f, 6.55f);
        Pose("Ocre", 3.6f, sol, 5.4f, 8.8f, 6.4f, 6.4f);
        Pose("Pierre", 3.6f, sol + 3.3f, 5.4f, 8.9f, 0.18f, 6.5f);
        Pose("Pierre", 3.6f, sol + 6.2f, 5.4f, 9.1f, 0.25f, 6.7f);
        foreach (float x in new[] { -0.62f, 7.82f })
            foreach (float z in new[] { 2.38f, 8.42f })
                Pose("Pierre", x, sol, z, 0.42f, 6.3f, 0.42f);
        Toit("TuileOrange", "Ocre", 3.6f, sol + 6.45f, 5.4f, 8.8f, 6.4f, 2.3f);
        Cheminee("Brique", "Pierre", 1.2f, sol + 7.6f, 6.2f, 1.9f);
        Cheminee("Brique", "Pierre", 6.6f, sol + 7.6f, 4.6f, 1.9f);
        Repere(3.6f, 2.2f, 0f);
        Arche("Pierre", -3.4f, sol, -0.03f, 1.8f, 2.9f);
        Arche("BoisClair", -3.4f, sol, -0.06f, 1.45f, 2.7f);
        Pose("Vitre", -3.4f, sol + 1.2f, -0.08f, 0.9f, 0.9f, 0.04f);
        Fenetre(0.2f, sol + 1.0f, 0f, 1.1f, 1.7f, "Blanc", "Blanc");
        Fenetre(3.0f, sol + 1.0f, 0f, 1.1f, 1.7f, "Blanc", "Blanc");
        foreach (float u in new[] { -3.0f, 0.1f, 3.0f })
            Fenetre(u, sol + 4.0f, 0f, 1.0f, 1.6f, "Blanc", "Blanc");
        Disque("Sombre", 1.55f, sol + 5.0f, -0.04f, 0.5f);
        Disque("Blanc", 1.55f, sol + 5.0f, -0.07f, 0.41f);
        Pose("Sombre", 1.55f, sol + 5.0f, -0.09f, 0.05f, 0.32f, 0.02f);
        Pose("Sombre", 1.67f, sol + 4.98f, -0.09f, 0.26f, 0.05f, 0.02f);
        Repere(8.0f, 5.4f, -90f);
        foreach (float u in new[] { -1.6f, 1.6f })
        {
            Fenetre(u, sol + 1.0f, 0f, 1.1f, 1.7f, "Blanc", "Blanc");
            Fenetre(u, sol + 4.0f, 0f, 1.0f, 1.6f, "Blanc", "Blanc");
        }
        Disque("Sombre", 0f, sol + 7.4f, -0.04f, 0.35f);
        Repere(3.6f, 8.6f, 180f);
        foreach (float u in new[] { -2.6f, 0f, 2.6f })
            Fenetre(u, sol + 4.0f, 0f, 1.0f, 1.6f, "Blanc", "Blanc");
        RepereNormal();

        // ... et une aile basse : la salle d'attente et les guichets.
        Pose("Pierre", -5.2f, sol, 5.6f, 8.95f, 0.5f, 5.75f);
        Pose("Ocre", -5.2f, sol, 5.6f, 8.8f, 3.7f, 5.6f);
        Pose("Pierre", -5.2f, sol + 3.55f, 5.6f, 9.0f, 0.22f, 5.9f);
        Toit("TuileOrange", "Ocre", -5.2f, sol + 3.77f, 5.6f, 8.8f, 5.6f, 1.9f);
        Cheminee("Brique", "Pierre", -7.6f, sol + 4.6f, 6.4f, 1.5f);
        Repere(-5.2f, 2.8f, 0f);
        Arche("Pierre", 2.6f, sol, -0.03f, 1.8f, 2.9f);
        Arche("BoisClair", 2.6f, sol, -0.06f, 1.45f, 2.7f);
        Pose("Vitre", 2.6f, sol + 1.2f, -0.08f, 0.9f, 0.9f, 0.04f);
        Fenetre(-3.0f, sol + 1.0f, 0f, 1.1f, 1.6f, "Blanc", "Blanc");
        Fenetre(-0.2f, sol + 1.0f, 0f, 1.1f, 1.6f, "Blanc", "Blanc");
        Pose("Sombre", 0.95f, sol + 1.05f, -0.04f, 0.9f, 1.3f, 0.06f);
        Pose("Creme", 0.95f, sol + 1.13f, -0.07f, 0.74f, 1.14f, 0.02f);
        Pose("Bleu", -1.6f, sol + 2.9f, -0.05f, 3.6f, 0.45f, 0.06f);
        Pose("Blanc", -1.6f, sol + 3.02f, -0.09f, 2.6f, 0.2f, 0.02f);
        Repere(-9.6f, 5.6f, 90f);
        Fenetre(0f, sol + 1.0f, 0f, 1.2f, 1.6f, "Blanc", "Blanc");
        RepereNormal();

        // La marquise du quai, sur ses colonnes de fonte.
        Incline("Zinc", "Sombre", -0.8f, 1.0f, 17.6f, 3.6f, sol + 2.9f, sol + 3.3f);
        Pose("Zinc", -0.8f, sol + 2.72f, -0.8f, 17.6f, 0.2f, 0.08f);
        foreach (float x in new[] { -9.3f, -5.05f, -0.8f, 3.45f, 7.7f })
        {
            Pose("Fonte", x, sol, -0.6f, 0.16f, 2.8f, 0.16f);
            Pose("Fonte", x, sol + 2.5f, -0.6f, 0.9f, 0.1f, 0.1f);
        }

        // Le quai : bancs, distributeur, poubelles, pots de fleurs, poteaux d'arrêt, lampadaires.
        Banc(-7.0f, 2.3f, 0f);
        Banc(5.4f, 1.7f, 0f);
        Banc(-4.4f, -2.3f, 180f);
        Banc(4.8f, -2.3f, 180f);
        Pose("Jaune", 1.6f, sol, 1.85f, 0.7f, 1.7f, 0.5f);
        Pose("Sombre", 1.6f, sol + 1.0f, 1.58f, 0.45f, 0.4f, 0.04f);
        Poubelle(-1.5f, 2.4f);
        Poubelle(7.3f, 1.6f);
        Pot(-0.9f, 1.9f);
        Pot(1.0f, -2.2f);
        Pot(-2.4f, 2.5f);
        foreach (float x in new[] { -10.9f, 10.9f })
        {
            Pose("Bleu", x, sol, -2.4f, 0.2f, 3.0f, 0.2f);
            Pose("Bleu", x, sol + 2.2f, -2.52f, 0.9f, 0.75f, 0.08f);
            Pose("Blanc", x, sol + 2.35f, -2.57f, 0.6f, 0.4f, 0.02f);
        }
        Pose("Sombre", -2.6f, sol, -2.5f, 0.1f, 2.0f, 0.1f);
        Pose("Sombre", -2.6f, sol + 1.0f, -2.5f, 1.1f, 1.1f, 0.08f);
        Pose("Creme", -2.6f, sol + 1.08f, -2.56f, 0.94f, 0.94f, 0.02f);
        Lampadaire(-8.6f, -2.5f, 0f, -1f);
        Lampadaire(8.6f, -2.5f, 0f, -1f);

        // Le jardin : une pelouse à gauche et à l'arrière, une haie au fond.
        Pose("Herbe", -11.3f, sol, 5.4f, 3.2f, 0.05f, 9.0f);
        Pose("Herbe", 0f, sol, 10.9f, 25.8f, 0.05f, 4.0f);
        Pose("Haie", 0f, sol, 12.4f, 25.0f, 1.0f, 0.8f);
    }

    static void GarerLesCars(Transform racine)
    {
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Bus_Color01.prefab", "Car 1", 9.0f, new Vector3(-6.3f, sol, -5.1f), 90f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_School Bus.prefab", "Car 2", 8.6f, new Vector3(6.3f, sol, -5.1f), 90f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Taxi.prefab", "Taxi", 4.2f, new Vector3(9.6f, sol, -11.3f), 90f);
        Arbre(racine, "Tree_02", 6.0f, -11.0f, 5.2f);
        Arbre(racine, "Tree_Fir_01", 1.9f, -11.9f, -0.4f);
        Arbre(racine, "Tree_Fir_02", 1.9f, -10.6f, 0.6f, 50f);
        Arbre(racine, "Bush_01", 1.3f, -11.6f, 1.6f);
        Arbre(racine, "Bush_01", 1.2f, -10.2f, 9.6f, 90f);
        Arbre(racine, "Tree_01", 3.2f, -3.0f, 10.6f, 30f);
        Arbre(racine, "Tree_03", 3.0f, 10.4f, 10.4f, 120f);
        Arbre(racine, "Bush_01", 1.3f, 5.0f, 10.2f, 40f);
    }

    #endregion

    #region Ferme solaire (4 × 4 cases)

    /// <summary>Une table de panneaux inclinée vers la rue : cadre clair, cellules bleues, joints, pieds.</summary>
    static void TableSolaire(float x, float z, float largeur)
    {
        const float prof = 2.9f, bas = 0.7f, haut = 2.1f;
        Incline("Blanc", "Metal", x, z, largeur + 0.2f, prof + 0.2f, sol + bas - 0.05f, sol + haut + 0.05f);
        Incline("Panneau", "Metal", x, z, largeur, prof, sol + bas + 0.012f, sol + haut + 0.012f);
        float milieu = sol + (bas + haut) / 2f + 0.022f;
        Incline("Blanc", "Blanc", x, z, largeur, 0.06f, milieu - 0.014f, milieu + 0.014f);
        for (float dx = -largeur / 2f + 1.06f; dx < largeur / 2f - 0.5f; dx += 1.06f)
            Incline("Blanc", "Blanc", x + dx, z, 0.05f, prof, sol + bas + 0.022f, sol + haut + 0.022f);
        foreach (float dx in new[] { -largeur / 2f + 0.9f, largeur / 2f - 0.9f })
        {
            Pose("Metal", x + dx, sol, z - 0.95f, 0.14f, 0.92f, 0.14f);
            Pose("Metal", x + dx, sol, z + 0.95f, 0.14f, 1.78f, 0.14f);
        }
    }

    static void DessinerLaFermeSolaire()
    {
        Pose("Herbe", 0f, 0f, 0f, 34.4f, sol, 34.4f);
        // Le chemin de terre : il entre à gauche, monte jusqu'au local, et une traverse coupe le champ en deux.
        Pose("Terre", -14.3f, sol, -2.6f, 3.6f, 0.04f, 29.2f);
        Pose("Terre", 0.6f, sol, -0.45f, 26.4f, 0.04f, 2.2f);

        // Six rangées de trois tables : trois devant la traverse, trois derrière.
        for (int rang = 0; rang < 6; rang++)
        {
            float z = rang < 3 ? -12.0f + rang * 4.3f : 2.6f + (rang - 3) * 4.3f;
            foreach (float x in new[] { -6.6f, 1.4f, 9.4f })
                TableSolaire(x, z, 7.4f);
        }

        // Le local technique, en bois sous un toit de tuiles, et le transformateur.
        Pose("Beton", -14.3f, sol, 14.0f, 4.6f, 0.2f, 4.4f);
        Pose("Bois", -14.3f, sol, 14.0f, 4.2f, 3.0f, 4.0f);
        Toit("TuileOrange", "Bois", -14.3f, sol + 3.0f, 14.0f, 4.2f, 4.0f, 1.5f);
        Repere(-14.3f, 12.0f, 0f);
        Pose("Sombre", -0.8f, sol, -0.05f, 1.0f, 2.1f, 0.1f);
        Pose("Jaune", -0.8f, sol + 2.25f, -0.05f, 0.45f, 0.45f, 0.06f);
        Fenetre(0.9f, sol + 1.1f, 0f, 1.0f, 1.0f, "Blanc");
        RepereNormal();
        Pose("Beton", -10.9f, sol, 14.4f, 3.0f, 0.2f, 2.6f);
        Pose("Fonte", -10.9f, sol + 0.2f, 14.4f, 2.4f, 1.9f, 1.9f);
        foreach (float dx in new[] { -0.8f, 0f, 0.8f })
            Cylindre("Blanc", -10.9f + dx, sol + 2.1f, 14.4f, 0.13f, 0.6f, 6);
        Pose("Jaune", -10.9f, sol + 1.2f, 13.42f, 0.5f, 0.5f, 0.04f);

        // Un petit potager, derrière les panneaux.
        for (int i = 0; i < 4; i++)
        {
            float z = 13.2f + i * 0.95f;
            Pose("Terre", -2.6f, sol, z, 9.0f, 0.12f, 0.6f);
            for (float x = -6.6f; x <= 1.5f; x += 0.9f)
                Pose(i % 2 == 0 ? "Haie" : "Vert", x, sol + 0.12f, z, 0.4f, 0.28f + 0.1f * (i % 3), 0.4f);
        }

        // Quelques rochers.
        Cone("Beton", 15.2f, sol, -9.4f, 0.9f, 0.9f, 5);
        Cone("Beton", 15.8f, sol, -8.4f, 0.6f, 0.5f, 5);
        Cone("Beton", 15.0f, sol, 6.6f, 0.8f, 0.7f, 5);
        Cone("Beton", 5.6f, sol, 15.4f, 1.0f, 0.8f, 5);
        Cone("Beton", -10.6f, sol, -15.6f, 0.7f, 0.6f, 5);

        // Clôture de bois autour du champ, ouverte devant le chemin.
        for (float q = -16.9f; q <= 16.95f; q += 2.4143f)
        {
            if (q < -16.5f || q > -12.2f) Pose("Bois", q, sol, -16.9f, 0.16f, 1.1f, 0.16f);
            Pose("Bois", q, sol, 16.9f, 0.16f, 1.1f, 0.16f);
            Pose("Bois", -16.9f, sol, q, 0.16f, 1.1f, 0.16f);
            Pose("Bois", 16.9f, sol, q, 0.16f, 1.1f, 0.16f);
        }
        foreach (float h in new[] { 0.45f, 0.9f })
        {
            Pose("Bois", -16.7f, sol + h, -16.9f, 0.4f, 0.1f, 0.06f);
            Pose("Bois", 2.3f, sol + h, -16.9f, 29.2f, 0.1f, 0.06f);
            Pose("Bois", 0f, sol + h, 16.9f, 33.8f, 0.1f, 0.06f);
            Pose("Bois", -16.9f, sol + h, 0f, 0.06f, 0.1f, 33.8f);
            Pose("Bois", 16.9f, sol + h, 0f, 0.06f, 0.1f, 33.8f);
        }
    }

    static void PlanterAutourDesPanneaux(Transform racine)
    {
        Arbre(racine, "Tree_01", 3.0f, 15.0f, -14.6f);
        Arbre(racine, "Tree_02", 2.8f, 15.2f, -4.0f, 60f);
        Arbre(racine, "Tree_03", 2.6f, 15.3f, 1.8f, 120f);
        Arbre(racine, "Tree_01", 3.2f, 15.0f, 11.0f, 200f);
        Arbre(racine, "Tree_02", 3.0f, 12.0f, 15.0f, 20f);
        Arbre(racine, "Tree_Fir_01", 2.0f, 8.6f, 15.4f);
        Arbre(racine, "Tree_03", 2.8f, 2.8f, 15.2f, 90f);
        Arbre(racine, "Tree_Fir_02", 2.0f, -8.4f, 15.6f);
        Arbre(racine, "Bush_01", 1.3f, -11.3f, 8.8f, 150f);
        Arbre(racine, "Bush_01", 1.2f, -11.3f, 2.2f, 30f);
        Arbre(racine, "Bush_01", 1.4f, -11.2f, -5.0f);
        Arbre(racine, "Bush_01", 1.3f, -11.0f, -11.4f, 80f);
        Arbre(racine, "Bush_01", 1.4f, -3.0f, -15.6f, 40f);
        Arbre(racine, "Bush_01", 1.3f, 6.0f, -15.5f, 110f);
        Arbre(racine, "Bush_01", 1.4f, 13.4f, -15.4f, 10f);
        Arbre(racine, "Bush_01", 1.2f, 15.4f, 8.2f, 70f);
    }

    #endregion

    #region Médiathèque (2 × 2 cases)

    static void DessinerLaMediatheque()
    {
        Pose("Pave", 0f, 0f, 0f, 17.2f, sol, 17.2f);

        // L'aile droite, haute, pignon sur rue : deux grandes baies, un toit de tuiles.
        Pose("Pierre", 4.5f, sol, 2.4f, 5.95f, 0.9f, 10.15f);
        Pose("Enduit", 4.5f, sol, 2.4f, 5.8f, 6.6f, 10f);
        Pose("Pierre", 4.5f, sol + 6.45f, 2.4f, 6.0f, 0.2f, 10.2f);
        Toit("TuileOrange", "Enduit", 4.5f, sol + 6.65f, 2.4f, 5.8f, 10f, 2.2f, true);
        Repere(4.5f, -2.6f, 0f);
        foreach (float u in new[] { -1.2f, 1.2f })
            Fenetre(u, sol + 1.7f, 0f, 0.95f, 3.6f, "Pierre", null, 2);
        Disque("Sombre", 0f, sol + 7.7f, -0.04f, 0.32f);
        Pose("Bleu", -2.45f, sol + 2.0f, -0.05f, 0.5f, 0.5f, 0.05f);
        Pose("Blanc", -2.45f, sol + 2.1f, -0.08f, 0.14f, 0.3f, 0.02f);
        Repere(7.4f, 2.4f, -90f);
        foreach (float u in new[] { -3.2f, 0f, 3.2f })
        {
            Fenetre(u, sol + 1.5f, 0f, 1.0f, 1.5f, "Pierre");
            Fenetre(u, sol + 4.3f, 0f, 1.0f, 1.5f, "Pierre");
        }
        Repere(4.5f, 7.4f, 180f);
        foreach (float u in new[] { -1.2f, 1.2f })
            Fenetre(u, sol + 4.3f, 0f, 1.0f, 1.5f, "Pierre");
        RepereNormal();

        // Le hall, entre les deux ailes : une façade de verre sur deux niveaux, sous un pan de tuiles.
        Pose("Enduit", -0.9f, sol, 3.4f, 5.0f, 6.2f, 8.0f);
        Appentis("TuileOrange", "Enduit", -0.9f, 3.4f, 5.0f, 8.0f, sol + 6.2f, sol + 6.4f, sol + 7.9f);
        Pose("Vitre", -0.9f, sol + 0.25f, -0.63f, 4.8f, 5.6f, 0.1f);
        foreach (float x in new[] { -3.3f, -2.1f, -0.9f, 0.3f, 1.5f })
            Pose("Sombre", x, sol + 0.25f, -0.68f, 0.1f, 5.6f, 0.1f);
        foreach (float y in new[] { 0.2f, 2.1f, 4.0f })
            Pose("Sombre", -0.9f, sol + y, -0.68f, 4.9f, 0.1f, 0.1f);
        Pose("Sombre", -0.9f, sol + 5.85f, -0.72f, 5.0f, 0.5f, 0.28f);
        // Le porche d'entrée, en avancée.
        Pose("Ardoise", -0.9f, sol + 2.65f, -1.7f, 3.0f, 0.24f, 2.2f);
        foreach (float x in new[] { -2.3f, 0.5f })
            Pose("Ardoise", x, sol, -1.7f, 0.16f, 2.65f, 2.2f);
        Pose("Sombre", -0.9f, sol, -0.74f, 2.0f, 2.4f, 0.1f);
        Pose("Vitre", -1.38f, sol + 0.15f, -0.8f, 0.82f, 2.1f, 0.04f);
        Pose("Vitre", -0.42f, sol + 0.15f, -0.8f, 0.82f, 2.1f, 0.04f);
        Pose("Blanc", -0.9f, sol + 2.7f, -2.82f, 2.2f, 0.14f, 0.03f);

        // L'aile gauche, plus basse : la salle de lecture et ses fenêtres en bandeau.
        Pose("Pierre", -5.7f, sol, 3.6f, 4.75f, 0.7f, 7.75f);
        Pose("Enduit", -5.7f, sol, 3.6f, 4.6f, 4.4f, 7.6f);
        Pose("Pierre", -5.7f, sol + 4.25f, 3.6f, 4.8f, 0.2f, 7.8f);
        Toit("TuileOrange", "Enduit", -5.7f, sol + 4.45f, 3.6f, 4.6f, 7.6f, 1.7f, true);
        Repere(-5.7f, -0.2f, 0f);
        Fenetre(0f, sol + 1.0f, 0f, 3.2f, 0.85f, "Sombre", null, 0);
        Fenetre(0.5f, sol + 2.9f, 0f, 2.2f, 0.7f, "Sombre", null, 0);
        Repere(-8.0f, 3.6f, 90f);
        foreach (float u in new[] { -2.2f, 0.4f, 2.6f })
            Fenetre(u, sol + 1.3f, 0f, 1.0f, 1.5f, "Pierre");
        RepereNormal();

        // Le parvis : jardinières, bancs, arceaux à vélos, potelets, lampadaires, et la pile de livres géants.
        Jardiniere(-5.7f, -1.2f, 3.8f, 1.0f, "Rouge");
        Jardiniere(4.5f, -3.5f, 4.2f, 0.9f, "Jaune");
        Banc(-3.0f, -4.6f, 0f);
        Banc(2.6f, -5.4f, 0f);
        foreach (float x in new[] { 3.6f, 4.3f, 5.0f })
        {
            Pose("Metal", x, sol, -7.5f, 0.07f, 0.8f, 0.07f);
            Pose("Metal", x, sol, -6.7f, 0.07f, 0.8f, 0.07f);
            Pose("Metal", x, sol + 0.8f, -7.1f, 0.07f, 0.07f, 0.87f);
        }
        Pose("Rouge", -3.6f, sol, -7.0f, 1.5f, 0.35f, 1.1f);
        Pose("Jaune", -3.5f, sol + 0.35f, -7.1f, 1.3f, 0.3f, 1.0f);
        Pose("Bleu", -3.65f, sol + 0.65f, -6.95f, 1.1f, 0.26f, 0.9f);
        Poubelle(1.0f, -4.4f);
        Lampadaire(-8.0f, -7.6f, 1f, 0f);
        Lampadaire(8.0f, -7.8f, -1f, 0f);
        for (float x = -6.6f; x <= 6.7f; x += 1.9f)
            if (Mathf.Abs(x + 0.9f) > 1.2f) Potelet(x, -8.25f);
    }

    static void PlanterDevantLaMediatheque(Transform racine)
    {
        Arbre(racine, "Tree_01", 3.2f, -6.4f, -4.8f);
        Arbre(racine, "Tree_02", 3.0f, 6.2f, -6.0f, 60f);
        Arbre(racine, "Bush_01", 1.1f, -7.6f, -2.4f);
    }

    #endregion

    static readonly float[] QuatreCaps = { 0f, 180f, -90f, 90f };

    /// <summary>Une grille : des poteaux et deux lisses, d'un point à l'autre.</summary>
    static void Grille(string materiau, float x0, float z0, float x1, float z1, float hauteur, float pas = 2.4f)
    {
        float l = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
        int n = Mathf.Max(1, Mathf.RoundToInt(l / pas));
        for (int i = 0; i <= n; i++)
            Pose(materiau, Mathf.Lerp(x0, x1, i / (float)n), sol, Mathf.Lerp(z0, z1, i / (float)n), 0.1f, hauteur, 0.1f);
        bool enX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0);
        foreach (float y in new[] { hauteur - 0.1f, hauteur * 0.4f })
            Pose(materiau, (x0 + x1) / 2f, sol + y, (z0 + z1) / 2f, enX ? l : 0.05f, 0.05f, enX ? 0.05f : l);
    }

    #region Hôpital (3 × 3 cases)

    /// <summary>Une ambulance garée : caisse blanche, bande rouge, rampe bleue.</summary>
    static void Ambulance(float x, float z, float cap)
    {
        Repere(x, z, cap);
        Pose("Blanc", 0f, sol + 0.4f, 0.6f, 2.0f, 1.9f, 3.3f);
        Pose("Blanc", 0f, sol + 0.4f, -1.75f, 1.9f, 1.25f, 1.4f);
        Pose("Sombre", 0f, sol + 1.0f, -2.46f, 1.6f, 0.55f, 0.03f);
        Pose("Rouge", 0f, sol + 1.15f, 0.6f, 2.04f, 0.28f, 3.3f);
        Pose("Bleu", 0f, sol + 1.65f, -1.6f, 1.1f, 0.14f, 0.3f);
        foreach (float dx in new[] { -0.9f, 0.9f })
            foreach (float dz in new[] { -1.6f, 1.5f })
                Pose("Sombre", dx, sol, dz, 0.3f, 0.7f, 0.7f);
        RepereNormal();
    }

    static void CroixRouge(float u, float y)
    {
        Plaque("Rouge", u, y, 0.5f, 1.7f, -0.04f);
        Plaque("Rouge", u, y + 0.6f, 1.7f, 0.5f, -0.04f);
    }

    static void DessinerLHopital()
    {
        Pose("Beton", 0f, 0f, 0f, 25.8f, sol, 25.8f);
        // La cour : la voie des ambulances, les places, le passage piéton vers l'entrée.
        Pose("Bitume", 3.6f, sol, -9.3f, 18.4f, 0.05f, 7.2f);
        for (float x = 6.4f; x <= 12.4f; x += 2.9f)
            Pose("Blanc", x, sol + 0.05f, -10.4f, 0.12f, 0.02f, 4.4f);
        for (float x = 2.6f; x <= 5.2f; x += 0.65f)
            Pose("Blanc", x, sol + 0.05f, -6.9f, 0.34f, 0.02f, 2.0f);

        // Le bloc des chambres, au fond : six niveaux de fenêtres régulières.
        const float pas = 3.1f;
        Batiment(1.5f, 7.6f);
        Pose("Blanc", 0f, sol, 0f, 18f, 6f * pas, 8.4f);
        Pose("Pierre", 0f, sol + 6f * pas, 0f, 18.4f, 0.3f, 8.8f);
        Pose("Blanc", -3.4f, sol + 6f * pas + 0.3f, 0.4f, 6f, 2.0f, 5f);
        Pose("Pierre", -3.4f, sol + 6f * pas + 2.3f, 0.4f, 6.3f, 0.2f, 5.3f);
        Pose("Metal", 5.6f, sol + 6f * pas + 0.3f, 1f, 2.2f, 0.9f, 1.8f);
        Pose("Metal", 2.2f, sol + 6f * pas + 0.3f, -2f, 1.2f, 0.6f, 1.2f);
        Cylindre("Sombre", -3.4f, sol + 6f * pas + 2.5f, 0.4f, 0.05f, 2.4f, 5);
        foreach (float c in QuatreCaps)
        {
            float w = FacadeDe(18f, 8.4f, c);
            int n = c == 0f || c == 180f ? 7 : 2;
            for (int f = c == 0f ? 2 : 0; f < 6; f++)
                for (int i = 0; i < n; i++)
                    Baie((i + 0.5f) / n * w - w / 2f, sol + 1.1f + f * pas, 1.4f, 1.6f, "Pierre");
        }
        // Le socle vitré, sur la rue : l'accueil au rez-de-chaussée, les consultations à l'étage.
        Batiment(2.4f, 0.4f);
        Pose("Blanc", 0f, sol, 0f, 19.4f, 6.6f, 6.2f);
        Pose("Pierre", 0f, sol + 6.6f, 0f, 19.8f, 0.28f, 6.6f);
        Pose("Metal", 6f, sol + 6.88f, 0.4f, 2.6f, 0.7f, 1.6f);
        Facade(0f, -3.1f, 0f);
        for (int f = 0; f < 2; f++)
            for (int i = 0; i < 6; i++)
                Baie(-7.75f + i * 3.1f, sol + 0.5f + f * 3.2f, 2.8f, 2.5f, "Pierre");
        Facade(9.7f, 0f, -90f);
        for (int f = 0; f < 2; f++)
            foreach (float u in new[] { -1.5f, 1.5f })
                Baie(u, sol + 0.5f + f * 3.2f, 2.6f, 2.5f, "Pierre");
        Corps();
        // L'auvent de l'entrée.
        Pose("Blanc", 1.5f, sol + 3.0f, -4.5f, 6.4f, 0.3f, 2.8f);
        Pose("Rouge", 1.5f, sol + 3.05f, -5.93f, 5.6f, 0.2f, 0.04f);
        Pose("Metal", -1.4f, sol, -5.6f, 0.14f, 3.0f, 0.14f);
        Pose("Metal", 4.4f, sol, -5.6f, 0.14f, 3.0f, 0.14f);

        // L'aile des urgences, en avancée à gauche : deux croix rouges à l'angle.
        Batiment(-9.0f, -2.4f);
        Pose("Blanc", 0f, sol, 0f, 7f, 6.6f, 11.6f);
        Pose("Pierre", 0f, sol + 6.6f, 0f, 7.4f, 0.28f, 12f);
        Pose("Metal", -0.6f, sol + 6.88f, 1.6f, 2.4f, 0.6f, 2.0f);
        Pose("Blanc", 0.4f, sol + 6.88f, -2.8f, 2.6f, 0.5f, 1.6f);
        Facade(0f, -5.8f, 0f);
        CroixRouge(2.2f, sol + 3.7f);
        Baie(-1.2f, sol + 0.8f, 2.6f, 2.0f, "Pierre");
        Baie(-1.2f, sol + 3.9f, 2.6f, 1.8f, "Pierre");
        Facade(3.5f, -3.2f, -90f);
        CroixRouge(-1.7f, sol + 3.7f);
        Baie(0.9f, sol + 0.5f, 2.8f, 2.4f, "Pierre");
        Baie(0.9f, sol + 3.7f, 2.8f, 2.2f, "Pierre");
        Facade(-3.5f, 0f, 90f);
        foreach (float u in new[] { -3.4f, 0f, 3.4f })
        {
            Baie(u, sol + 1.0f, 1.6f, 1.7f, "Pierre");
            Baie(u, sol + 4.0f, 1.6f, 1.7f, "Pierre");
        }
        Corps();
        Pose("Blanc", 4.9f, sol + 2.9f, -3.2f, 2.6f, 0.26f, 4.2f);
        Pose("Rouge", 6.22f, sol + 2.95f, -3.2f, 0.04f, 0.18f, 3.8f);
        Pose("Metal", 6.0f, sol, -5.1f, 0.12f, 2.9f, 0.12f);
        Pose("Metal", 6.0f, sol, -1.3f, 0.12f, 2.9f, 0.12f);
        RepereNormal();

        Ambulance(1.2f, -9.6f, 90f);
        Ambulance(-3.4f, -6.2f, 90f);
        // Le jardinet à l'angle, un banc près de l'entrée, des lampadaires.
        Pose("Herbe", -9.4f, sol, -10.8f, 6.6f, 0.06f, 3.8f);
        Pyramide("Pierre", -11.4f, sol, -11.6f, 0.9f, 0.6f);
        Pyramide("Pierre", -7.2f, sol, -9.9f, 0.7f, 0.5f);
        Banc(7.6f, -3.6f, 0f);
        Poubelle(9.4f, -3.6f);
        Lampadaire(-5.2f, -12.2f, 1f, 0f);
        Lampadaire(12.2f, -5.4f, -1f, 0f);
    }

    static void InstallerLHopital(Transform racine)
    {
        Arbre(racine, "Tree_Fir_01", 1.7f, -11.2f, -10.2f);
        Arbre(racine, "Tree_Fir_02", 1.5f, -9.6f, -11.4f, 40f);
        Arbre(racine, "Tree_Fir_01", 1.4f, -8.0f, -10.6f, 90f);
        Arbre(racine, "Tree_02", 2.6f, -10.2f, -9.4f, 20f);
        Arbre(racine, "Bush_01", 1.2f, -7.0f, -11.6f);
        Arbre(racine, "Tree_01", 2.2f, 11.4f, 5.4f, 60f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture", 4.2f, new Vector3(10.9f, sol, -10.4f), 0f);
    }

    #endregion

    #region Palace Hôtel (3 × 3 cases)

    /// <summary>Un balcon de fer forgé sous une porte-fenêtre, avec ses deux pots.</summary>
    static void BalconDeFer(float u, float y, float largeur)
    {
        Pose("Sombre", u, y - 0.14f, -0.45f, largeur, 0.1f, 0.9f);
        Pose("Sombre", u, y + 0.8f, -0.87f, largeur, 0.06f, 0.06f);
        Pose("Sombre", u, y + 0.4f, -0.87f, largeur, 0.04f, 0.04f);
        for (int i = 0; i < 5; i++)
            Pose("Sombre", u - largeur / 2f + 0.03f + i * (largeur - 0.06f) / 4f, y - 0.04f, -0.87f, 0.05f, 0.86f, 0.05f);
        Pose("Haie", u - largeur / 2f + 0.3f, y - 0.04f, -0.55f, 0.32f, 0.45f, 0.32f);
        Pose("Haie", u + largeur / 2f - 0.3f, y - 0.04f, -0.55f, 0.32f, 0.45f, 0.32f);
    }

    static void DessinerLePalace()
    {
        Pose("Pave", 0f, 0f, 0f, 25.8f, sol, 25.8f);
        // L'allée ronde devant le perron, son massif central ; des pelouses de part et d'autre.
        Cylindre("Gravier", 0f, sol, -8.2f, 5.4f, 0.04f, 20);
        Cylindre("Pierre", 0f, sol + 0.04f, -9.6f, 1.9f, 0.3f, 14);
        Cylindre("Haie", 0f, sol + 0.34f, -9.6f, 1.6f, 0.3f, 12);
        foreach (float c in new[] { -1f, 1f })
        {
            Pose("Herbe", c * 9.9f, sol, -6.4f, 6f, 0.06f, 11.6f);
            Pose("Herbe", c * 12f, sol, 6.2f, 1.6f, 0.06f, 13.4f);
            Cylindre("TuileOrange", c * 4.4f, sol, -12f, 0.36f, 0.6f, 8);
            Cylindre("Haie", c * 4.4f, sol + 0.6f, -12f, 0.6f, 1.0f, 8);
            Grille("Sombre", c * 5.2f, -12.5f, c * 12.6f, -12.5f, 1.5f, 1.5f);
        }
        Grille("Sombre", 12.6f, -12.5f, 12.6f, -0.6f, 1.5f, 1.5f);

        // Le corps du palace : quatre niveaux blancs, bandeaux de pierre, deux pavillons d'angle sous leurs combles d'ardoise.
        const float pas = 3.3f, H = 4f * pas;
        Batiment(0f, 5.6f);
        Pose("Pierre", 0f, sol, 0f, 20.2f, 0.6f, 11.2f);
        Pose("Blanc", 0f, sol, 0f, 20f, H, 11f);
        for (int f = 1; f < 4; f++)
            Pose("Pierre", 0f, sol + f * pas - 0.1f, 0f, 20.14f, 0.16f, 11.14f);
        Pose("Pierre", 0f, sol + H, 0f, 20.6f, 0.36f, 11.6f);
        foreach (float c in new[] { -1f, 1f })
        {
            Pose("Blanc", c * 7.6f, sol, -5.9f, 4.8f, H, 0.8f);
            Pose("Pierre", c * 7.6f, sol + H, -5.9f, 5.2f, 0.36f, 1.2f);
            Croupe("Ardoise", c * 7.6f, sol + H + 0.36f, -3.4f, 4.8f, 5.8f, 3.6f, 1.4f, 0.1f);
            Pose("Ardoise", c * 7.6f, sol + H + 3.9f, -3.4f, 1.8f, 0.14f, 0.5f);
            Pose("Sombre", c * 7.6f, sol + H + 4.0f, -3.4f, 0.1f, 1.5f, 0.1f);
            Pose("Blanc", c * 7.6f, sol + H + 0.36f, -5.7f, 1.3f, 1.5f, 1.2f);
            Pose("Pierre", c * 7.6f, sol + H + 1.86f, -5.7f, 1.5f, 0.14f, 1.4f);
            Facade(c * 7.6f, -6.3f, 0f);
            Baie(0f, sol + H + 0.7f, 0.7f, 0.9f, "Pierre");
            for (int f = 0; f < 4; f++)
            {
                Fenetre(0f, sol + 0.7f + f * pas, 0f, 1.3f, 2.2f, "Blanc", "VertSombre", 2);
                if (f > 0) BalconDeFer(0f, sol + 0.7f + f * pas, 2.6f);
            }
            Corps();
        }
        // Entre les pavillons : la balustrade, le fronton et son médaillon, la terrasse plantée sur le toit.
        Pose("Pierre", 0f, sol + H + 0.36f, -5.4f, 10.4f, 0.75f, 0.16f);
        Pose("Blanc", 0f, sol + H + 0.36f, -5.4f, 4.4f, 1.5f, 0.34f);
        Pose("Blanc", 0f, sol + H + 1.86f, -5.4f, 2.8f, 0.6f, 0.34f);
        Pose("Pierre", 0f, sol + H + 2.46f, -5.4f, 1.4f, 0.3f, 0.34f);
        Pose("TuileOrange", 0f, sol + H + 0.36f, 0.6f, 10.2f, 0.06f, 8f);
        Pose("Pierre", 0f, sol + H + 0.36f, 5.4f, 20.4f, 0.6f, 0.16f);
        foreach (float c in new[] { -1f, 1f })
            Pose("Pierre", c * 10.1f, sol + H + 0.36f, 2.2f, 0.16f, 0.6f, 6.6f);
        Facade(0f, -5.57f, 0f);
        Disque("Or", 0f, sol + H + 1.2f, -0.02f, 0.55f);
        Disque("Blanc", 0f, sol + H + 1.2f, -0.04f, 0.36f);
        Facade(0f, -5.5f, 0f);
        foreach (float u in new[] { -3.9f, -1.3f, 1.3f, 3.9f })
            for (int f = 0; f < 4; f++)
            {
                if (f == 0 && Mathf.Abs(u) < 2f) continue;
                if (f == 0)
                {
                    Arche("Pierre", u, sol + 0.6f, -0.03f, 1.7f, 2.5f);
                    Arche("Vitre", u, sol + 0.7f, -0.05f, 1.4f, 2.3f);
                    continue;
                }
                Fenetre(u, sol + 0.7f + f * pas, 0f, 1.1f, 2.0f, "Blanc", "VertSombre", 2);
                if (f == 2) BalconDeFer(u, sol + 0.7f + f * pas, 2.2f);
            }
        foreach (float c in new[] { -90f, 90f, 180f })
        {
            float w = FacadeDe(20f, 11f, c);
            int n = c == 180f ? 6 : 3;
            for (int f = 0; f < 4; f++)
                for (int i = 0; i < n; i++)
                {
                    float u = (i + 0.5f) / n * w - w / 2f;
                    Baie(u, sol + 0.9f + f * pas, 1.1f, 1.9f, "Blanc");
                    if (c == 180f) continue;
                    Plaque("VertSombre", u - 0.92f, sol + 0.9f + f * pas, 0.5f, 1.9f);
                    Plaque("VertSombre", u + 0.92f, sol + 0.9f + f * pas, 0.5f, 1.9f);
                }
        }
        Corps();
        // Le perron : un avant-corps à trois arches, sa terrasse à balustres, et la marquise de verre en demi-lune.
        Pose("Blanc", 0f, sol, -7.1f, 6.6f, 3.5f, 3.2f);
        Pose("Pierre", 0f, sol + 3.5f, -7.1f, 6.9f, 0.2f, 3.5f);
        Pose("TuileOrange", 0f, sol + 3.7f, -7.1f, 6.2f, 0.04f, 2.8f);
        Pose("Pierre", 0f, sol + 3.7f, -8.72f, 6.8f, 0.75f, 0.14f);
        foreach (float c in new[] { -1f, 1f })
        {
            Pose("Pierre", c * 3.33f, sol + 3.7f, -7.1f, 0.14f, 0.75f, 3.3f);
            Cylindre("TuileOrange", c * 2.6f, sol + 3.74f, -8.1f, 0.26f, 0.4f, 7);
            Cylindre("Haie", c * 2.6f, sol + 4.14f, -8.1f, 0.34f, 0.6f, 7);
        }
        Facade(0f, -8.7f, 0f);
        Arche("Pierre", 0f, sol, -0.03f, 2.5f, 3.1f);
        Arche("Vitre", 0f, sol, -0.05f, 2.1f, 2.9f);
        Plaque("Or", 0f, sol, 0.1f, 2.8f, -0.07f);
        foreach (float u in new[] { -2.3f, 2.3f })
        {
            Arche("Pierre", u, sol + 0.5f, -0.03f, 1.4f, 2.4f);
            Arche("Vitre", u, sol + 0.6f, -0.05f, 1.1f, 2.2f);
        }
        const int pans = 10;
        const float rayon = 3.5f, haut = 3.15f;
        for (int i = 0; i < pans; i++)
        {
            float a0 = Mathf.PI + i * Mathf.PI / pans, a1 = Mathf.PI + (i + 1) * Mathf.PI / pans;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * rayon, sol + haut - 0.35f, Mathf.Sin(a0) * rayon), p1 = new Vector3(Mathf.Cos(a1) * rayon, sol + haut - 0.35f, Mathf.Sin(a1) * rayon);
            Triangle("Garde", new Vector3(0f, sol + haut + 0.15f, 0f), p0, p1, Vector3.up);
            Triangle("Garde", new Vector3(0f, sol + haut + 0.15f, 0f), p0, p1, Vector3.down);
            Face("Sombre", p0, p1, p1 + Vector3.up * 0.1f, p0 + Vector3.up * 0.1f, new Vector3(p0.x + p1.x, 0f, p0.z + p1.z));
            if (i % 3 == 1) Pose("Sombre", p0.x * 0.97f, sol, p0.z * 0.97f, 0.1f, haut - 0.35f, 0.1f);
        }
        RepereNormal();
        // Lanternes de l'allée, pots à l'entrée, jardinières au pied des pavillons.
        Lampadaire(-6.2f, -4.4f, 1f, 0f);
        Lampadaire(6.2f, -4.4f, -1f, 0f);
        Pot(-4.2f, -4.2f);
        Pot(4.2f, -4.2f);
        Jardiniere(-8.6f, -1.6f, 4.2f, 0.9f, "Rouge");
        Jardiniere(8.6f, -1.6f, 4.2f, 0.9f, "Jaune");
    }

    static void PlanterLePalace(Transform racine)
    {
        Arbre(racine, "Tree_Palm_01", 3.4f, 0f, -9.6f);
        Arbre(racine, "Tree_Palm_02", 3.6f, -9.4f, -9.6f, 40f);
        Arbre(racine, "Tree_Palm_03", 3.2f, -10.2f, -5.2f, 100f);
        Arbre(racine, "Tree_Palm_01", 3.6f, 9.6f, -9.2f, 160f);
        Arbre(racine, "Tree_Palm_02", 3.2f, 10.2f, -4.6f, 220f);
        Arbre(racine, "Tree_01", 2.4f, -11.4f, 2.4f, 30f);
        Arbre(racine, "Tree_02", 2.4f, 11.4f, 4.4f, 80f);
        Arbre(racine, "Bush_01", 1.4f, -7.6f, -11f);
        Arbre(racine, "Bush_01", 1.5f, 7.4f, -11f, 70f);
        // Les arbres de la terrasse, sur le toit.
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_01.prefab", "Arbre du toit 1", 3.4f, new Vector3(-2.4f, sol + 13.6f, 7f), 0f);
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_02.prefab", "Arbre du toit 2", 2.6f, new Vector3(2.8f, sol + 13.6f, 5.2f), 90f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Taxi.prefab", "Voiture", 4.2f, new Vector3(3.9f, sol, -6.4f), 60f);
    }

    #endregion

    #region Tapage Hôtel (2 × 2 cases)

    /// <summary>Une lettre d'enseigne en barres : chaque barre est (x, y, largeur, hauteur) dans une case de 0,8 × 1,2.</summary>
    static void Lettre(float x, float y, float z, float[,] barres)
    {
        for (int i = 0; i < barres.GetLength(0); i++)
            Pose("Neon", x + barres[i, 0] + barres[i, 2] / 2f, y + barres[i, 1], z, barres[i, 2], barres[i, 3], 0.12f);
    }

    static void Touffe(float x, float z, string materiau, float taille)
    {
        Cone(materiau, x, sol, z, taille * 0.45f, taille, 5);
        Cone(materiau, x + taille * 0.4f, sol, z + taille * 0.2f, taille * 0.3f, taille * 0.7f, 5);
        Cone(materiau, x - taille * 0.3f, sol, z + taille * 0.35f, taille * 0.28f, taille * 0.6f, 5);
    }

    static void DessinerLeTapage()
    {
        // Un parking fatigué : bitume fendu, lignes effacées.
        Pose("Bitume", 0f, 0f, 0f, 17.2f, sol, 17.2f);
        for (float x = -6.4f; x <= 1.6f; x += 2.6f)
            Pose("Gravier", x, sol, -5.6f, 0.12f, 0.015f, 4.6f);
        float[,] fentes = { { -3f, -7.4f, 3.2f, 0f }, { 4.6f, -5f, 0f, 2.6f }, { 2.2f, -2.2f, 2.4f, 0f }, { -6.6f, -1.6f, 0f, 2.2f }, { 5.6f, -7.6f, 1.8f, 0f } };
        for (int i = 0; i < fentes.GetLength(0); i++)
            Pose("Sombre", fentes[i, 0], sol, fentes[i, 1], Mathf.Max(0.06f, fentes[i, 2]), 0.012f, Mathf.Max(0.06f, fentes[i, 3]));

        // Le bâtiment : deux niveaux de béton sali, un toit plat derrière son acrotère.
        const float H = 6.4f;
        Batiment(1.4f, 3.8f);
        Pose("BetonSale", 0f, sol, 0f, 11.5f, H, 7f);
        Pose("Toit", 0f, sol + H, 0f, 11.3f, 0.06f, 6.8f);
        Pose("Beton", 0f, sol + H, -3.45f, 11.7f, 0.5f, 0.25f);
        Pose("Beton", 0f, sol + H, 3.45f, 11.7f, 0.5f, 0.25f);
        Pose("Beton", -5.72f, sol + H, 0f, 0.25f, 0.5f, 6.7f);
        Pose("Beton", 5.72f, sol + H, 0f, 0.25f, 0.5f, 6.7f);
        Pose("Metal", 3.8f, sol + H + 0.06f, 1.2f, 1.4f, 0.8f, 1.1f);
        Pose("Metal", 1.6f, sol + H + 0.06f, -1.4f, 0.7f, 0.5f, 0.7f);
        Cylindre("Sombre", -1.2f, sol + H, 1.4f, 0.04f, 2.8f, 5);
        Pose("Sombre", -1.2f, sol + H + 2.5f, 1.4f, 1.5f, 0.04f, 0.04f);
        Pose("Sombre", -1.2f, sol + H + 2.1f, 1.4f, 1.0f, 0.04f, 0.04f);
        Pose("Sombre", -1.2f, sol + H + 1.7f, 1.4f, 0.6f, 0.04f, 0.04f);
        // L'enseigne au néon, en lettres dressées au bord du toit.
        float ly = sol + H + 0.6f, lz = -3.4f, lx = -5.5f;
        Pose("Sombre", -3.1f, sol + H + 0.5f, lz, 5.0f, 0.1f, 0.1f);
        Lettre(lx, ly, lz, new[,] { { 0f, 0f, 0.2f, 1.2f }, { 0.6f, 0f, 0.2f, 1.2f }, { 0.2f, 0.5f, 0.4f, 0.2f } });
        Lettre(lx + 1f, ly, lz, new[,] { { 0f, 0f, 0.2f, 1.2f }, { 0.6f, 0f, 0.2f, 1.2f }, { 0.2f, 0f, 0.4f, 0.2f }, { 0.2f, 1f, 0.4f, 0.2f } });
        Lettre(lx + 2f, ly, lz, new[,] { { 0.3f, 0f, 0.2f, 1.2f }, { 0f, 1f, 0.8f, 0.2f } });
        Lettre(lx + 3f, ly, lz, new[,] { { 0f, 0f, 0.2f, 1.2f }, { 0.2f, 0f, 0.6f, 0.2f }, { 0.2f, 0.5f, 0.45f, 0.2f }, { 0.2f, 1f, 0.6f, 0.2f } });
        Lettre(lx + 4f, ly, lz, new[,] { { 0f, 0f, 0.2f, 1.2f }, { 0.2f, 0f, 0.6f, 0.2f } });
        // La coursive de l'étage : dalle, garde-corps de fer, escalier au bout.
        Pose("Beton", 0f, sol + 3.1f, -4.15f, 11.7f, 0.18f, 1.3f);
        Pose("Sombre", 0f, sol + 4.2f, -4.76f, 11.7f, 0.06f, 0.06f);
        Pose("Sombre", 0f, sol + 3.75f, -4.76f, 11.7f, 0.04f, 0.04f);
        for (int i = 0; i <= 10; i++)
            Pose("Sombre", -5.8f + i * 1.16f, sol + 3.28f, -4.76f, 0.06f, 0.95f, 0.06f);
        foreach (float u in new[] { -5.6f, 0f, 5.6f })
            Pose("Sombre", u, sol, -4.7f, 0.1f, 3.1f, 0.1f);
        for (int i = 0; i < 8; i++)
            Pose("Beton", -6.1f - i * 0.5f, sol, -4.15f, 0.5f, 3.1f - (i + 0.5f) * 0.385f, 1.2f);
        Facade(0f, -3.5f, 0f);
        // Le rez-de-chaussée : l'accueil éclairé, la porte sous son auvent, un store baissé.
        Baie(-3.7f, sol + 0.7f, 2.8f, 1.8f, "Sombre");
        Baie(-0.8f, sol + 0.7f, 2.0f, 1.8f, "Sombre");
        Plaque("Rouille", 1.5f, sol, 1.2f, 2.4f);
        Plaque("Vitre", 1.5f, sol + 1.2f, 0.7f, 0.9f, -0.05f);
        Baie(4.0f, sol + 0.9f, 2.4f, 1.5f, "Sombre");
        for (int i = 0; i < 5; i++)
            Plaque("Paille", 4.0f, sol + 1.0f + i * 0.28f, 2.4f, 0.1f, -0.06f);
        // L'étage : portes et fenêtres des chambres, en alternance.
        for (int k = 0; k < 4; k++)
        {
            float u = -4.7f + k * 2.8f;
            Plaque("BrunNoir", u, sol + 3.28f, 0.9f, 2.1f);
            Baie(u + 1.3f, sol + 4.1f, 1.1f, 1.2f, "Sombre");
        }
        Facade(5.75f, 0f, -90f);
        Baie(-1.6f, sol + 4.2f, 1.2f, 1.2f, "Sombre");
        Baie(1.4f, sol + 1.2f, 1.2f, 1.2f, "Sombre");
        Pose("Metal", 1.4f, sol + 3.0f, -0.25f, 0.9f, 0.6f, 0.5f);
        Pose("Metal", -1.6f, sol + 3.3f, -0.25f, 0.9f, 0.6f, 0.5f);
        Pose("Sombre", 2.7f, sol, -0.06f, 0.08f, H, 0.08f);
        Facade(0f, 3.5f, 180f);
        foreach (float u in new[] { -3.6f, 0f, 3.6f })
        {
            Baie(u, sol + 1.2f, 1.1f, 1.1f, "Sombre");
            Baie(u, sol + 4.2f, 1.1f, 1.1f, "Sombre");
        }
        Corps();
        Pose("Rouille", 1.5f, sol + 2.5f, -4.0f, 2.4f, 0.1f, 1.0f);
        RepereNormal();

        // Le panneau au bord de la rue, les herbes sèches qui gagnent le bitume.
        Pose("Sombre", 7.6f, sol, -7.6f, 0.14f, 3.3f, 0.14f);
        Pose("Rouge", 7.6f, sol + 2.3f, -7.6f, 1.5f, 1.0f, 0.16f);
        Pose("Blanc", 7.6f, sol + 2.75f, -7.69f, 1.1f, 0.3f, 0.02f);
        Pose("Neon", 7.6f, sol + 2.45f, -7.69f, 0.8f, 0.16f, 0.02f);
        Lampadaire(-7.8f, -2.6f, 1f, 0f);
        float[,] herbes = { { -7.6f, 7.4f, 1.3f }, { -5.4f, 7.9f, 0.9f }, { 7.9f, 1.4f, 1.0f }, { 7.6f, -4.4f, 0.8f }, { -3.6f, -0.2f, 0.7f }, { 3.4f, -0.4f, 0.6f }, { -8f, -7.8f, 0.9f }, { 0.4f, -8f, 0.6f }, { 6.2f, -0.6f, 0.9f }, { -8f, 2.8f, 0.8f } };
        for (int i = 0; i < herbes.GetLength(0); i++)
            Touffe(herbes[i, 0], herbes[i, 1], i % 3 == 0 ? "Rouille" : "Paille", herbes[i, 2]);
    }

    static void InstallerLeTapage(Transform racine)
    {
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color02.prefab", "Voiture", 4.3f, new Vector3(-5.2f, sol, -5.2f), 18f);
        Arbre(racine, "Tree_Dead_01", 2.4f, -7.0f, 5.4f);
        Arbre(racine, "Tree_Dead_02", 2.0f, 7.4f, 7.2f, 60f);
        Arbre(racine, "Tree_Dead_03", 1.8f, 7.4f, -1.6f, 120f);
    }

    #endregion

    #region Banque (2 × 2 cases)

    static void Topiaire(float x, float z)
    {
        Pose("Bois", x, sol, z, 0.8f, 0.6f, 0.8f);
        Cone("Haie", x, sol + 0.6f, z, 0.62f, 2.3f, 7);
    }

    static void DessinerLaBanque()
    {
        Pose("Pierre", 0f, 0f, 0f, 17.2f, sol, 17.2f);
        const float rez = 3.6f, pas = 2.8f, haut = rez + 0.3f + 3f * pas;   // 12,3 : le dessous de la grande corniche
        Batiment(-0.3f, 1.6f);
        // Le rez-de-chaussée à bossages, puis trois étages de pierre claire.
        Pose("PierreChaude", 0f, sol, 0f, 15.2f, rez, 11.2f);
        foreach (float y in new[] { 0.9f, 1.8f, 2.7f })
            Pose("Pierre", 0f, sol + y, 0f, 15.26f, 0.06f, 11.26f);
        Pose("Pierre", 0f, sol + rez, 0f, 15.5f, 0.3f, 11.5f);
        Pose("Creme", 0f, sol + rez + 0.3f, 0f, 15f, 3f * pas, 11f);
        Pose("Pierre", 0f, sol + haut, 0f, 15.7f, 0.4f, 11.7f);
        // Les deux pavillons d'angle, en légère avancée.
        foreach (float c in new[] { -1f, 1f })
        {
            Pose("PierreChaude", c * 5.5f, sol, -5.95f, 4.2f, rez, 0.9f);
            Pose("Pierre", c * 5.5f, sol + rez, -5.95f, 4.5f, 0.3f, 1.2f);
            Pose("Creme", c * 5.5f, sol + rez + 0.3f, -5.9f, 4f, 3f * pas, 0.8f);
            Pose("Pierre", c * 5.5f, sol + haut, -5.9f, 4.7f, 0.4f, 1.5f);
            Facade(c * 5.5f, -6.4f, 0f);
            foreach (float u in new[] { -0.95f, 0.95f })
            {
                Arche("Pierre", u, sol + 0.7f, -0.03f, 1.5f, 2.5f);
                Arche("Vitre", u, sol + 0.8f, -0.05f, 1.2f, 2.3f);
            }
            Facade(c * 5.5f, -6.3f, 0f);
            for (int f = 0; f < 3; f++)
                foreach (float u in new[] { -0.95f, 0.95f })
                    Baie(u, sol + rez + 0.9f + f * pas, 1.0f, 1.6f, "Pierre");
            Corps();
        }
        // Au centre : le porche d'entrée, et au-dessus six colonnes sur trois étages.
        Pose("PierreChaude", 0f, sol, -5.95f, 7f, rez, 0.9f);
        Pose("Pierre", 0f, sol + rez, -6.0f, 7.2f, 0.3f, 1.3f);
        foreach (float u in new[] { -3f, -1.8f, -0.6f, 0.6f, 1.8f, 3f })
        {
            Pose("Pierre", u, sol + rez + 0.3f, -6.05f, 0.9f, 0.25f, 0.9f);
            Cylindre("Creme", u, sol + rez + 0.55f, -6.05f, 0.34f, 3f * pas - 1.4f, 10);
            Pose("Pierre", u, sol + haut - 0.85f, -6.05f, 0.9f, 0.25f, 0.9f);
        }
        Pose("Pierre", 0f, sol + haut - 0.6f, -6.0f, 7.2f, 0.6f, 1.1f);
        Pose("Pierre", 0f, sol + haut, -6.0f, 7.5f, 0.4f, 1.5f);
        Facade(0f, -5.5f, 0f);
        for (int f = 0; f < 3; f++)
            foreach (float u in new[] { -2.4f, -1.2f, 0f, 1.2f, 2.4f })
                Baie(u, sol + rez + 0.9f + f * pas, 0.7f, 1.6f, "Pierre");
        Facade(0f, -6.4f, 0f);
        Plaque("Or", 0f, sol, 3.6f, 2.9f);
        Plaque("Vitre", 0f, sol + 0.15f, 3.2f, 2.55f, -0.05f);
        foreach (float u in new[] { -1.07f, 0f, 1.07f })
            Plaque("Or", u, sol, 0.1f, 2.8f, -0.07f);
        Plaque("Rouge", 0f, sol + 2.95f, 5.2f, 0.5f, -0.04f);
        Plaque("Or", 0f, sol + 3.12f, 2.2f, 0.16f, -0.06f);
        // Les côtés et l'arrière.
        foreach (float c in new[] { -90f, 90f, 180f })
        {
            float w = FacadeDe(15.2f, 11.2f, c);
            int n = c == 180f ? 5 : 4;
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n * w - w / 2f;
                Arche("Pierre", u, sol + 0.7f, -0.03f, 1.5f, 2.5f);
                Arche("Vitre", u, sol + 0.8f, -0.05f, 1.2f, 2.3f);
            }
            w = FacadeDe(15f, 11f, c);
            for (int f = 0; f < 3; f++)
                for (int i = 0; i < n + 1; i++)
                    Baie((i + 0.5f) / (n + 1) * w - w / 2f, sol + rez + 0.9f + f * pas, 1.0f, 1.6f, "Pierre");
        }
        Corps();
        // L'attique en retrait, puis le bloc sommital et son horloge.
        Pose("Creme", 0f, sol + haut + 0.4f, 0.4f, 12.6f, 2.6f, 8.6f);
        Pose("Pierre", 0f, sol + haut + 3.0f, 0.4f, 13f, 0.25f, 9f);
        Pose("Creme", 0f, sol + haut + 3.25f, 0.9f, 8.6f, 1.9f, 5.4f);
        Pose("Pierre", 0f, sol + haut + 5.15f, 0.9f, 8.9f, 0.2f, 5.7f);
        Pose("Metal", 5f, sol + haut + 3.25f, 1.6f, 1.3f, 0.7f, 1.1f);
        Cylindre("Sombre", 3.4f, sol + haut + 5.35f, 2f, 0.04f, 1.8f, 5);
        Facade(0f, -3.9f, 0f);
        for (int i = 0; i < 9; i++)
            Baie(-5.2f + i * 1.3f, sol + haut + 1.0f, 0.55f, 1.3f, "Pierre");
        Facade(0f, -1.8f, 0f);
        Disque("Or", 0f, sol + haut + 4.2f, -0.03f, 0.62f);
        Disque("Blanc", 0f, sol + haut + 4.2f, -0.05f, 0.5f);
        Plaque("Sombre", 0f, sol + haut + 4.2f, 0.06f, 0.36f, -0.07f);
        Plaque("Sombre", 0.13f, sol + haut + 4.17f, 0.3f, 0.06f, -0.07f);
        foreach (float c in new[] { -90f, 90f })
        {
            float w = FacadeDe(12.6f, 8.6f, c, 0f, 0.4f);
            for (int i = 0; i < 5; i++)
                Baie((i + 0.5f) / 5f * w - w / 2f, sol + haut + 1.0f, 0.55f, 1.3f, "Pierre");
        }
        RepereNormal();

        // Le parvis : bancs, jardinières, topiaires en caisse.
        Banc(-5.6f, -6.6f, 0f);
        Banc(5.2f, -6.6f, 0f);
        Jardiniere(-3.4f, -6.4f, 1.8f, 0.7f, "Rouge");
        Jardiniere(2.8f, -6.4f, 1.8f, 0.7f, "Rouge");
        Topiaire(-7.9f, -7.4f);
        foreach (float z in new[] { -7.4f, -4.4f, -1.2f, 2f })
            Topiaire(7.9f, z);
    }

    #endregion
}
