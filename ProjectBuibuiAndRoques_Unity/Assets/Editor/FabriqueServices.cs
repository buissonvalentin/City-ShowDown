using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Atelier;

/// <summary>
/// Construit les modèles 3D des bâtiments de services : station d'épuration, marché couvert, gare routière,
/// ferme solaire et médiathèque sont dessinés par le code ; hôpital, hôtel et banque reprennent un bâtiment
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
        Fabriquer("StationEpuration", "Assets/Prefabs/Tertiaire/Administratif/StationEpuration.prefab", "Station d'épuration", 3, 1, Type.BatimentAdministartif, DessinerLaStation);
        Fabriquer("MarcheCouvert", "Assets/Prefabs/Secondaire/Commerce/MarcheCouvert.prefab", "Marché couvert", 2, 1, Type.Commercant, DessinerLeMarche);
        Fabriquer("GareRoutiere", "Assets/Prefabs/Tertiaire/Administratif/GareRoutiere.prefab", "Gare routière", 3, 2, Type.BatimentAdministartif, DessinerLaGare, GarerLesCars);
        Fabriquer("FermeSolaire", "Assets/Prefabs/Secondaire/CompagnieElectricite/FermeSolaire.prefab", "Ferme solaire", 4, 1, Type.CompagnieElectricite, DessinerLaFermeSolaire);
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

    #region Station d'épuration (3 × 3 cases)

    static void DessinerLaStation()
    {
        Pose("Beton", 0f, 0f, 0f, 25.8f, sol, 25.8f);

        // Deux clarificateurs ronds, avec leur pont racleur.
        // Entre les deux bassins, une allée mène du portail aux bassins d'aération.
        float[] xs = { -7.0f, 5.2f };
        for (int i = 0; i < xs.Length; i++)
        {
            float x = xs[i], z = -6.4f;
            Cylindre("Beton", x, sol, z, 4.8f, 1.3f, 20);
            Cylindre("Bassin", x, sol + 1.3f, z, 4.25f, 0.05f, 20);
            Cylindre("Metal", x, sol + 1.3f, z, 0.45f, 0.9f, 8);
            if (i == 0)
            {
                Pose("Metal", x, sol + 1.75f, z, 9.4f, 0.14f, 0.6f);
                Pose("Jaune", x, sol + 2.35f, z - 0.3f, 9.4f, 0.06f, 0.06f);
                Pose("Jaune", x, sol + 2.35f, z + 0.3f, 9.4f, 0.06f, 0.06f);
            }
            else
            {
                Pose("Metal", x, sol + 1.75f, z, 0.6f, 0.14f, 9.4f);
                Pose("Jaune", x - 0.3f, sol + 2.35f, z, 0.06f, 0.06f, 9.4f);
                Pose("Jaune", x + 0.3f, sol + 2.35f, z, 0.06f, 0.06f, 9.4f);
            }
        }

        // Bassins d'aération : trois couloirs d'eau brune, une passerelle en travers.
        Pose("Beton", -5.2f, sol, 6.6f, 13.6f, 1.7f, 9.4f);
        foreach (float z in new[] { 3.75f, 6.6f, 9.45f })
            Pose("Vase", -5.2f, sol + 1.7f, z, 12.6f, 0.05f, 2.2f);
        Pose("Metal", -5.2f, sol + 1.85f, 6.6f, 0.9f, 0.08f, 9.6f);
        Pose("Jaune", -5.65f, sol + 2.6f, 6.6f, 0.06f, 0.06f, 9.6f);
        Pose("Jaune", -4.75f, sol + 2.6f, 6.6f, 0.06f, 0.06f, 9.6f);
        foreach (float z in new[] { 2.0f, 6.6f, 11.2f })
        {
            Pose("Jaune", -5.65f, sol + 1.9f, z, 0.06f, 0.75f, 0.06f);
            Pose("Jaune", -4.75f, sol + 1.9f, z, 0.06f, 0.75f, 0.06f);
        }

        // Bâtiment de commande.
        Pose("Enduit", 7.6f, sol, 7.4f, 7.2f, 4.4f, 7.6f);
        Pose("Toit", 7.6f, sol + 4.4f, 7.4f, 7.7f, 0.3f, 8.1f);
        Pose("Bleu", 7.6f, sol + 3.5f, 3.56f, 7.2f, 0.4f, 0.1f);
        Pose("Sombre", 5.4f, sol, 3.55f, 1.3f, 2.4f, 0.12f);
        Pose("Vitre", 8.8f, sol + 1.2f, 3.55f, 3.4f, 1.5f, 0.12f);
        Pose("Vitre", 11.24f, sol + 1.2f, 7.4f, 0.12f, 1.5f, 4.4f);

        // Digesteur et cuve à boues.
        Cylindre("Enduit", 10.9f, sol, -10.9f, 1.7f, 5.2f, 12);
        Cone("Toit", 10.9f, sol + 5.2f, -10.9f, 1.85f, 1.1f, 12);
        Cylindre("Enduit", 11.2f, sol, -0.9f, 1.4f, 3.6f, 12);
        Cone("Toit", 11.2f, sol + 3.6f, -0.9f, 1.55f, 0.8f, 12);

        // Canalisations entre les bassins.
        Pose("Fonte", -7.0f, sol, 0.15f, 0.6f, 0.6f, 3.6f);
        Pose("Fonte", 5.2f, sol, 1.0f, 0.6f, 0.6f, 5.2f);

        // Muret sur la rue, ouvert devant l'entrée.
        Pose("Pierre", -7.6f, sol, -12.6f, 10.4f, 0.8f, 0.3f);
        Pose("Pierre", 6.75f, sol, -12.6f, 12.3f, 0.8f, 0.3f);
    }

    #endregion

    #region Marché couvert (2 × 2 cases)

    static void DessinerLeMarche()
    {
        Pose("Pave", 0f, 0f, 0f, 17.2f, sol, 17.2f);
        const float avant = -3f, arriere = 7.6f, milieu = 2.3f;

        // La halle : poteaux de fonte, murets de brique, grand toit de tuiles et lanterneau vitré.
        float[] xs = { -6.5f, -2.17f, 2.17f, 6.5f };
        float[] zs = { avant, 0.53f, 4.07f, arriere };
        foreach (float x in xs)
            foreach (float z in zs)
            {
                bool bord = x == xs[0] || x == xs[3] || z == zs[0] || z == zs[3];
                if (bord) Pose("Fonte", x, sol, z, 0.36f, 5.0f, 0.36f);
            }
        Pose("Brique", -6.5f, sol, milieu, 0.3f, 1.3f, 10.6f);
        Pose("Brique", 6.5f, sol, milieu, 0.3f, 1.3f, 10.6f);
        Pose("Brique", 0f, sol, arriere, 13f, 1.3f, 0.3f);
        Pose("Fonte", 0f, sol + 4.6f, avant, 13.4f, 0.4f, 0.3f);
        Pose("Fonte", 0f, sol + 4.6f, arriere, 13.4f, 0.4f, 0.3f);
        Pose("Fonte", -6.5f, sol + 4.6f, milieu, 0.3f, 0.4f, 10.6f);
        Pose("Fonte", 6.5f, sol + 4.6f, milieu, 0.3f, 0.4f, 10.6f);
        Pose("Creme", 0f, sol + 3.7f, avant - 0.08f, 6.4f, 0.9f, 0.12f);
        ToitDeuxPans("Tuile", "Enduit", 0f, sol + 5.0f, milieu, 14.4f, 12.0f, 2.6f);
        Pose("Vitre", 0f, sol + 7.0f, milieu, 8.0f, 1.2f, 2.2f);
        ToitDeuxPans("Tuile", "Enduit", 0f, sol + 8.2f, milieu, 8.6f, 2.9f, 0.7f);

        // Étals sous la halle.
        string[] cageots = { "Orange", "Vert", "Rouge", "Jaune" };
        int n = 0;
        foreach (float x in new[] { -3.7f, 0f, 3.7f })
            foreach (float z in new[] { 0.4f, 4.6f })
            {
                Pose("Bois", x, sol, z, 2.5f, 0.9f, 1.2f);
                Pose(cageots[n++ % 4], x - 0.65f, sol + 0.9f, z, 0.9f, 0.35f, 0.9f);
                Pose(cageots[n++ % 4], x + 0.55f, sol + 0.9f, z, 0.9f, 0.3f, 0.9f);
            }

        // Étals de plein air devant, sous leurs auvents rayés.
        int i = 0;
        foreach (float x in new[] { -5.6f, 0f, 5.6f })
        {
            const float z = -6.3f;
            Pose("Bois", x, sol, z, 2.6f, 0.9f, 1.3f);
            Pose(cageots[(i + 1) % 4], x - 0.7f, sol + 0.9f, z, 0.9f, 0.35f, 0.9f);
            Pose(cageots[(i + 2) % 4], x + 0.6f, sol + 0.9f, z, 0.9f, 0.3f, 0.9f);
            foreach (float dx in new[] { -1.4f, 1.4f })
            {
                Pose("Bois", x + dx, sol, z - 1.0f, 0.1f, 2.0f, 0.1f);
                Pose("Bois", x + dx, sol, z + 1.0f, 0.1f, 2.6f, 0.1f);
            }
            Incline(i % 2 == 0 ? "Rouge" : "Creme", "Bois", x, z, 3.1f, 2.3f, sol + 2.0f, sol + 2.6f);
            i++;
        }
    }

    #endregion

    #region Gare routière (3 × 3 cases)

    static readonly float[] quais = { -7.2f, 0f, 7.2f };

    static void DessinerLaGare()
    {
        Pose("Bitume", 0f, 0f, 0f, 25.8f, sol, 25.8f);

        // Le bâtiment des voyageurs, au fond : hall vitré sous une grande casquette.
        Pose("Enduit", 0f, sol, 9.2f, 19f, 4.6f, 6f);
        Pose("Toit", 0f, sol + 4.6f, 8.5f, 20.6f, 0.35f, 8.4f);
        Pose("Vitre", 0f, sol + 0.5f, 6.15f, 15f, 3.0f, 0.12f);
        for (float x = -7.5f; x <= 7.6f; x += 2.5f)
            Pose("Sombre", x, sol + 0.5f, 6.1f, 0.12f, 3.0f, 0.14f);
        Pose("Sombre", 0f, sol, 6.06f, 2.3f, 2.7f, 0.14f);
        Pose("Bleu", 0f, sol + 3.75f, 6.12f, 19f, 0.6f, 0.12f);
        Pose("Vitre", 9.56f, sol + 1.4f, 9.2f, 0.12f, 1.8f, 3.6f);
        // Totem de la gare.
        Pose("Bleu", -11.4f, sol, 3.4f, 1.0f, 8.2f, 1.0f);
        Pose("Blanc", -11.4f, sol + 6.4f, 2.86f, 0.8f, 1.1f, 0.08f);

        // Trois quais abrités, perpendiculaires à la rue.
        foreach (float x in quais)
        {
            Pose("Beton", x, sol, -3.6f, 2.6f, 0.22f, 14f);
            Pose("Blanc", x, sol + 3.9f, -3.6f, 3.6f, 0.22f, 13.4f);
            foreach (float z in new[] { -9.4f, -3.6f, 2.2f })
                Pose("Metal", x, sol + 0.22f, z, 0.26f, 3.7f, 0.26f);
            Pose("Bois", x, sol + 0.22f, -0.7f, 0.5f, 0.5f, 2.2f);
            Pose("Bois", x, sol + 0.22f, -6.5f, 0.5f, 0.5f, 2.2f);
            Pose("Jaune", x - 1.45f, sol, -3.6f, 0.14f, 0.04f, 14f);
            Pose("Jaune", x + 1.45f, sol, -3.6f, 0.14f, 0.04f, 14f);
        }
    }

    static void GarerLesCars(Transform racine)
    {
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Bus_Color01.prefab", "Car 1", 9.4f, new Vector3(-3.6f, sol, -4.4f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_School Bus.prefab", "Car 2", 9.0f, new Vector3(3.6f, sol, -2.6f), 180f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Taxi.prefab", "Taxi", 4.2f, new Vector3(10.9f, sol, -8.6f), 0f);
    }

    #endregion

    #region Ferme solaire (4 × 4 cases)

    static void DessinerLaFermeSolaire()
    {
        Pose("Herbe", 0f, 0f, 0f, 34.4f, sol, 34.4f);
        Pose("Gravier", -14.3f, sol, -3.1f, 4.4f, 0.04f, 28.2f);
        Pose("Metal", -16.4f, sol, -16.9f, 0.2f, 1.8f, 0.2f);
        Pose("Metal", -12.0f, sol, -16.9f, 0.2f, 1.8f, 0.2f);

        // Sept rangées de quatre tables de panneaux, inclinées vers la rue.
        for (int rang = 0; rang < 7; rang++)
        {
            float z = -13.2f + rang * 4.4f;
            foreach (float x in new[] { -7.55f, -0.85f, 5.85f, 12.55f })
            {
                Incline("Panneau", "Metal", x, z, 6.1f, 2.9f, sol + 0.7f, sol + 2.1f);
                Incline("Blanc", "Metal", x, z, 6.3f, 3.1f, sol + 0.62f, sol + 2.12f);
                foreach (float dx in new[] { -2.3f, 2.3f })
                {
                    Pose("Metal", x + dx, sol, z - 0.95f, 0.16f, 0.75f, 0.16f);
                    Pose("Metal", x + dx, sol, z + 0.95f, 0.16f, 1.65f, 0.16f);
                }
            }
        }

        // Local technique et transformateur.
        Pose("Enduit", -14.3f, sol, 13.6f, 4.4f, 3.2f, 5.0f);
        Pose("Toit", -14.3f, sol + 3.2f, 13.6f, 4.9f, 0.25f, 5.5f);
        Pose("Sombre", -14.3f, sol, 11.06f, 1.2f, 2.3f, 0.12f);
        Pose("Jaune", -14.3f, sol + 2.5f, 11.06f, 0.5f, 0.5f, 0.08f);
        Pose("Fonte", -14.3f, sol, -12.6f, 2.6f, 2.0f, 2.0f);
        foreach (float dx in new[] { -0.8f, 0f, 0.8f })
            Cylindre("Blanc", -14.3f + dx, sol + 2.0f, -12.6f, 0.13f, 0.6f, 6);

        // Clôture légère autour du champ.
        for (float p = -16.9f; p <= 16.95f; p += 4.225f)
        {
            if (p < -16.5f || p > -12.1f) Pose("Metal", p, sol, -16.9f, 0.14f, 1.5f, 0.14f);
            Pose("Metal", p, sol, 16.9f, 0.14f, 1.5f, 0.14f);
            Pose("Metal", -16.9f, sol, p, 0.14f, 1.5f, 0.14f);
            Pose("Metal", 16.9f, sol, p, 0.14f, 1.5f, 0.14f);
        }
        foreach (float h in new[] { 0.75f, 1.4f })
        {
            // Côté rue, la clôture s'ouvre devant l'allée de gravier : c'est le portail.
            Pose("Metal", -16.65f, sol + h, -16.9f, 0.5f, 0.06f, 0.06f);
            Pose("Metal", 2.45f, sol + h, -16.9f, 28.9f, 0.06f, 0.06f);
            Pose("Metal", 0f, sol + h, 16.9f, 33.8f, 0.06f, 0.06f);
            Pose("Metal", -16.9f, sol + h, 0f, 0.06f, 0.06f, 33.8f);
            Pose("Metal", 16.9f, sol + h, 0f, 0.06f, 0.06f, 33.8f);
        }
    }

    #endregion

    #region Médiathèque (2 × 2 cases)

    static void DessinerLaMediatheque()
    {
        Pose("Pave", 0f, 0f, 0f, 17.2f, sol, 17.2f);

        // Rez-de-chaussée vitré.
        Pose("Enduit", -0.6f, sol, 2.4f, 13f, 3.6f, 10f);
        Pose("Vitre", -0.6f, sol + 0.3f, -2.66f, 11.8f, 3.0f, 0.12f);
        for (float x = -6.4f; x <= 5.3f; x += 1.93f)
            Pose("Sombre", x, sol + 0.3f, -2.7f, 0.1f, 3.0f, 0.14f);
        Pose("Vitre", 5.96f, sol + 0.3f, 0.6f, 0.12f, 3.0f, 5.4f);
        Pose("Sombre", 2.6f, sol, -2.74f, 1.8f, 2.5f, 0.14f);

        // Étage habillé de bois, en porte-à-faux sur la rue, avec ses brise-soleil de couleur.
        Pose("Bois", -1.4f, sol + 3.6f, 1.6f, 11.4f, 3.4f, 10.4f);
        Pose("Vitre", -1.4f, sol + 4.5f, -3.66f, 8.6f, 1.5f, 0.12f);
        string[] lames = { "Jaune", "Rouge", "Bleu" };
        for (int i = 0; i < 7; i++)
            Pose(lames[i % 3], -5.3f + i * 1.3f, sol + 4.2f, -3.9f, 0.14f, 2.1f, 0.45f);
        Pose("Vitre", 4.36f, sol + 4.5f, 0.8f, 0.12f, 1.5f, 5.6f);
        Pose("Toit", -1.4f, sol + 7.0f, 1.6f, 10.8f, 0.08f, 9.8f);
        Pyramide("Vitre", -4.2f, sol + 7.08f, 1.6f, 2.4f, 1.0f);
        Pyramide("Vitre", 0.8f, sol + 7.08f, 1.6f, 2.4f, 1.0f);
        Pose("Toit", 5.1f, sol + 3.6f, 0.6f, 1.5f, 0.08f, 6.2f);

        // Tour de l'escalier, à l'arrière.
        Pose("Enduit", 4.9f, sol, 6.0f, 2.8f, 8.8f, 2.8f);
        Pose("Sombre", 6.32f, sol + 1.2f, 6.0f, 0.1f, 6.4f, 0.6f);
        Pose("Toit", 4.9f, sol + 8.8f, 6.0f, 3.1f, 0.25f, 3.1f);

        // Parvis : auvent d'entrée, banc, arceaux à vélos et une pile de livres géants.
        Pose("Rouge", 2.6f, sol + 2.6f, -3.6f, 2.8f, 0.15f, 1.8f);
        Pose("Bois", -4.6f, sol, -6.3f, 2.6f, 0.45f, 0.6f);
        foreach (float x in new[] { -0.6f, 0.1f, 0.8f })
        {
            Pose("Metal", x, sol, -6.9f, 0.07f, 0.8f, 0.07f);
            Pose("Metal", x, sol, -6.1f, 0.07f, 0.8f, 0.07f);
            Pose("Metal", x, sol + 0.8f, -6.5f, 0.07f, 0.07f, 0.87f);
        }
        Pose("Rouge", -7.0f, sol, -6.4f, 1.7f, 0.4f, 1.3f);
        Pose("Jaune", -6.9f, sol + 0.4f, -6.5f, 1.5f, 0.35f, 1.2f);
        Pose("Bleu", -7.05f, sol + 0.75f, -6.35f, 1.3f, 0.3f, 1.1f);
    }

    static void PlanterDevantLaMediatheque(Transform racine)
    {
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_01.prefab", "Arbre", 3.4f, new Vector3(6.6f, sol, -6.2f), 0f);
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
