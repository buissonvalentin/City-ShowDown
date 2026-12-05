using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Atelier;

/// <summary>
/// Construit, par le code, les modèles 3D des grands ensembles (Poor Dream, Clos des Tilleuls, Pool Résidence)
/// et de la desserte (gare ferroviaire, aéroport). Chacun devient un prefab ordinaire. Les dessins sont
/// originaux : des boîtes, des toits et des cylindres de l'<see cref="Atelier"/>, plus quelques arbres et
/// voitures du pack. Relancer l'outil réécrit maillages, matériaux et prefabs sans changer leurs identifiants.
/// </summary>
public static class FabriqueQuartiers
{
    const string Modeles = "Assets/Modeles";
    const string Materiaux = "Assets/Modeles/Materiaux";
    const string Arbres = "Assets/SimplePoly World/Prefab/Natures/Tree/";
    const string Voitures = "Assets/Prefabs/Vehicules/Voitures/";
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
        Fabriquer("PoorDream", "Assets/Prefabs/Logements/Ouvriere/PoorDream.prefab", "Poor Dream", 6, 3, Type.Logement, DessinerPoorDream, GarerAuPiedDesBarres);
        Fabriquer("ClosDesTilleuls", "Assets/Prefabs/Logements/Moyenne/ClosDesTilleuls.prefab", "Clos des Tilleuls", 6, 3, Type.Logement, DessinerLeClos, PlanterLeClos);
        Fabriquer("PoolResidence", "Assets/Prefabs/Logements/Aisee/PoolResidence.prefab", "Pool Résidence", 9, 3, Type.Logement, DessinerPoolResidence, PlanterLaResidence);
        Fabriquer("GareFerroviaire", "Assets/Prefabs/Tertiaire/Tourisme/GareFerroviaire.prefab", "Gare ferroviaire", 4, 2, Type.Tourisme, DessinerLaGare);
        Fabriquer("Aeroport", "Assets/Prefabs/Tertiaire/Tourisme/Aeroport.prefab", "Aéroport", 10, 3, Type.Tourisme, DessinerLAeroport, GarerDevantLAerogare);
    }

    /// <summary>Un immeuble à toit plat : le volume, l'acrotère, et à chaque étage un bandeau de fenêtres rythmé par des trumeaux.</summary>
    static void Immeuble(string mur, float x, float z, float largeur, float profondeur, float hauteur, int etages)
    {
        Pose(mur, x, sol, z, largeur, hauteur, profondeur);
        Pose("Pierre", x, sol + hauteur, z, largeur + 0.4f, 0.4f, profondeur + 0.4f);
        Pose("Toit", x, sol + hauteur + 0.4f, z, largeur - 1.2f, 0.08f, profondeur - 1.2f);
        Pose("Beton", x + largeur * 0.2f, sol + hauteur + 0.4f, z, 2.2f, 1.4f, 2.2f);   // édicule d'ascenseur
        float pas = hauteur / etages;
        float h = pas * 0.42f;
        for (int e = 0; e < etages; e++)
        {
            float y = sol + e * pas + pas * 0.36f;
            Pose("Vitre", x, y, z - profondeur / 2f - 0.04f, largeur - 1.4f, h, 0.08f);
            Pose("Vitre", x, y, z + profondeur / 2f + 0.04f, largeur - 1.4f, h, 0.08f);
            Pose("Vitre", x - largeur / 2f - 0.04f, y, z, 0.08f, h, profondeur - 1.4f);
            Pose("Vitre", x + largeur / 2f + 0.04f, y, z, 0.08f, h, profondeur - 1.4f);
        }
        // Trumeaux : des bandes de mur qui recoupent les bandeaux de fenêtres.
        for (float dx = -largeur / 2f + 3f; dx < largeur / 2f - 1.5f; dx += 3f)
        {
            Pose(mur, x + dx, sol, z - profondeur / 2f - 0.07f, 0.7f, hauteur, 0.14f);
            Pose(mur, x + dx, sol, z + profondeur / 2f + 0.07f, 0.7f, hauteur, 0.14f);
        }
        for (float dz = -profondeur / 2f + 3f; dz < profondeur / 2f - 1.5f; dz += 3f)
        {
            Pose(mur, x - largeur / 2f - 0.07f, sol, z + dz, 0.14f, hauteur, 0.7f);
            Pose(mur, x + largeur / 2f + 0.07f, sol, z + dz, 0.14f, hauteur, 0.7f);
        }
    }

    #region Poor Dream (6 × 6 cases) : trois barres et un petit parking

    static void DessinerPoorDream()
    {
        Pose("Beton", 0f, 0f, 0f, 57.6f, sol, 57.6f);
        // Le parking, côté rue.
        Pose("Bitume", 0f, sol, -21f, 52f, 0.05f, 12f);
        for (float x = -24f; x <= 24f; x += 4f)
            Pose("Blanc", x, sol + 0.05f, -21f, 0.16f, 0.03f, 5f);
        // Trois barres : deux de brique rouge, et la tour sombre au milieu.
        Immeuble("Brique", -19.5f, 8f, 13f, 36f, 30f, 10);
        Immeuble("BrunNoir", 0f, 8f, 13f, 36f, 40f, 13);
        Immeuble("Brique", 19.5f, 8f, 13f, 36f, 30f, 10);
        foreach (float x in new[] { -19.5f, 0f, 19.5f })
        {
            Pose("Sombre", x, sol, 8f - 18.12f, 2.6f, 2.7f, 0.2f);          // hall d'entrée
            Pose("Beton", x, sol + 2.7f, 8f - 18.8f, 4f, 0.2f, 1.6f);       // auvent
        }
        // Entre les barres : deux pelouses râpées et des bancs.
        foreach (float x in new[] { -9.75f, 9.75f })
        {
            Pose("Herbe", x, sol, 8f, 4.6f, 0.06f, 30f);
            Pose("Beton", x, sol + 0.06f, 2f, 2.2f, 0.45f, 0.6f);
            Pose("Beton", x, sol + 0.06f, 14f, 2.2f, 0.45f, 0.6f);
        }
        // Lampadaires du parking.
        foreach (float x in new[] { -18f, 0f, 18f })
        {
            Cylindre("Sombre", x, sol, -14.6f, 0.1f, 5.5f, 6);
            Pose("Jaune", x, sol + 5.5f, -15.2f, 0.4f, 0.14f, 1.4f);
        }
    }

    static void GarerAuPiedDesBarres(Transform racine)
    {
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 1", 4.3f, new Vector3(-18f, sol, -21f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 2", 4.3f, new Vector3(-2f, sol, -21f), 180f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 3", 4.3f, new Vector3(14f, sol, -21f), 0f);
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
        foreach (float x in new[] { -18.5f, 18.5f })
            foreach (float z in new[] { -12f, 14f })
            {
                Pose("Enduit", x, sol, z, 17f, 10.5f, 13f);
                ToitDeuxPans("Tuile", "Enduit", x, sol + 10.5f, z, 17.8f, 13.8f, 4.2f);
                for (int e = 0; e < 3; e++)
                    foreach (float dx in new[] { -5.4f, -1.8f, 1.8f, 5.4f })
                    {
                        Pose("Vitre", x + dx, sol + 1.1f + e * 3.4f, z - 6.55f, 1.7f, 1.7f, 0.1f);
                        Pose("Vitre", x + dx, sol + 1.1f + e * 3.4f, z + 6.55f, 1.7f, 1.7f, 0.1f);
                    }
                // La porte regarde le square.
                float versLeSquare = x < 0f ? 8.55f : -8.55f;
                Pose("Sombre", x + versLeSquare, sol, z, 0.12f, 2.5f, 1.5f);
                Pose("Bleu", x + versLeSquare * 1.04f, sol + 2.5f, z, 0.9f, 0.15f, 2.4f);
            }
        // Haies sur la rue, de part et d'autre de l'allée.
        Pose("Haie", -15.5f, sol, -27.6f, 24f, 1f, 1f);
        Pose("Haie", 15.5f, sol, -27.6f, 24f, 1f, 1f);
    }

    static void PlanterLeClos(Transform racine)
    {
        int n = 0;
        foreach (Vector2 p in new[] { new Vector2(-7f, -6f), new Vector2(7f, -6f), new Vector2(-7f, 8f), new Vector2(7f, 8f), new Vector2(0f, 24f), new Vector2(-24f, 1f), new Vector2(24f, 1f) })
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
        // Les trois immeubles : deux ailes blanches, et le plus haut au fond.
        Immeuble("Blanc", -33f, 2f, 15f, 46f, 20f, 6);
        Immeuble("Blanc", 33f, 2f, 15f, 46f, 20f, 6);
        Immeuble("Creme", 0f, 33.5f, 46f, 15f, 26f, 8);
        // Balcons filants côté piscine.
        for (int e = 1; e < 6; e++)
        {
            Pose("Pierre", -24.9f, sol + e * 3.33f, 2f, 1.3f, 0.18f, 44f);
            Pose("Pierre", 24.9f, sol + e * 3.33f, 2f, 1.3f, 0.18f, 44f);
        }
        for (int e = 1; e < 8; e++)
            Pose("Pierre", 0f, sol + e * 3.25f, 25.4f, 44f, 0.18f, 1.3f);
        // Halls d'entrée.
        Pose("Sombre", -25.4f, sol, -12f, 0.14f, 2.7f, 3f);
        Pose("Sombre", 25.4f, sol, -12f, 0.14f, 2.7f, 3f);
        Pose("Sombre", 0f, sol, 25.92f, 4f, 2.7f, 0.14f);
        // La haie sur la rue et le portail.
        Pose("Haie", -23.5f, sol, -42.8f, 39f, 1.4f, 1.2f);
        Pose("Haie", 23.5f, sol, -42.8f, 39f, 1.4f, 1.2f);
        Pose("Pierre", -3.6f, sol, -42.8f, 1f, 2.4f, 1.4f);
        Pose("Pierre", 3.6f, sol, -42.8f, 1f, 2.4f, 1.4f);
    }

    static void PlanterLaResidence(Transform racine)
    {
        int n = 0;
        foreach (Vector2 p in new[] { new Vector2(-12f, -30f), new Vector2(12f, -30f), new Vector2(-20f, 17f), new Vector2(20f, 17f), new Vector2(-38f, -34f), new Vector2(38f, -34f), new Vector2(-36f, 36f), new Vector2(36f, 36f) })
            AjouterModele(racine, Arbres + (n % 2 == 0 ? "SPW_Natures_Tree_02.prefab" : "SPW_Natures_Tree_01.prefab"), "Arbre " + (++n), 3.4f, new Vector3(p.x, sol, p.y), n * 61f);
    }

    #endregion

    #region Gare ferroviaire (4 × 4 cases)

    static void DessinerLaGare()
    {
        Pose("Pave", 0f, 0f, 0f, 37.6f, sol, 37.6f);
        // Le bâtiment voyageurs : une halle de pierre à grande verrière.
        Pose("Pierre", 2f, sol, 1f, 24f, 9f, 12f);
        ToitDeuxPans("Toit", "Pierre", 2f, sol + 9f, 1f, 24.8f, 12.8f, 3.6f);
        Pose("Vitre", 2f, sol + 3.2f, -5.06f, 15f, 4.8f, 0.12f);
        foreach (float x in new[] { -3f, 2f, 7f })
            Pose("Pierre", x - 2.5f, sol + 3.2f, -5.1f, 0.4f, 4.8f, 0.16f);        // meneaux de la verrière
        foreach (float x in new[] { -2f, 2f, 6f })
            Pose("Sombre", x, sol, -5.06f, 2.2f, 2.8f, 0.12f);                      // les portes
        Pose("Bleu", 2f, sol + 8.1f, -5.08f, 9f, 0.8f, 0.1f);                       // l'enseigne
        Pose("Metal", 2f, sol + 3f, -6.6f, 17f, 0.16f, 3f);                         // la marquise
        // La tour de l'horloge.
        Pose("Pierre", -13.5f, sol, 1f, 5.2f, 15f, 5.2f);
        Pyramide("Toit", -13.5f, sol + 15f, 1f, 5.8f, 3.2f);
        Pose("Blanc", -13.5f, sol + 11.4f, -1.66f, 2.4f, 2.4f, 0.1f);
        Pose("Sombre", -13.5f, sol + 12.5f, -1.72f, 0.14f, 1f, 0.06f);
        Pose("Sombre", -13.1f, sol + 12.5f, -1.72f, 0.8f, 0.14f, 0.06f);
        // Le quai et son abri, puis la voie.
        Pose("Beton", 0f, sol, 11.5f, 36f, 0.7f, 6f);
        Pose("Jaune", 0f, sol + 0.7f, 14.2f, 36f, 0.03f, 0.3f);
        foreach (float x in new[] { -15f, -7.5f, 0f, 7.5f, 15f })
            Cylindre("Metal", x, sol + 0.7f, 11.5f, 0.16f, 3.4f, 6);
        Pose("Metal", 0f, sol + 4.1f, 11.5f, 36f, 0.2f, 6.6f);
        Pose("Gravier", 0f, sol, 16.6f, 37.6f, 0.12f, 3.6f);
        for (float x = -18f; x <= 18f; x += 1.5f)
            Pose("BrunNoir", x, sol + 0.12f, 16.6f, 0.4f, 0.1f, 2.8f);              // traverses
        Pose("Metal", 0f, sol + 0.22f, 15.8f, 37.6f, 0.14f, 0.14f);
        Pose("Metal", 0f, sol + 0.22f, 17.4f, 37.6f, 0.14f, 0.14f);
        // Un banc et un plan de la ville sur le parvis.
        Pose("BrunNoir", 11f, sol, -10f, 2.4f, 0.5f, 0.6f);
        Pose("Bleu", -8f, sol, -11f, 1.6f, 2.2f, 0.2f);
    }

    #endregion

    #region Aéroport (10 × 10 cases)

    static void DessinerLAeroport()
    {
        Pose("Herbe", 0f, 0f, 0f, 97.6f, sol, 97.6f);
        // La piste, au fond, et son balisage.
        Pose("Bitume", 0f, sol, 34f, 96f, 0.06f, 18f);
        for (float x = -42f; x <= 42f; x += 8f)
            Pose("Blanc", x, sol + 0.06f, 34f, 4f, 0.03f, 0.5f);
        foreach (float x in new[] { -46f, 46f })
            for (float z = 28f; z <= 40f; z += 3f)
                Pose("Blanc", x, sol + 0.06f, z, 3f, 0.03f, 1.2f);
        // Le tarmac et la bretelle vers la piste.
        Pose("Bitume", -8f, sol, 4f, 62f, 0.05f, 30f);
        Pose("Bitume", 20f, sol, 22f, 8f, 0.05f, 8f);
        Pose("Jaune", -8f, sol + 0.05f, 12f, 58f, 0.03f, 0.25f);
        // L'aérogare : une longue halle vitrée sous un auvent de métal.
        Pose("Blanc", -8f, sol, -24f, 58f, 9f, 16f);
        Pose("Vitre", -8f, sol + 1.2f, -32.06f, 54f, 6f, 0.12f);
        Pose("Vitre", -8f, sol + 1.2f, -15.94f, 54f, 6f, 0.12f);
        for (float x = -32f; x <= 16f; x += 6f)
            Pose("Blanc", x, sol + 1.2f, -32.1f, 0.5f, 6f, 0.2f);
        Pose("Metal", -8f, sol + 9f, -25f, 61f, 0.5f, 21f);
        Pose("Bleu", -8f, sol + 9.5f, -33f, 16f, 1.6f, 0.3f);
        foreach (float x in new[] { -20f, -8f, 4f })
            Pose("Sombre", x, sol, -32.08f, 3f, 2.8f, 0.14f);
        // La passerelle d'embarquement.
        Pose("Metal", -18f, sol + 3f, -11f, 2.6f, 2.4f, 10f);
        Cylindre("Metal", -18f, sol, -7f, 0.3f, 3f, 6);
        // La tour de contrôle.
        Cylindre("Beton", 34f, sol, -24f, 2.3f, 23f, 8);
        Cylindre("Vitre", 34f, sol + 23f, -24f, 4.2f, 3f, 8);
        Cylindre("Toit", 34f, sol + 26f, -24f, 4.6f, 0.5f, 8);
        Cylindre("Rouge", 34f, sol + 26.5f, -24f, 0.12f, 3f, 6);
        // Le hangar.
        Pose("Metal", 36f, sol, 4f, 20f, 9f, 18f);
        ToitDeuxPans("Toit", "Metal", 36f, sol + 9f, 4f, 20.6f, 18.6f, 3f);
        Pose("Sombre", 25.94f, sol, 4f, 0.12f, 7f, 13f);
        // Un avion au parking : fuselage, ailes, dérive, réacteurs.
        const float ax = -18f, az = 2f;
        Pose("Blanc", ax, sol + 2.4f, az, 3.2f, 3.2f, 26f);
        Pose("Blanc", ax, sol + 2.7f, az - 14.2f, 2.4f, 2.4f, 2.6f);
        Pose("Vitre", ax, sol + 4.2f, az - 14.4f, 2.2f, 0.7f, 1.4f);
        Pose("Blanc", ax, sol + 2.9f, az + 0.5f, 28f, 0.4f, 5f);
        Pose("Blanc", ax, sol + 4.6f, az + 11.5f, 10f, 0.3f, 3f);
        Pose("Bleu", ax, sol + 5.6f, az + 11f, 0.4f, 4.6f, 4f);
        Pose("Vitre", ax - 1.62f, sol + 4.2f, az - 1f, 0.06f, 0.5f, 18f);
        Pose("Vitre", ax + 1.62f, sol + 4.2f, az - 1f, 0.06f, 0.5f, 18f);
        foreach (float dx in new[] { -7f, 7f })
            Pose("Metal", ax + dx, sol + 1.7f, az - 0.5f, 1.5f, 1.5f, 3.4f);
        foreach (float dz in new[] { -10f, 2f })
            Pose("Sombre", ax, sol, az + dz, 1.6f, 2.4f, 0.8f);
        // Le dépose-minute, côté rue.
        Pose("Bitume", -8f, sol, -41f, 70f, 0.05f, 9f);
        for (float x = -38f; x <= 22f; x += 4f)
            Pose("Blanc", x, sol + 0.05f, -41f, 0.16f, 0.03f, 5f);
        // La manche à air.
        Cylindre("Metal", 44f, sol, 20f, 0.1f, 5f, 6);
        Pose("Rouge", 45.2f, sol + 4.4f, 20f, 2.4f, 0.6f, 0.6f);
    }

    static void GarerDevantLAerogare(Transform racine)
    {
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 1", 4.3f, new Vector3(-28f, sol, -41f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 2", 4.3f, new Vector3(-4f, sol, -41f), 180f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 3", 4.3f, new Vector3(12f, sol, -41f), 0f);
    }

    #endregion
}
