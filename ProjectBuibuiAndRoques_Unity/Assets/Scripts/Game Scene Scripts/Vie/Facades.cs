using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Le bonheur d'un logement se lit sur sa façade, sans ouvrir de panneau : au-dessus de 70 %, des jardinières
/// fleuries, une petite terrasse et des arbres le long du trottoir ; sous 40 %, des hachures de suie sur le mur
/// et des pancartes de protestation plantées devant la porte. Entre les deux, rien.
/// Le bonheur d'un logement est celui de sa classe, corrigé par l'agrément de son voisinage.
/// </summary>
public class Facades : MonoBehaviour
{
    public static Facades Instance { get; private set; }

    public const float SeuilFleuri = 70f, SeuilDegrade = 40f;
    const int MaxDecors = 140;

    class Decor
    {
        public GameObject objet;
        public int etat, x, y;
        public float rotation;
    }

    readonly Dictionary<Amenagement, Decor> decors = new Dictionary<Amenagement, Decor>();
    readonly List<Amenagement> aRetirer = new List<Amenagement>();
    Transform racine;
    Ville villeMontree;
    float prochain;
    static Material bois, terre, feuillage, suie, papier, rougeVif, nappe;
    static Material[] fleurs;

    /// <summary>Pour les captures : impose l'état de toutes les façades (+1 fleuries, −1 dégradées), ou null.</summary>
    public int? EtatImpose;
    public int Fleuries { get; private set; }
    public int Degradees { get; private set; }

    void Awake() { Instance = this; }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("façades", chrono);
    }

    void Actualiser()
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null) return;
        if (Time.unscaledTime < prochain && ville == villeMontree) return;
        prochain = Time.unscaledTime + 3f;
        if (ville != villeMontree || racine == null)
        {
            if (racine != null) Destroy(racine.gameObject);
            decors.Clear();
            racine = new GameObject("Façades").transform;
            villeMontree = ville;
        }

        HashSet<Amenagement> vus = new HashSet<Amenagement>();
        int fleuries = 0, degradees = 0;
        foreach (Amenagement a in ville.Amenagements)
        {
            Logement l = a as Logement;
            if (l == null || !l.EstConnecte) continue;
            float bonheur = ville.BonheurDuLogement(l);
            int etat = EtatImpose ?? (ville.Population <= 0 ? 0 : bonheur >= SeuilFleuri ? 1 : bonheur < SeuilDegrade ? -1 : 0);
            if (etat == 0) continue;
            if (fleuries + degradees >= MaxDecors) break;
            vus.Add(l);
            if (etat > 0) fleuries++; else degradees++;
            Decor d;
            if (decors.TryGetValue(l, out d) && d.etat == etat && d.x == l.PosX && d.y == l.PosY && Mathf.Approximately(d.rotation, l.Rotation.y)) continue;
            if (d != null && d.objet != null) Destroy(d.objet);
            GameObject objet = Composer(ville, l, etat);
            if (objet == null) { decors.Remove(l); vus.Remove(l); continue; }
            decors[l] = new Decor { objet = objet, etat = etat, x = l.PosX, y = l.PosY, rotation = l.Rotation.y };
        }
        aRetirer.Clear();
        foreach (KeyValuePair<Amenagement, Decor> paire in decors) if (!vus.Contains(paire.Key)) aRetirer.Add(paire.Key);
        foreach (Amenagement a in aRetirer)
        {
            if (decors[a].objet != null) Destroy(decors[a].objet);
            decors.Remove(a);
        }
        Fleuries = fleuries;
        Degradees = degradees;
    }

    static void Matieres()
    {
        if (bois != null) return;
        bois = Silhouette.Materiau(new Color(0.45f, 0.30f, 0.18f));
        terre = Silhouette.Materiau(new Color(0.62f, 0.36f, 0.24f));
        feuillage = Silhouette.Materiau(new Color(0.30f, 0.56f, 0.26f));
        suie = Silhouette.Materiau(new Color(0.13f, 0.12f, 0.13f));
        papier = Silhouette.Materiau(new Color(0.95f, 0.93f, 0.86f));
        rougeVif = Silhouette.Materiau(new Color(0.80f, 0.16f, 0.12f));
        nappe = Silhouette.Materiau(new Color(0.93f, 0.80f, 0.36f));
        fleurs = new[]
        {
            Silhouette.Materiau(new Color(0.90f, 0.25f, 0.30f)),
            Silhouette.Materiau(new Color(0.98f, 0.80f, 0.22f)),
            Silhouette.Materiau(new Color(0.93f, 0.52f, 0.72f)),
            Silhouette.Materiau(new Color(0.97f, 0.96f, 0.92f)),
        };
    }

    static void Piece(Transform parent, PrimitiveType forme, Vector3 position, Vector3 taille, Material matiere, Quaternion? orientation = null)
    {
        GameObject go = GameObject.CreatePrimitive(forme);
        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = orientation ?? Quaternion.identity;
        go.transform.localScale = taille;
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = matiere;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>
    /// Le décor d'une façade, dans un repère posé au pied du mur, devant la porte : x le long de la façade,
    /// z vers la rue, y vers le haut.
    /// </summary>
    GameObject Composer(Ville ville, Logement l, int etat)
    {
        int[] porte = ville.PorteSurLaRue(l);
        if (porte == null) return null;
        Matieres();
        Vector3 bord, dedans;
        Pietons.Seuil(l, new Vector2Int(porte[0], porte[1]), out bord, out dedans);
        Vector3 versLaRue = bord - dedans;
        versLaRue.y = 0f;
        if (versLaRue.sqrMagnitude < 0.0001f) return null;
        GameObject objet = new GameObject("Façade de " + l.NomAffiche);
        objet.transform.SetParent(racine, false);
        // Centre de la façade côté rue.
        Vector3 leLong = Vector3.Cross(Vector3.up, versLaRue.normalized);
        Vector3 centre = Placement.CentreEmprise(l, 0f);
        Vector3 pied = bord + leLong * Vector3.Dot(centre - bord, leLong);
        pied.y = 0.22f;
        objet.transform.position = pied;
        objet.transform.rotation = Quaternion.LookRotation(versLaRue.normalized);
        objet.transform.localScale = new Vector3(1f, 1.5f, 1.5f);   // lisible depuis la caméra du jeu
        Transform t = objet.transform;
        float demi = l.Taille * Placement.TailleCase * 0.5f - 0.6f;
        System.Random hasard = new System.Random(l.IdAmenagement * 31 + 7);

        if (etat > 0)
        {
            // Jardinières le long du mur, de part et d'autre de la porte.
            int n = Mathf.Max(2, Mathf.RoundToInt(demi / 1.6f));
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(-demi, demi, n == 1 ? 0.5f : i / (float)(n - 1));
                if (Mathf.Abs(x) < 0.9f) continue;   // la porte reste dégagée
                Piece(t, PrimitiveType.Cube, new Vector3(x, 0.20f, 0.30f), new Vector3(1.1f, 0.36f, 0.42f), terre);
                for (int k = -1; k <= 1; k++)
                    Piece(t, PrimitiveType.Sphere, new Vector3(x + k * 0.34f, 0.50f, 0.30f), new Vector3(0.36f, 0.32f, 0.36f), k == 0 ? feuillage : fleurs[hasard.Next(fleurs.Length)]);
            }
            // Un arbre à chaque bout du trottoir.
            for (int cote = -1; cote <= 1; cote += 2)
            {
                Piece(t, PrimitiveType.Cylinder, new Vector3(cote * demi, 0.75f, 0.62f), new Vector3(0.16f, 0.75f, 0.16f), bois);
                Piece(t, PrimitiveType.Sphere, new Vector3(cote * demi, 1.85f, 0.62f), new Vector3(1.25f, 1.35f, 1.25f), feuillage);
            }
            // Une terrasse : une table, son parasol.
            float xt = demi > 2.5f ? demi * 0.5f : 1.5f;
            Piece(t, PrimitiveType.Cylinder, new Vector3(xt, 0.36f, 0.62f), new Vector3(0.55f, 0.03f, 0.55f), papier);
            Piece(t, PrimitiveType.Cylinder, new Vector3(xt, 0.18f, 0.62f), new Vector3(0.06f, 0.18f, 0.06f), bois);
            Piece(t, PrimitiveType.Cylinder, new Vector3(xt, 0.85f, 0.62f), new Vector3(0.04f, 0.85f, 0.04f), bois);
            Piece(t, PrimitiveType.Sphere, new Vector3(xt, 1.70f, 0.62f), new Vector3(1.25f, 0.30f, 1.25f), hasard.Next(2) == 0 ? nappe : fleurs[0]);
        }
        else
        {
            // Hachures de suie sur le mur : des traits sombres, penchés, serrés.
            int traits = Mathf.Max(5, Mathf.RoundToInt(demi * 2f / 0.9f));
            for (int i = 0; i < traits; i++)
            {
                float x = Mathf.Lerp(-demi, demi, (i + 0.5f) / traits);
                float haut = 1.4f + (float)hasard.NextDouble() * 1.8f;
                Piece(t, PrimitiveType.Cube, new Vector3(x, 0.3f + haut * 0.5f, 0.05f), new Vector3(0.13f, haut, 0.05f), suie, Quaternion.Euler(0f, 0f, 28f));
            }
            // Traînées sombres au pied du mur.
            Piece(t, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.35f), new Vector3(demi * 2f, 0.03f, 0.55f), suie);
            // Pancartes de protestation plantées devant la porte.
            int pancartes = Mathf.Clamp(l.Taille + 1, 2, 4);
            for (int i = 0; i < pancartes; i++)
            {
                float x = Mathf.Lerp(-Mathf.Min(demi, 3f), Mathf.Min(demi, 3f), pancartes == 1 ? 0.5f : i / (float)(pancartes - 1)) + 0.25f;
                float penche = ((float)hasard.NextDouble() - 0.5f) * 16f;
                Quaternion q = Quaternion.Euler(0f, ((float)hasard.NextDouble() - 0.5f) * 30f, penche);
                Piece(t, PrimitiveType.Cube, new Vector3(x, 0.8f, 0.66f), new Vector3(0.06f, 1.6f, 0.06f), bois, q);
                Piece(t, PrimitiveType.Cube, new Vector3(x, 1.7f, 0.68f), new Vector3(0.95f, 0.62f, 0.05f), i % 2 == 0 ? papier : rougeVif, q);
                Piece(t, PrimitiveType.Cube, new Vector3(x, 1.7f, 0.715f), new Vector3(0.6f, 0.09f, 0.02f), i % 2 == 0 ? rougeVif : papier, q);
            }
        }
        Lots.Absorber(objet.transform);
        return objet;
    }
}
