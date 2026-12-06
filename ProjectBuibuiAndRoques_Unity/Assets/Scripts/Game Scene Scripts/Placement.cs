using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Passage de la grille de la simulation (cases de 10 unités) au monde 3D, et petits objets
/// d'aide au placement : dalles colorées posées au sol pour montrer une emprise ou un tracé.
/// </summary>
public static class Placement
{
    public const float TailleCase = 10f;
    /// <summary>Étagement au-dessus du terrain (hauteur 0) : parcelle, puis routes, puis bâtiments.</summary>
    public const float HauteurRoutes = 0.1f;
    public const float HauteurModeles = 0.16f;

    static Material materiauDalle;
    static Mesh maillageDalle;

    /// <summary>Case de la grille sous un point du monde.</summary>
    public static Vector2Int Case(Vector3 point)
    {
        return new Vector2Int(Mathf.FloorToInt(point.x / TailleCase), Mathf.FloorToInt(point.z / TailleCase));
    }

    public static Vector3 CentreCase(int x, int y, float hauteur)
    {
        return new Vector3(x * TailleCase + TailleCase / 2f, hauteur, y * TailleCase + TailleCase / 2f);
    }

    /// <summary>Centre de l'emprise au sol d'un aménagement.</summary>
    public static Vector3 CentreEmprise(Amenagement a, float hauteur)
    {
        float demi = a.Taille * TailleCase / 2f;
        return new Vector3(a.PosX * TailleCase + demi, hauteur, a.PosY * TailleCase + demi);
    }

    /// <summary>
    /// Pose le modèle 3D d'un aménagement sur son emprise. Les modèles n'ont pas tous leur origine
    /// au centre : on mesure donc leur volume et on le centre sur l'emprise, quelle que soit la rotation.
    /// </summary>
    public static void Poser(GameObject modele, Amenagement a)
    {
        Transform t = modele.transform;
        Vector3 cible = CentreEmprise(a, HauteurModeles);
        if (a is Route)
        {
            t.rotation = Quaternion.Euler(a.Rotation);
            t.position = CentreEmprise(a, HauteurRoutes);
            HabillerVoie(modele, a);
            return;
        }
        AjusterEchelle(modele, a);
        t.rotation = Quaternion.Euler(a.Rotation);
        t.position = cible;
        Bounds volume;
        if (!Volume(modele, out volume)) return;
        t.position += new Vector3(cible.x - volume.center.x, 0f, cible.z - volume.center.z);

        // Le plan le plus bas du modèle doit passer au-dessus du terrain et de la parcelle.
        EchelleAjustee marque = modele.GetComponent<EchelleAjustee>();
        if (marque != null && marque.aDesPlans)
        {
            float bas = t.position.y + marque.basDesPlans;
            if (bas < GardeAuSol)
            {
                marque.relevage = Mathf.Min(1f, GardeAuSol - bas);
                t.position += Vector3.up * marque.relevage;
            }
        }
    }

    /// <summary>
    /// Une avenue reprend la dalle de la route : c'est <see cref="RouteOrientationManager"/> qui trace par-dessus
    /// sa chaussée élargie et ses quatre voies. La dalle elle-même garde ses couleurs.
    /// </summary>
    public static void HabillerVoie(GameObject modele, Amenagement a)
    {
        Renderer rendu = modele.GetComponent<Renderer>();
        if (rendu != null) rendu.SetPropertyBlock(null);
    }

    /// <summary>Part de l'emprise qu'un modèle doit occuper au plus, et en dessous de laquelle il est agrandi.</summary>
    public const float OccupationMax = 0.98f;
    public const float OccupationMin = 0.70f;
    public const float OccupationVisee = 0.86f;
    /// <summary>Un modèle très petit n'est pas agrandi au-delà de ce facteur : il deviendrait disproportionné en hauteur.</summary>
    public const float AgrandissementMax = 1.4f;

    /// <summary>
    /// Les modèles viennent de plusieurs packs et n'ont pas tous été dessinés à la taille de leur emprise :
    /// celui qui déborde est réduit pour tenir dedans, celui qui flotte au milieu est agrandi. Fait une seule fois par modèle.
    /// </summary>
    public static void AjusterEchelle(GameObject modele, Amenagement a)
    {
        if (modele.GetComponent<EchelleAjustee>() != null) return;
        EchelleAjustee marque = modele.AddComponent<EchelleAjustee>();
        Transform t = modele.transform;
        t.rotation = Quaternion.identity;
        Bounds volume;
        if (!Volume(modele, out volume)) return;
        float cote = a.Taille * TailleCase;
        float occupation = Mathf.Max(volume.size.x, volume.size.z) / cote;
        if (occupation <= 0f) return;
        float facteur = 1f;
        if (occupation > OccupationMax) facteur = OccupationMax / occupation;
        else if (occupation < OccupationMin) facteur = Mathf.Min(AgrandissementMax, OccupationVisee / occupation);
        marque.facteur = facteur;
        if (facteur != 1f) t.localScale *= facteur;
        SeparerLesPlans(modele, marque);
    }

    /// <summary>Épaisseur en dessous de laquelle une pièce est considérée comme un plan posé au sol (dalle, marquage, bassin).</summary>
    const float EpaisseurPlan = 0.16f;
    /// <summary>Écart vertical donné à deux plans qui se recouvrent, et hauteur minimale d'un plan au-dessus du terrain.</summary>
    const float EcartEntrePlans = 0.03f;
    public const float GardeAuSol = 0.20f;

    /// <summary>
    /// Deux surfaces plates à la même hauteur scintillent l'une à travers l'autre. Plusieurs modèles en contiennent
    /// (une allée posée sur une dalle, une dalle au niveau du terrain) : on les étage de quelques centimètres,
    /// la plus petite au-dessus, et on note la hauteur du plan le plus bas pour pouvoir décoller le modèle du sol.
    /// </summary>
    static void SeparerLesPlans(GameObject modele, EchelleAjustee marque)
    {
        List<Renderer> plans = new List<Renderer>();
        foreach (Renderer r in modele.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r.GetComponent<HorsVolume>() != null) continue;
            Vector3 taille = r.bounds.size;
            if (taille.y <= EpaisseurPlan && Mathf.Max(taille.x, taille.z) >= 1f) plans.Add(r);
        }
        if (plans.Count == 0) return;

        // Les plus grands d'abord : ils restent en place, les plus petits passent au-dessus.
        plans.Sort((a, b) => (b.bounds.size.x * b.bounds.size.z).CompareTo(a.bounds.size.x * a.bounds.size.z));
        for (int i = 1; i < plans.Count; i++)
        {
            for (int essai = 0; essai < 8; essai++)
            {
                Bounds bi = plans[i].bounds;
                bool conflit = false;
                for (int j = 0; j < i && !conflit; j++)
                {
                    Bounds bj = plans[j].bounds;
                    bool seRecouvrent = bi.min.x < bj.max.x - 0.05f && bi.max.x > bj.min.x + 0.05f && bi.min.z < bj.max.z - 0.05f && bi.max.z > bj.min.z + 0.05f;
                    if (seRecouvrent && Mathf.Abs(bi.max.y - bj.max.y) < EcartEntrePlans * 0.8f) conflit = true;
                }
                if (!conflit) break;
                plans[i].transform.position += Vector3.up * EcartEntrePlans;
                marque.plansDecales++;
            }
        }

        float bas = float.MaxValue;
        foreach (Renderer r in plans) bas = Mathf.Min(bas, r.bounds.max.y);
        marque.aDesPlans = true;
        marque.basDesPlans = bas - modele.transform.position.y;
    }

    /// <summary>Volume englobant les maillages d'un modèle (les particules et les dalles d'aide sont ignorées).</summary>
    public static bool Volume(GameObject modele, out Bounds volume)
    {
        volume = new Bounds();
        bool premier = true;
        foreach (Renderer r in modele.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r.GetComponent<HorsVolume>() != null) continue;
            if (premier) { volume = r.bounds; premier = false; }
            else volume.Encapsulate(r.bounds);
        }
        return !premier;
    }

    static Material MateriauDalle
    {
        get
        {
            if (materiauDalle == null)
            {
                materiauDalle = new Material(Shader.Find("Sprites/Default"));
                materiauDalle.name = "DalleAuSol";
            }
            return materiauDalle;
        }
    }

    public static Mesh MaillageDalle
    {
        get
        {
            if (maillageDalle == null)
            {
                // Carré d'une unité, à plat, visible du dessus.
                maillageDalle = new Mesh();
                maillageDalle.name = "Dalle";
                maillageDalle.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) };
                maillageDalle.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                maillageDalle.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                maillageDalle.RecalculateNormals();
            }
            return maillageDalle;
        }
    }

    /// <summary>Crée une dalle plate colorée (aide visuelle, sans collision).</summary>
    public static DalleAuSol CreerDalle(Transform parent, string nom)
    {
        GameObject go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.layer = 2; // Ignore Raycast
        go.AddComponent<MeshFilter>().sharedMesh = MaillageDalle;
        MeshRenderer rendu = go.AddComponent<MeshRenderer>();
        rendu.sharedMaterial = MateriauDalle;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        go.AddComponent<HorsVolume>();
        return go.AddComponent<DalleAuSol>();
    }
}

/// <summary>Marque un modèle dont l'échelle a déjà été ajustée à son emprise, et garde le facteur appliqué.</summary>
public class EchelleAjustee : MonoBehaviour
{
    public float facteur = 1f;
    /// <summary>Vrai si le modèle contient des surfaces plates posées au sol.</summary>
    public bool aDesPlans;
    /// <summary>Hauteur du plan le plus bas, par rapport à l'origine du modèle.</summary>
    public float basDesPlans;
    /// <summary>Nombre de plans remontés parce qu'ils en recouvraient un autre à la même hauteur.</summary>
    public int plansDecales;
    /// <summary>Hauteur dont le modèle a été relevé pour que son plan le plus bas dépasse du terrain.</summary>
    public float relevage;
}

/// <summary>Marque les objets d'habillage (dalles, parcelles) qui ne comptent pas dans le volume d'un modèle.</summary>
public class HorsVolume : MonoBehaviour
{
}

/// <summary>Dalle colorée posée au sol : emprise d'un bâtiment, case d'un tracé de route, sélection.</summary>
public class DalleAuSol : MonoBehaviour
{
    MeshRenderer rendu;
    MaterialPropertyBlock bloc;

    void Init()
    {
        if (rendu != null) return;
        rendu = GetComponent<MeshRenderer>();
        bloc = new MaterialPropertyBlock();
    }

    public void Couleur(Color c)
    {
        Init();
        bloc.SetColor("_Color", c);
        bloc.SetColor("_RendererColor", c);
        rendu.SetPropertyBlock(bloc);
    }

    /// <summary>Couvre un rectangle du sol, donné par ses bords (en unités du monde).</summary>
    public void CouvrirRectangle(float xMin, float zMin, float xMax, float zMax, float hauteur)
    {
        transform.position = new Vector3((xMin + xMax) / 2f, hauteur, (zMin + zMax) / 2f);
        transform.rotation = Quaternion.identity;
        transform.localScale = new Vector3(xMax - xMin, 1f, zMax - zMin);
    }

    /// <summary>Couvre un carré de cases de la grille, avec une marge intérieure.</summary>
    public void Couvrir(int x, int y, int tailleEnCases, float hauteur, float marge)
    {
        float cote = tailleEnCases * Placement.TailleCase;
        transform.position = new Vector3(x * Placement.TailleCase + cote / 2f, hauteur, y * Placement.TailleCase + cote / 2f);
        transform.rotation = Quaternion.identity;
        transform.localScale = new Vector3(cote - marge * 2f, 1f, cote - marge * 2f);
    }
}

/// <summary>
/// Remplace provisoirement les matériaux d'un modèle (aperçu vert ou rouge avant la pose,
/// rouge sous l'outil de démolition) et sait les remettre.
/// </summary>
public class MateriauxProvisoires
{
    readonly Dictionary<Renderer, Material[]> origine = new Dictionary<Renderer, Material[]>();
    static readonly HashSet<Renderer> enCours = new HashSet<Renderer>();

    /// <summary>Vrai tant que cette pièce porte une couleur provisoire au lieu de ses matériaux.</summary>
    public static bool EnCours(Renderer r)
    {
        return enCours.Contains(r);
    }

    readonly List<RouteOrientationManager> detachees = new List<RouteOrientationManager>();

    public void Appliquer(GameObject modele, Material materiau)
    {
        // La chaussée d'une case de route est dessinée avec celles du quartier : on l'en sort pour la colorer seule.
        RouteOrientationManager route = modele.GetComponent<RouteOrientationManager>();
        if (route != null && !detachees.Contains(route))
        {
            route.Detacher(true);
            detachees.Add(route);
        }
        foreach (Renderer r in modele.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || r.GetComponent<HorsVolume>() != null) continue;
            if (!origine.ContainsKey(r)) origine[r] = r.sharedMaterials;
            enCours.Add(r);
            Material[] remplacants = new Material[origine[r].Length];
            for (int i = 0; i < remplacants.Length; i++) remplacants[i] = materiau;
            r.sharedMaterials = remplacants;
        }
    }

    public void Restaurer()
    {
        foreach (KeyValuePair<Renderer, Material[]> paire in origine)
        {
            if (paire.Key != null) paire.Key.sharedMaterials = paire.Value;
            enCours.Remove(paire.Key);
        }
        origine.Clear();
        enCours.RemoveWhere(r => r == null);
        foreach (RouteOrientationManager route in detachees) if (route != null) route.Detacher(false);
        detachees.Clear();
    }
}
