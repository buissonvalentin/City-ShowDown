using System.Collections.Generic;
using UnityEngine;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Les voitures que les modèles de bâtiments portent sur leur parking sont figées. Elles vont et viennent ici :
/// chacune est tantôt là, tantôt partie — plus souvent là le jour que la nuit — et le changement se fait quand
/// la caméra ne la regarde pas. Deux bâtiments du même modèle n'ont donc pas les mêmes voitures, et un parking
/// n'est plus le même d'une heure à l'autre. (Les places que la circulation gère elle-même ne sont pas touchées :
/// elle y a déjà retiré la voiture du modèle. Les tracteurs restent au champ, les cars du dépôt à leur tournée.)
/// </summary>
public class VehiculesDesModeles : MonoBehaviour
{
    class Place
    {
        public AmenagementPrefab lien;
        public Renderer[] rendus;
        public bool presente = true;
        public float prochain;
    }

    readonly HashSet<AmenagementPrefab> vus = new HashSet<AmenagementPrefab>();
    readonly List<Place> places = new List<Place>();
    readonly System.Random hasard = new System.Random(29);
    float prochainExamen;
    int tour;

    /// <summary>Pour les rapports d'essai : voitures de modèle suivies, et combien sont absentes en ce moment.</summary>
    public int Suivies { get { return places.Count; } }
    public int Absentes { get { int n = 0; foreach (Place p in places) if (!p.presente) n++; return n; } }

    static bool EstUneVoiture(string nom)
    {
        if (nom.Contains("Tractor")) return false;
        return nom.Contains("Vehicle_Land") || nom.Contains("Static_Car") || nom.Contains("Static_Muscle") || nom.Contains("Static_Pick Up")
            || nom.StartsWith("Voiture ") || nom.StartsWith("car_") || nom.StartsWith("van_mesh") || nom.StartsWith("ute_");
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("voitures des modèles", chrono);
    }

    void Actualiser()
    {
        float maintenant = Time.time;
        if (maintenant >= prochainExamen)
        {
            prochainExamen = maintenant + 2f;
            foreach (AmenagementPrefab lien in FindObjectsOfType<AmenagementPrefab>())
            {
                if (lien == null || lien.Amenagement == null || lien.Amenagement is Route || !vus.Add(lien)) continue;
                if (lien.Amenagement is CompagnieTransport) continue;
                foreach (Transform enfant in lien.transform)
                {
                    if (!EstUneVoiture(enfant.name) || !enfant.gameObject.activeSelf) continue;
                    Renderer[] rendus = enfant.GetComponentsInChildren<Renderer>();
                    if (rendus.Length == 0) continue;
                    PiecesGroupees.Reserver(enfant);
                    Place p = new Place { lien = lien, rendus = rendus };
                    // Dès la pose, une partie des places est vide : aucun parking ne ressemble à son voisin.
                    p.presente = hasard.NextDouble() < PartPresente();
                    foreach (Renderer r in rendus) r.enabled = p.presente;
                    p.prochain = maintenant + 20f + (float)hasard.NextDouble() * 70f;
                    places.Add(p);
                }
            }
            vus.RemoveWhere(l => l == null);
            places.RemoveAll(p => p.lien == null);
        }

        // Quelques places par image : celle dont l'heure est venue change d'état si personne ne la regarde.
        for (int n = 0; n < 4 && places.Count > 0; n++)
        {
            Place p = places[tour++ % places.Count];
            if (maintenant < p.prochain || p.rendus[0] == null) continue;
            if (p.presente && p.rendus[0].isVisible) { p.prochain = maintenant + 3f; continue; }
            if (!p.presente && DansLeChamp(p.rendus[0])) { p.prochain = maintenant + 3f; continue; }
            p.presente = hasard.NextDouble() < PartPresente();
            foreach (Renderer r in p.rendus) if (r != null) r.enabled = p.presente;
            p.prochain = maintenant + 40f + (float)hasard.NextDouble() * 90f;
        }
    }

    /// <summary>Part des places occupées : les parkings se vident la nuit.</summary>
    static float PartPresente()
    {
        return LumieresDeNuit.IlFaitNuit ? 0.3f : 0.7f;
    }

    /// <summary>Une voiture masquée n'est « visible » pour personne : on regarde si sa place est dans le champ de la caméra.</summary>
    static bool DansLeChamp(Renderer r)
    {
        Camera c = Camera.main;
        if (c == null) return false;
        Vector3 v = c.WorldToViewportPoint(r.bounds.center);
        return v.z > 0f && v.x > -0.05f && v.x < 1.05f && v.y > -0.05f && v.y < 1.05f;
    }
}
