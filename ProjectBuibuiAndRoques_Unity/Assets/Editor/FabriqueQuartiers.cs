using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Atelier;

/// <summary>
/// Construit, par le code, les modèles 3D des grands ensembles (Poor Dream, Clos des Tilleuls, Pool Résidence)
/// et de la desserte (gare ferroviaire, aéroport). Chacun devient un prefab ordinaire. Les bâtiments sont ceux
/// des packs du projet (immeubles à balcons, aérogare, tour de contrôle, hangar, piste, avions) ; l'atelier
/// dessine le terrain (parkings, pelouses, bassin, allées, mobilier) et la gare, qui n'est plus celle du pack. Relancer l'outil réécrit maillages,
/// matériaux et prefabs sans changer leurs identifiants.
/// </summary>
public static class FabriqueQuartiers
{
    const string Modeles = "Assets/Modeles";
    const string Materiaux = "Assets/Modeles/Materiaux";
    const string Arbres = "Assets/SimplePoly World/Prefab/Natures/Tree/";
    const string Voitures = "Assets/Prefabs/Vehicules/Voitures/";
    const string Immeubles = "Assets/SimplePoly World/Prefab/Urban/Buildings/";
    const string Aerodrome = "Assets/SimplePoly World/Prefab/Urban/Airport/";
    const string Avions = "Assets/SimplePoly World/Prefab/Urban/Vehicles/Air/";
    const string GareDuPack = "Assets/SimplePoly World/Prefab/Urban/Train Station/";
    const string Mobilier = "Assets/SimplePoly World/Prefab/Urban/Props/City Props/";
    const float sol = 0.3f;

    static readonly Dictionary<string, Color> couleurs = new Dictionary<string, Color>
    {
        { "Beton", new Color(0.62f, 0.62f, 0.63f) },
        { "Bitume", new Color(0.30f, 0.31f, 0.34f) },
        { "Pave", new Color(0.70f, 0.66f, 0.60f) },
        { "Enduit", new Color(0.90f, 0.88f, 0.83f) },
        { "Pierre", new Color(0.88f, 0.85f, 0.78f) },
        { "Brique", new Color(0.70f, 0.27f, 0.21f) },
        { "BrunNoir", new Color(0.24f, 0.19f, 0.17f) },
        { "Toit", new Color(0.33f, 0.35f, 0.40f) },
        { "Tuile", new Color(0.72f, 0.36f, 0.25f) },
        { "Vitre", new Color(0.42f, 0.55f, 0.66f) },
        { "Sombre", new Color(0.20f, 0.20f, 0.23f) },
        { "Metal", new Color(0.55f, 0.57f, 0.60f) },
        { "Bassin", new Color(0.25f, 0.62f, 0.78f) },
        { "Herbe", new Color(0.47f, 0.62f, 0.35f) },
        { "Haie", new Color(0.28f, 0.45f, 0.25f) },
        { "Gravier", new Color(0.72f, 0.70f, 0.64f) },
        { "Jaune", new Color(0.88f, 0.74f, 0.26f) },
        { "Rouge", new Color(0.80f, 0.16f, 0.13f) },
        { "Blanc", new Color(0.95f, 0.95f, 0.93f) },
        { "Bleu", new Color(0.20f, 0.38f, 0.62f) },
        { "Creme", new Color(0.93f, 0.88f, 0.72f) },
        { "TuileOrange", new Color(0.82f, 0.43f, 0.27f) },
        { "Ocre", new Color(0.91f, 0.82f, 0.64f) },
        { "BoisClair", new Color(0.74f, 0.50f, 0.28f) },
        { "Zinc", new Color(0.44f, 0.54f, 0.53f) },
        { "Fonte", new Color(0.20f, 0.36f, 0.30f) },
    };

    static void Fabriquer(string dossier, string cheminPrefab, string nomCatalogue, int taille, int niveau, Type type, System.Action dessin, System.Action<Transform> ajouts = null)
    {
        Commencer();
        dessin();
        int sommets;
        GameObject racine = Assembler(dossier, Modeles + "/" + dossier, Materiaux, couleurs, out sommets);
        if (ajouts != null) ajouts(racine.transform);
        Enregistrer(racine, cheminPrefab, nomCatalogue, taille, niveau, type, sommets);
    }

    [MenuItem("City ShowDown/Construire les grands ensembles, la gare et l'aéroport")]
    public static void Construire()
    {
        Fabriquer("PoorDream", "Assets/Prefabs/Logements/Ouvriere/PoorDream.prefab", "Poor Dream", 6, 3, Type.Logement, DessinerPoorDream, InstallerPoorDream);
        Fabriquer("ClosDesTilleuls", "Assets/Prefabs/Logements/Moyenne/ClosDesTilleuls.prefab", "Clos des Tilleuls", 6, 3, Type.Logement, DessinerLeClos, PlanterLeClos);
        Fabriquer("PoolResidence", "Assets/Prefabs/Logements/Aisee/PoolResidence.prefab", "Pool Résidence", 9, 3, Type.Logement, DessinerPoolResidence, PlanterLaResidence);
        Fabriquer("GareFerroviaire", "Assets/Prefabs/Tertiaire/Tourisme/GareFerroviaire.prefab", "Gare ferroviaire", 4, 2, Type.Tourisme, DessinerLaGare, InstallerLaGare);
        Fabriquer("Aeroport", "Assets/Prefabs/Tertiaire/Tourisme/Aeroport.prefab", "Aéroport", 10, 3, Type.Tourisme, DessinerLAeroport, InstallerLAeroport);
    }

    /// <summary>Un lampadaire : un mât sombre et sa lanterne.</summary>
    static void Lampadaire(float x, float z, float versX, float versZ)
    {
        Cylindre("Sombre", x, sol, z, 0.1f, 5.5f, 6);
        Pose("Sombre", x + versX * 0.6f, sol + 5.4f, z + versZ * 0.6f, 0.2f + Mathf.Abs(versX) * 1.2f, 0.12f, 0.2f + Mathf.Abs(versZ) * 1.2f);
        Pose("Jaune", x + versX * 1.1f, sol + 5.28f, z + versZ * 1.1f, 0.4f, 0.12f, 0.4f);
    }

    /// <summary>Un banc de bois sur deux pieds de fonte (l'assise est à 0,45 m).</summary>
    static void Banc(float x, float z, bool leLongDeX)
    {
        float l = leLongDeX ? 2.2f : 0.6f, p = leLongDeX ? 0.6f : 2.2f;
        Pose("Sombre", x - (leLongDeX ? 0.8f : 0f), sol, z - (leLongDeX ? 0f : 0.8f), 0.14f, 0.4f, 0.14f);
        Pose("Sombre", x + (leLongDeX ? 0.8f : 0f), sol, z + (leLongDeX ? 0f : 0.8f), 0.14f, 0.4f, 0.14f);
        Pose("BrunNoir", x, sol + 0.38f, z, l, 0.1f, p);
    }

    /// <summary>Un massif : une bordure de pierre, de la terre, des fleurs.</summary>
    static void Massif(float x, float z, float largeur, float profondeur, string fleurs)
    {
        Pose("Pierre", x, sol, z, largeur, 0.3f, profondeur);
        Pose("Haie", x, sol + 0.3f, z, largeur - 0.4f, 0.25f, profondeur - 0.4f);
        for (float dx = -largeur / 2f + 0.7f; dx <= largeur / 2f - 0.6f; dx += 1.1f)
            Pose(fleurs, x + dx, sol + 0.55f, z, 0.45f, 0.22f, Mathf.Min(0.45f, profondeur - 0.6f));
    }

    static void Immeuble(Transform racine, string modele, string nom, float longueur, float x, float z, float cap)
    {
        AjouterModele(racine, Immeubles + modele + ".prefab", nom, longueur, new Vector3(x, sol, z), cap, false);
    }

    static void Arbre(Transform racine, string essence, string nom, float taille, float x, float z, float cap)
    {
        AjouterModele(racine, Arbres + "SPW_Natures_" + essence + ".prefab", nom, taille, new Vector3(x, sol, z), cap);
    }

    #region Poor Dream (6 × 6 cases) : trois barres et un petit parking

    static void DessinerPoorDream()
    {
        Pose("Beton", 0f, 0f, 0f, 57.6f, sol, 57.6f);
        // Le parking, côté rue.
        Pose("Bitume", 0f, sol, -21f, 52f, 0.05f, 12f);
        for (float x = -24f; x <= 24f; x += 4f)
            Pose("Blanc", x, sol + 0.05f, -21f, 0.16f, 0.03f, 5f);
        // Les allées qui mènent du parking aux halls, et le trottoir devant les tours.
        Pose("Pave", 0f, sol, -11.6f, 56f, 0.05f, 6.2f);
        foreach (float x in new[] { -20.2f, 0f, 20.2f })
            Pose("Pave", x, sol, 7f, 3f, 0.05f, 9f);
        // Entre les tours : deux pelouses et leurs bancs.
        foreach (float x in new[] { -9.75f, 9.75f })
        {
            Pose("Herbe", x, sol, 8f, 4.6f, 0.06f, 30f);
            Pose("Beton", x, sol + 0.06f, 2f, 2.2f, 0.45f, 0.6f);
            Pose("Beton", x, sol + 0.06f, 14f, 2.2f, 0.45f, 0.6f);
        }
        // Au fond : une bande de pelouse, l'aire de jeux et les bacs à ordures.
        Pose("Herbe", 0f, sol, 25.6f, 56f, 0.06f, 5.6f);
        Pose("Gravier", 0f, sol + 0.06f, 25.6f, 9f, 0.04f, 4.4f);
        Pose("Rouge", -2.4f, sol + 0.1f, 25.6f, 0.2f, 2.1f, 0.2f);          // le portique de la balançoire
        Pose("Rouge", 0.4f, sol + 0.1f, 25.6f, 0.2f, 2.1f, 0.2f);
        Pose("Rouge", -1f, sol + 2.2f, 25.6f, 3.2f, 0.16f, 0.2f);
        Pose("Jaune", -1.7f, sol + 0.6f, 25.6f, 0.5f, 0.08f, 0.3f);
        Pose("Jaune", -0.3f, sol + 0.6f, 25.6f, 0.5f, 0.08f, 0.3f);
        Incline("Bleu", "Metal", 3f, 25.6f, 1f, 3.2f, 1.9f, 0.2f);          // le toboggan
        Lampadaire(-18f, -14.6f, 0f, -1f);
        Lampadaire(0f, -14.6f, 0f, -1f);
        Lampadaire(18f, -14.6f, 0f, -1f);
        Lampadaire(-9.75f, 22f, 0f, -1f);
        Lampadaire(9.75f, 22f, 0f, -1f);
    }

    /// <summary>Six tours à balcons, sur deux rangs ; les voitures au pied, les arbres au fond.</summary>
    static void InstallerPoorDream(Transform racine)
    {
        // Premier rang, face à la rue ; second rang derrière, un peu plus haut.
        Immeuble(racine, "SPW_Urban_Bldg_06_Color01", "Tour 1", 15.4f, -20.2f, -3.6f, 180f);
        Immeuble(racine, "SPW_Urban_Bldg_06_Color02", "Tour 2", 14.4f, 0f, -3.6f, 180f);
        Immeuble(racine, "SPW_Urban_Bldg_06_Color01", "Tour 3", 15.4f, 20.2f, -3.6f, 180f);
        Immeuble(racine, "SPW_Urban_Bldg_06_Color02", "Tour 4", 16.1f, -20.2f, 16.6f, 180f);
        Immeuble(racine, "SPW_Urban_Bldg_06_Color01", "Tour 5", 16.1f, 0f, 16.6f, 180f);
        Immeuble(racine, "SPW_Urban_Bldg_06_Color02", "Tour 6", 16.1f, 20.2f, 16.6f, 180f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 1", 4.3f, new Vector3(-18f, sol, -21f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color02.prefab", "Voiture 2", 4.3f, new Vector3(-2f, sol, -21f), 180f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Pick Up Truck_Color02.prefab", "Voiture 3", 4.6f, new Vector3(14f, sol, -21f), 0f);
        int n = 0;
        foreach (float x in new[] { -24f, -14f, 14f, 24f })
            Arbre(racine, n % 2 == 0 ? "Tree_01" : "Tree_02", "Arbre " + (++n), 3.2f, x, 25.8f, n * 53f);
        AjouterModele(racine, Mobilier + "SPW_Urban_Props_Dumpster_01.prefab", "Benne 1", 2.2f, new Vector3(-26.6f, sol, -12.4f), 90f);
        AjouterModele(racine, Mobilier + "SPW_Urban_Props_Dumpster_02.prefab", "Benne 2", 2.2f, new Vector3(26.6f, sol, -12.4f), 90f);
    }

    #endregion

    #region Clos des Tilleuls (6 × 6 cases) : quatre petits immeubles à toit de tuile autour d'un square

    static void DessinerLeClos()
    {
        Pose("Herbe", 0f, 0f, 0f, 57.6f, sol, 57.6f);
        Pose("Pave", 0f, sol, -21f, 5f, 0.05f, 15.6f);
        Pose("Gravier", 0f, sol, 1f, 18f, 0.05f, 18f);
        Pose("Pierre", 0f, sol + 0.05f, 1f, 3f, 0.6f, 3f);       // la fontaine du square
        Pose("Bassin", 0f, sol + 0.65f, 1f, 2.4f, 0.05f, 2.4f);
        // Quatre bancs autour de la fontaine, deux massifs à l'entrée, des lanternes aux coins du square.
        Banc(0f, -5.4f, true);
        Banc(0f, 7.4f, true);
        Banc(-6.2f, 1f, false);
        Banc(6.2f, 1f, false);
        Massif(-5.4f, -24f, 5f, 1.6f, "Rouge");
        Massif(5.4f, -24f, 5f, 1.6f, "Jaune");
        Lampadaire(-8.4f, -7.4f, 1f, 0f);
        Lampadaire(8.4f, 9.4f, -1f, 0f);
        // Le pas de porte de chaque immeuble, côté square, et les pelouses bordées de haies basses.
        foreach (float x in new[] { -9.6f, 9.6f })
            foreach (float z in new[] { -12.5f, 14f })
                Pose("Pave", x, sol, z, 1.6f, 0.05f, 3.4f);
        Pose("Haie", 0f, sol, 26.6f, 16f, 0.9f, 0.9f);
        // Haies sur la rue, de part et d'autre de l'allée.
        Pose("Haie", -15.5f, sol, -27.6f, 24f, 1f, 1f);
        Pose("Haie", 15.5f, sol, -27.6f, 24f, 1f, 1f);
        Pose("Pierre", -3.2f, sol, -27.6f, 0.7f, 1.7f, 1.1f);          // les piliers du portillon
        Pose("Pierre", 3.2f, sol, -27.6f, 0.7f, 1.7f, 1.1f);
    }

    /// <summary>Quatre petits immeubles à bow-windows tournés vers le square, et les tilleuls.</summary>
    static void PlanterLeClos(Transform racine)
    {
        Immeuble(racine, "SPW_Urban_Bldg_Apartment_02_Color01", "Immeuble 1", 19.1f, -18.6f, -12.5f, 90f);
        Immeuble(racine, "SPW_Urban_Bldg_Apartment_02_Color02", "Immeuble 2", 19.1f, 18.6f, -12.5f, 270f);
        Immeuble(racine, "SPW_Urban_Bldg_Apartment_02_Color02", "Immeuble 3", 19.1f, -18.6f, 14f, 90f);
        Immeuble(racine, "SPW_Urban_Bldg_Apartment_02_Color01", "Immeuble 4", 19.1f, 18.6f, 14f, 270f);
        int n = 0;
        foreach (Vector2 p in new[] { new Vector2(-7f, -6f), new Vector2(7f, -6f), new Vector2(-7f, 8f), new Vector2(7f, 8f), new Vector2(-9f, 26f), new Vector2(9f, 26f), new Vector2(-26.4f, 1f), new Vector2(26.4f, 1f) })
            AjouterModele(racine, Arbres + (n % 2 == 0 ? "SPW_Natures_Tree_01.prefab" : "SPW_Natures_Tree_02.prefab"), "Tilleul " + (++n), 3.6f, new Vector3(p.x, sol, p.y), n * 47f);
    }

    #endregion

    #region Pool Résidence (9 × 9 cases) : trois immeubles clairs autour d'une piscine

    static void DessinerPoolResidence()
    {
        Pose("Herbe", 0f, 0f, 0f, 87.6f, sol, 87.6f);
        Pose("Pave", 0f, sol, -33f, 6f, 0.05f, 21.6f);                 // l'allée depuis la rue
        // La plage et le bassin, avec sa margelle blanche.
        Pose("Pave", 0f, sol, -4f, 44f, 0.1f, 30f);
        Pose("Blanc", 0f, sol + 0.1f, -4f, 31f, 0.12f, 19f);
        Pose("Bassin", 0f, sol + 0.14f, -4f, 29f, 0.1f, 17f);
        Pose("Blanc", -8f, sol + 0.24f, -4f, 0.2f, 0.02f, 17f);        // lignes de nage
        Pose("Blanc", 8f, sol + 0.24f, -4f, 0.2f, 0.02f, 17f);
        Pose("Metal", 14.8f, sol + 0.1f, 2f, 0.5f, 1.1f, 0.9f);        // l'échelle
        // Transats et parasols.
        foreach (float x in new[] { -18f, -12f, 12f, 18f })
        {
            Pose("Blanc", x, sol + 0.1f, -16.4f, 1f, 0.35f, 2.2f);
            Pose("Blanc", x, sol + 0.1f, 8.4f, 1f, 0.35f, 2.2f);
        }
        int couleur = 0;
        foreach (Vector2 p in new[] { new Vector2(-15f, -16.4f), new Vector2(15f, -16.4f), new Vector2(-15f, 8.4f), new Vector2(15f, 8.4f) })
        {
            Cylindre("Metal", p.x, sol + 0.1f, p.y, 0.07f, 2.6f, 6);
            Cone(couleur++ % 2 == 0 ? "Rouge" : "Jaune", p.x, sol + 2.3f, p.y, 2f, 0.9f, 8);
        }
        // Le plongeoir, la douche et le local de la piscine.
        Pose("Blanc", 0f, sol + 0.1f, 6.2f, 1.2f, 0.9f, 2.4f);
        Pose("Bleu", 0f, sol + 1f, 5f, 0.8f, 0.1f, 3.6f);
        Cylindre("Metal", 19f, sol + 0.1f, 9f, 0.06f, 2.3f, 6);
        Pose("Metal", 18.7f, sol + 2.3f, 9f, 0.7f, 0.08f, 0.12f);
        // Les allées dallées qui font le tour, jusqu'aux portes.
        Pose("Pave", -23.9f, sol, 2f, 3.8f, 0.05f, 44f);
        Pose("Pave", 23.9f, sol, 2f, 3.8f, 0.05f, 44f);
        Pose("Pave", 0f, sol, 18.6f, 44f, 0.05f, 15.2f);
        // Massifs fleuris le long de la plage, côté rue, et lanternes aux quatre coins.
        Massif(-13f, -20.4f, 14f, 1.8f, "Rouge");
        Massif(13f, -20.4f, 14f, 1.8f, "Jaune");
        Lampadaire(-22.6f, -19.6f, 1f, 0f);
        Lampadaire(22.6f, -19.6f, -1f, 0f);
        Lampadaire(-22.6f, 12f, 1f, 0f);
        Lampadaire(22.6f, 12f, -1f, 0f);
        // La haie sur la rue et le portail.
        Pose("Haie", -23.5f, sol, -42.8f, 39f, 1.4f, 1.2f);
        Pose("Haie", 23.5f, sol, -42.8f, 39f, 1.4f, 1.2f);
        Pose("Pierre", -3.6f, sol, -42.8f, 1f, 2.4f, 1.4f);
        Pose("Pierre", 3.6f, sol, -42.8f, 1f, 2.4f, 1.4f);
        Pose("Sombre", 0f, sol + 2.2f, -42.8f, 8.2f, 0.16f, 0.3f);          // la traverse du portail
    }

    /// <summary>Six immeubles à terrasses autour de la piscine : deux ailes de chaque côté et le fond ; palmiers et arbres.</summary>
    static void PlanterLaResidence(Transform racine)
    {
        Immeuble(racine, "SPW_Urban_Bldg_Apartment_01_Color02", "Aile ouest 1", 22.7f, -34.5f, -10f, 90f);
        Immeuble(racine, "SPW_Urban_Bldg_Apartment_01_Color02", "Aile ouest 2", 22.7f, -34.5f, 14f, 90f);
        Immeuble(racine, "SPW_Urban_Bldg_Apartment_01_Color02", "Aile est 1", 22.7f, 34.5f, -10f, 270f);
        Immeuble(racine, "SPW_Urban_Bldg_Apartment_01_Color02", "Aile est 2", 22.7f, 34.5f, 14f, 270f);
        Immeuble(racine, "SPW_Urban_Bldg_Apartment_01_Color03", "Fond 1", 22.7f, -11.9f, 34.8f, 180f);
        Immeuble(racine, "SPW_Urban_Bldg_Apartment_01_Color03", "Fond 2", 22.7f, 11.9f, 34.8f, 180f);
        int n = 0;
        foreach (Vector2 p in new[] { new Vector2(-19f, -24f), new Vector2(19f, -24f), new Vector2(-21.5f, 16.5f), new Vector2(21.5f, 16.5f) })
            Arbre(racine, n % 2 == 0 ? "Tree_Palm_01" : "Tree_Palm_02", "Palmier " + (++n), 2.8f, p.x, p.y, n * 71f);
        foreach (Vector2 p in new[] { new Vector2(-12f, -32f), new Vector2(12f, -32f), new Vector2(-38f, -34f), new Vector2(38f, -34f), new Vector2(-37f, 37f), new Vector2(37f, 37f), new Vector2(-26f, -34f), new Vector2(26f, -34f) })
            AjouterModele(racine, Arbres + (n % 2 == 0 ? "SPW_Natures_Tree_02.prefab" : "SPW_Natures_Tree_01.prefab"), "Arbre " + (++n), 3.4f, new Vector3(p.x, sol, p.y), n * 61f);
    }

    #endregion

    #region Gare ferroviaire (4 × 4 cases)

    static void DessinerLaGare()
    {
        Pose("Pave", 0f, 0f, 0f, 37.6f, sol, 37.6f);
        // Le parvis : une chaussée pour les taxis, deux massifs, des bancs, un plan de la ville.
        Pose("Bitume", 0f, sol, -15.4f, 36f, 0.05f, 5.6f);
        for (float x = -15f; x <= 15f; x += 5f)
            Pose("Blanc", x, sol + 0.05f, -15.4f, 2.4f, 0.03f, 0.18f);
        Massif(-11f, -10.6f, 7f, 1.6f, "Rouge");
        Massif(11f, -10.6f, 7f, 1.6f, "Jaune");
        Banc(-5.2f, -11.4f, true);
        Banc(5.2f, -11.4f, true);
        Lampadaire(-17f, -11.6f, 1f, 0f);
        Lampadaire(17f, -11.6f, -1f, 0f);
        Pose("Bleu", -15.4f, sol, -9f, 1.6f, 2.2f, 0.2f);
        Pose("Blanc", -15.4f, sol + 0.5f, -9.12f, 1.3f, 1.4f, 0.04f);
        foreach (float cote in new[] { -1f, 1f })
        {
            Pose("Herbe", cote * 16.4f, sol, 3f, 4.4f, 0.05f, 8.4f);
            Pose("Pierre", cote * 2.9f, sol, -2.6f, 0.7f, 0.5f, 0.7f);       // deux pots de part et d'autre de l'entrée
            Pose("Haie", cote * 2.9f, sol + 0.5f, -2.6f, 0.55f, 0.6f, 0.55f);
        }

        // Le pavillon central, à étage, pignon sur la rue : la grande porte cintrée, l'horloge au fronton.
        Pose("Pierre", 0f, sol, 3f, 10.15f, 0.5f, 8.55f);
        Pose("Ocre", 0f, sol, 3f, 10f, 7f, 8.4f);
        Pose("Pierre", 0f, sol + 3.6f, 3f, 10.1f, 0.18f, 8.5f);
        Pose("Pierre", 0f, sol + 6.8f, 3f, 10.3f, 0.25f, 8.7f);
        foreach (float x in new[] { -4.82f, 4.82f })
            foreach (float z in new[] { -1.02f, 7.02f })
                Pose("Pierre", x, sol, z, 0.42f, 6.9f, 0.42f);
        Toit("TuileOrange", "Ocre", 0f, sol + 7.05f, 3f, 10f, 8.4f, 2.8f, true);
        Cheminee("Brique", "Pierre", -3f, sol + 7.9f, 5f, 2.2f);
        Cheminee("Brique", "Pierre", 3f, sol + 7.9f, 1f, 2.2f);
        foreach (float cap in new[] { 0f, 180f })
        {
            Repere(0f, cap == 0f ? -1.2f : 7.2f, cap);
            Arche("Pierre", 0f, sol, -0.03f, 2.7f, 3.3f);
            Arche("Vitre", 0f, sol, -0.06f, 2.2f, 3.05f);
            Pose("BoisClair", 0f, sol, -0.08f, 0.1f, 3.0f, 0.04f);
            Pose("BoisClair", 0f, sol + 2.0f, -0.08f, 2.2f, 0.1f, 0.04f);
            Fenetre(-3.1f, sol + 1.0f, 0f, 1.2f, 1.9f, "Blanc", "Blanc");
            Fenetre(3.1f, sol + 1.0f, 0f, 1.2f, 1.9f, "Blanc", "Blanc");
            foreach (float u in new[] { -3.1f, 0f, 3.1f })
                Fenetre(u, sol + 4.3f, 0f, 1.1f, 1.7f, "Blanc", "Blanc");
            Disque("Sombre", 0f, sol + 8.1f, -0.04f, 0.72f);
            Disque("Blanc", 0f, sol + 8.1f, -0.07f, 0.6f);
            Pose("Sombre", 0f, sol + 8.1f, -0.09f, 0.07f, 0.46f, 0.02f);
            Pose("Sombre", 0.17f, sol + 8.07f, -0.09f, 0.36f, 0.07f, 0.02f);
        }
        // L'auvent de l'entrée, côté rue, sur deux colonnes de fonte.
        Repere(0f, -1.2f, 0f);
        Incline("Zinc", "Sombre", 0f, -1.1f, 4.6f, 2.2f, sol + 3.38f, sol + 3.58f);
        Pose("Fonte", -2.1f, sol, -2.0f, 0.14f, 3.36f, 0.14f);
        Pose("Fonte", 2.1f, sol, -2.0f, 0.14f, 3.36f, 0.14f);
        RepereNormal();

        // Les deux ailes basses : la salle d'attente et les guichets, sous leurs toits de tuiles.
        foreach (float cote in new[] { -1f, 1f })
        {
            float cx = cote * 9.4f;
            Pose("Pierre", cx, sol, 3f, 8.95f, 0.5f, 6.55f);
            Pose("Ocre", cx, sol, 3f, 8.8f, 4f, 6.4f);
            Pose("Pierre", cx, sol + 3.85f, 3f, 9f, 0.22f, 6.7f);
            Toit("TuileOrange", "Ocre", cx, sol + 4.07f, 3f, 8.8f, 6.4f, 1.9f);
            Cheminee("Brique", "Pierre", cote * 11.6f, sol + 4.9f, 3.8f, 1.6f);
            foreach (float cap in new[] { 0f, 180f })
            {
                Repere(cx, cap == 0f ? -0.2f : 6.2f, cap);
                foreach (float u in new[] { -2.8f, 0f, 2.8f })
                {
                    bool porte = cap == 180f && u == 0f;
                    Arche("Pierre", u, sol + (porte ? 0f : 0.85f), -0.03f, 1.8f, porte ? 3.2f : 2.55f);
                    Arche(porte ? "BoisClair" : "Vitre", u, sol + (porte ? 0f : 0.95f), -0.06f, 1.45f, porte ? 3.0f : 2.3f);
                    if (porte) Pose("Vitre", u, sol + 1.3f, -0.08f, 0.9f, 0.9f, 0.04f);
                    else
                    {
                        Pose("Blanc", u, sol + 0.95f, -0.08f, 0.07f, 2.3f, 0.04f);
                        Pose("Blanc", u, sol + 2.4f, -0.08f, 1.45f, 0.07f, 0.04f);
                        Pose("Pierre", u, sol + 0.75f, -0.1f, 1.95f, 0.12f, 0.24f);
                    }
                }
            }
            Repere(cote * 13.8f, 3f, cote > 0f ? -90f : 90f);
            Fenetre(0f, sol + 1.0f, 0f, 1.2f, 1.7f, "Blanc", "Blanc");
            Disque("Sombre", 0f, sol + 4.9f, -0.04f, 0.35f);
            RepereNormal();
        }

        // Côté voie : le quai, sa marquise sur colonnes de fonte, la bande jaune au bord.
        Pose("Beton", 0f, sol, 13f, 36f, 0.12f, 11.2f);
        Pose("Jaune", 0f, sol + 0.12f, 17.7f, 36f, 0.03f, 0.3f);
        Incline("Zinc", "Sombre", 0f, 9.7f, 28.4f, 6.2f, sol + 3.55f, sol + 3.05f);
        Pose("Zinc", 0f, sol + 2.86f, 12.8f, 28.4f, 0.2f, 0.08f);
        foreach (float x in new[] { -13.4f, -6.7f, 0f, 6.7f, 13.4f })
        {
            Pose("Fonte", x, sol + 0.12f, 12.4f, 0.16f, 2.85f, 0.16f);
            Pose("Fonte", x, sol + 2.7f, 12.4f, 0.9f, 0.1f, 0.1f);
        }
        Lampadaire(-16.6f, 15.6f, 0f, -1f);
        Lampadaire(16.6f, 15.6f, 0f, -1f);
    }

    /// <summary>Les panneaux de quai du pack, deux taxis qui attendent, des bancs sous la marquise, des arbres.</summary>
    static void InstallerLaGare(Transform racine)
    {
        AjouterModele(racine, GareDuPack + "SPW_Urban_Train Station_Platform Sign_02.prefab", "Panneau 1", 2.7f, new Vector3(-10f, sol + 0.12f, 16.2f), 90f, false);
        AjouterModele(racine, GareDuPack + "SPW_Urban_Train Station_Platform Sign_01.prefab", "Panneau 2", 1.4f, new Vector3(10f, sol + 0.12f, 16.2f), 90f, false);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Taxi.prefab", "Voiture 1", 4.3f, new Vector3(-7f, sol, -15.4f), 90f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Taxi.prefab", "Voiture 2", 4.3f, new Vector3(-1f, sol, -15.4f), 90f);
        Arbre(racine, "Tree_01", "Arbre 1", 3f, -16.4f, -6f, 0f);
        Arbre(racine, "Tree_02", "Arbre 2", 3f, 16.4f, -6f, 70f);
        Arbre(racine, "Tree_Fir_01", "Arbre 3", 2.2f, -16.4f, 4.6f, 0f);
        Arbre(racine, "Tree_Fir_02", "Arbre 4", 2.2f, 16.6f, 1.6f, 40f);
        Arbre(racine, "Tree_02", "Arbre 5", 3.4f, 16.2f, 5.4f, 120f);
        AjouterModele(racine, Mobilier + "SPW_Urban_Props_Bench_01.prefab", "Banc 1", 2f, new Vector3(-9.4f, sol + 0.12f, 8.6f), 0f, false);
        AjouterModele(racine, Mobilier + "SPW_Urban_Props_Bench_01.prefab", "Banc 2", 2f, new Vector3(9.4f, sol + 0.12f, 8.6f), 0f, false);
    }

    #endregion

    #region Aéroport (10 × 10 cases)

    static void DessinerLAeroport()
    {
        // Le socle s'arrête où commence la piste du pack, qui apporte sa propre pelouse : deux surfaces à la même
        // hauteur se disputaient l'affichage. Sous la piste, le socle reste plus bas.
        Pose("Herbe", 0f, 0f, -36.55f, 97.6f, sol, 24.5f);
        Pose("Herbe", 0f, 0f, 12.25f, 97.6f, sol - 0.1f, 73.1f);
        // Le dépose-minute, côté rue, et les deux parkings de part et d'autre du hall.
        Pose("Bitume", 0f, sol, -45.6f, 96f, 0.05f, 6f);
        for (float x = -44f; x <= 44f; x += 6f)
            Pose("Blanc", x, sol + 0.05f, -45.6f, 3f, 0.03f, 0.18f);
        Pose("Pave", 0f, sol, -41.6f, 30f, 0.07f, 2.2f);
        foreach (float cote in new[] { -1f, 1f })
        {
            Pose("Bitume", cote * 26.5f, sol, -35.4f, 21f, 0.05f, 13.6f);
            for (float x = 17.5f; x <= 35.5f; x += 3f)
                Pose("Blanc", cote * x, sol + 0.05f, -32.2f, 0.16f, 0.03f, 5f);
            Pose("Haie", cote * 26.5f, sol, -27.6f, 21f, 0.9f, 1f);
            Lampadaire(cote * 16.6f, -36f, cote, 0f);
            Lampadaire(cote * 36.4f, -36f, -cote, 0f);
        }
        // Le pied de la tour de contrôle et le grillage qui ferme les pistes.
        Pose("Beton", 43f, sol, -34f, 9f, 0.12f, 9f);
        for (float x = -47f; x <= 47f; x += 6f)
        {
            if (Mathf.Abs(x) < 27f) continue;
            Cylindre("Metal", x, sol, -26.6f, 0.06f, 2.2f, 6);
        }
        Pose("Metal", -37.5f, sol + 2.1f, -26.6f, 21f, 0.06f, 0.06f);
        Pose("Metal", 37.5f, sol + 2.1f, -26.6f, 21f, 0.06f, 0.06f);
        // La manche à air, au bord de la piste.
        Cylindre("Metal", 45f, sol + 0.1f, 30f, 0.1f, 5f, 6);
        Pose("Rouge", 46.2f, sol + 4.5f, 30f, 2.4f, 0.6f, 0.6f);
        Pose("Blanc", 46.2f, sol + 4.5f, 30f, 0.8f, 0.62f, 0.62f);
    }

    /// <summary>
    /// L'aéroport du pack, à l'échelle de la parcelle : la piste et son tarmac au fond, l'aérogare et ses passerelles
    /// face à la rue, deux avions à leur porte, la tour de contrôle, le hangar et un hélicoptère.
    /// </summary>
    static void InstallerLAeroport(Transform racine)
    {
        // La piste du pack est modelée dans la longueur de z, sa bande à l'ouest : tournée d'un quart, la bande passe au fond.
        AjouterModele(racine, Aerodrome + "SPW_Urban_Airport_Runway.prefab", "Piste", 97.4f, new Vector3(0f, sol, 12.2f), 90f, false);
        AjouterModele(racine, Aerodrome + "SPW_Urban_Airport_Terminal.prefab", "Aerogare", 50f, new Vector3(0f, sol + 0.1f, -25.2f), 0f, false);
        AjouterModele(racine, Aerodrome + "SPW_Urban_Airport_Tower.prefab", "Tour", 7.4f, new Vector3(43f, sol + 0.12f, -34f), 0f, false);
        AjouterModele(racine, Aerodrome + "SPW_Urban_Airport_Hangar.prefab", "Hangar", 22f, new Vector3(38.6f, sol + 0.1f, -9f), 0f, false);
        AjouterModele(racine, Avions + "SPW_Vehicle_Air_Airplane_01.prefab", "Avion 1", 21f, new Vector3(-16.4f, sol + 0.1f, 2.6f), 180f, false);
        AjouterModele(racine, Avions + "SPW_Vehicle_Air_Airplane_03.prefab", "Avion 2", 21f, new Vector3(6.4f, sol + 0.1f, 2.6f), 180f, false);
        AjouterModele(racine, Avions + "SPW_Vehicle_Air_Helicopter_01.prefab", "Helicoptere", 8.4f, new Vector3(-39f, sol + 0.1f, -10f), 40f, false);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Taxi.prefab", "Voiture 1", 4.3f, new Vector3(-8f, sol, -44.4f), 90f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Bus_Color01.prefab", "Voiture 2", 9.4f, new Vector3(8f, sol, -44.4f), 90f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 3", 4.3f, new Vector3(-28f, sol, -32.2f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color02.prefab", "Voiture 4", 4.3f, new Vector3(-22f, sol, -32.2f), 180f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color03.prefab", "Voiture 5", 4.3f, new Vector3(25f, sol, -32.2f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Muscle Car_Color02.prefab", "Voiture 6", 4.3f, new Vector3(34f, sol, -32.2f), 180f);
        Arbre(racine, "Tree_02", "Arbre 1", 3f, -45.5f, -40f, 0f);
        Arbre(racine, "Tree_01", "Arbre 2", 3f, 37f, -41.4f, 80f);
    }

    #endregion
}
