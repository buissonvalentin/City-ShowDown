using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Atelier;

/// <summary>
/// Construit les modèles 3D des bâtiments de services : station d'épuration, marché couvert, gare routière,
/// ferme solaire et médiathèque sont dessinés par le code (formes de l'atelier, arbres et véhicules du pack) ; hôpital, hôtel et banque reprennent un bâtiment
/// du pack SimplePoly, posé sur une parcelle aménagée par le code. Chaque modèle devient un prefab ordinaire.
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
        Fabriquer("Hopital", "Assets/Prefabs/Tertiaire/Administratif/Hopital.prefab", "Hôpital", 3, 2, Type.BatimentAdministartif, DessinerLaCourDeLHopital, InstallerLHopital);
        Fabriquer("Hotel", "Assets/Prefabs/Tertiaire/Tourisme/Hotel.prefab", "Hôtel", 3, 2, Type.Tourisme, DessinerLeJardinDeLHotel, InstallerLHotel);
        Fabriquer("Banque", "Assets/Prefabs/Tertiaire/Administratif/Banque.prefab", "Banque", 2, 2, Type.BatimentAdministartif, DessinerLeParvisDeLaBanque, InstallerLaBanque);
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

    #region Hôpital (3 × 3 cases, bâtiment du pack)

    static void DessinerLaCourDeLHopital()
    {
        Pose("Beton", 0f, 0f, 0f, 25.8f, sol, 25.8f);
        // Dépose-minute des ambulances, sur le côté.
        Pose("Bitume", 9.0f, sol, 3.0f, 6.4f, 0.05f, 17f);
        foreach (float z in new[] { -2.5f, 1.5f, 5.5f, 9.5f })
            Pose("Blanc", 9.0f, sol + 0.05f, z, 5.2f, 0.03f, 0.16f);
        // Totem à croix rouge.
        Pose("Blanc", 10.4f, sol, -11.0f, 1.7f, 4.4f, 0.5f);
        Pose("Rouge", 10.4f, sol + 2.7f, -11.29f, 0.42f, 1.3f, 0.08f);
        Pose("Rouge", 10.4f, sol + 3.14f, -11.29f, 1.3f, 0.42f, 0.08f);
        // Haies le long de la rue, de part et d'autre de l'allée d'entrée.
        Pose("Haie", -8.6f, sol, -12.2f, 6.4f, 0.9f, 0.9f);
        Pose("Haie", 1.8f, sol, -12.2f, 6.4f, 0.9f, 0.9f);
    }

    static void InstallerLHopital(Transform racine)
    {
        // Le modèle du pack a son entrée sur le côté : on le tourne pour qu'elle donne sur la rue.
        AjouterModele(racine, Pack + "SPB_Hospital.prefab", "Batiment", 20f, new Vector3(-3.4f, sol, 2.6f), 90f, false);
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_01.prefab", "Arbre 1", 3.0f, new Vector3(-9.6f, sol, -9.6f), 0f);
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_02.prefab", "Arbre 2", 3.0f, new Vector3(3.2f, sol, -9.6f), 40f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture", 4.3f, new Vector3(9.0f, sol, 3.5f), 90f);
    }

    #endregion

    #region Hôtel (3 × 3 cases, bâtiment du pack)

    static void DessinerLeJardinDeLHotel()
    {
        Pose("Pave", 0f, 0f, 0f, 25.8f, sol, 25.8f);
        // Piscine le long du bâtiment, transats et parasols côté rue.
        Pose("Pierre", 7.8f, sol, 4.6f, 6.6f, 0.25f, 11.4f);
        Pose("Bassin", 7.8f, sol + 0.25f, 4.6f, 5.4f, 0.04f, 10.2f);
        string[] toiles = { "Rouge", "Jaune", "Blanc" };
        float[] xs = { 4.6f, 7.4f, 10.2f };
        for (int i = 0; i < xs.Length; i++)
        {
            Cylindre("Metal", xs[i], sol, -5.4f, 0.06f, 2.3f, 6);
            Cone(toiles[i], xs[i], sol + 2.0f, -5.4f, 1.25f, 0.6f, 8);
            Pose("Blanc", xs[i] - 0.6f, sol, -3.4f, 0.7f, 0.3f, 1.9f);
            Pose("Blanc", xs[i] + 0.6f, sol, -3.4f, 0.7f, 0.3f, 1.9f);
        }
        Pose("Haie", -8.6f, sol, -12.3f, 7.4f, 0.8f, 0.7f);
        Pose("Haie", 7.2f, sol, -12.3f, 10.6f, 0.8f, 0.7f);
    }

    static void InstallerLHotel(Transform racine)
    {
        // Comme l'hôpital : l'entrée du modèle du pack est sur le côté, on la tourne vers la rue.
        AjouterModele(racine, Pack + "SPB_Hotel.prefab", "Batiment", 20f, new Vector3(-4.6f, sol, 2.6f), 90f, false);
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_Palm_01.prefab", "Palmier 1", 2.6f, new Vector3(4.2f, sol, -10.0f), 0f);
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_Palm_02.prefab", "Palmier 2", 2.6f, new Vector3(10.6f, sol, -9.6f), 60f);
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_Palm_01.prefab", "Palmier 3", 2.4f, new Vector3(-10.8f, sol, -10.2f), 120f);
    }

    #endregion

    #region Banque (2 × 2 cases, bâtiment du pack)

    static void DessinerLeParvisDeLaBanque()
    {
        Pose("Pierre", 0f, 0f, 0f, 17.2f, sol, 17.2f);
        // Deux mâts sur la rue, un distributeur, une haie taillée le long du bâtiment.
        foreach (float x in new[] { 3.4f, 7.4f })
        {
            Cylindre("Metal", x, sol, -7.4f, 0.08f, 6.6f, 6);
            Pose("Bleu", x - 0.7f, sol + 5.6f, -7.4f, 1.3f, 0.85f, 0.05f);
        }
        Pose("Sombre", 5.4f, sol, -4.4f, 1.0f, 2.1f, 0.8f);
        Pose("Vitre", 5.4f, sol + 1.1f, -4.83f, 0.6f, 0.5f, 0.06f);
        Pose("Jaune", 5.4f, sol + 2.1f, -4.4f, 1.2f, 0.2f, 1.0f);
        Pose("Haie", 3.2f, sol, 2.6f, 1.0f, 0.8f, 9.6f);
    }

    static void InstallerLaBanque(Transform racine)
    {
        // Comme l'hôpital : l'entrée du modèle du pack est sur le côté, on la tourne vers la rue.
        AjouterModele(racine, Pack + "SPB_Bank.prefab", "Batiment", 14.6f, new Vector3(-3.0f, sol, 0.9f), 90f, false);
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_01.prefab", "Arbre", 2.8f, new Vector3(6.2f, sol, 4.6f), 0f);
    }

    #endregion
}
