using System.Collections.Generic;
using UnityEngine;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Le train et l'avion. Une voie ferrée longe le bord est de la carte : au début les trains passent sans
/// s'arrêter ; une gare ferroviaire posée contre la voie raccorde la ville, et les trains se font plus nombreux.
/// Des avions traversent le ciel de temps en temps ; avec un aéroport, ils décollent de sa piste.
/// Tout est dessiné avec des boîtes, sans collision : c'est du décor.
/// </summary>
public class Desserte : MonoBehaviour
{
    public static Desserte Instance { get; private set; }

    /// <summary>Axe de la voie, juste à l'est de la dernière colonne de cases.</summary>
    public static float XDeLaVoie { get { return Equilibrage.TailleCarte * Placement.TailleCase + 5.2f; } }
    const float ZMin = -420f, ZMax = 1620f;

    Transform racine, train, avion;
    readonly Dictionary<Color, Material> materiaux = new Dictionary<Color, Material>();
    float prochainTrain = 6f, prochainAvion = 20f;
    bool trainEnRoute, avionEnVol;
    int sensDuTrain = 1;
    Vector3 capDeLAvion;
    float monteeDeLAvion;

    /// <summary>Position du train le long de la voie, ou NaN s'il n'y en a pas en route.</summary>
    public float ZDuTrain { get { return trainEnRoute && train != null ? train.position.z - sensDuTrain * 40f : float.NaN; } }
    readonly Dictionary<Amenagement, GameObject> quais = new Dictionary<Amenagement, GameObject>();
    float prochainExamenDesQuais;

    /// <summary>
    /// Chaque gare reçoit son quai, côté voie : il va du bord de la carte jusqu'au rail, quelle que soit
    /// l'orientation du bâtiment (son entrée, elle, se tourne vers la route).
    /// </summary>
    void TenirLesQuais(Ville v)
    {
        if (Time.unscaledTime < prochainExamenDesQuais) return;
        prochainExamenDesQuais = Time.unscaledTime + 0.5f;
        List<Amenagement> partis = null;
        foreach (KeyValuePair<Amenagement, GameObject> q in quais)
            if (!v.Amenagements.Contains(q.Key)) { Destroy(q.Value); if (partis == null) partis = new List<Amenagement>(); partis.Add(q.Key); }
        if (partis != null) foreach (Amenagement a in partis) quais.Remove(a);
        foreach (Amenagement a in v.Amenagements)
        {
            if (!(a is GareFerroviaire) || quais.ContainsKey(a)) continue;
            Transform q = new GameObject("Quai").transform;
            q.SetParent(racine, false);
            float bord = Equilibrage.TailleCarte * Placement.TailleCase, longueur = a.Taille * Placement.TailleCase - 2f;
            float z = (a.PosY + a.Taille / 2f) * Placement.TailleCase, largeur = XDeLaVoie - 1.9f - (bord - 3f);
            float x = bord - 3f + largeur / 2f;
            Color beton = new Color(0.72f, 0.70f, 0.66f), metal = new Color(0.34f, 0.36f, 0.39f), jaune = new Color(0.93f, 0.76f, 0.18f);
            Boite(q, beton, new Vector3(x, 0.55f, z), new Vector3(largeur, 1.1f, longueur));
            Boite(q, jaune, new Vector3(XDeLaVoie - 2.2f, 1.11f, z), new Vector3(0.3f, 0.04f, longueur));
            for (float dz = -longueur / 2f + 3f; dz <= longueur / 2f - 3f; dz += 8f)
                Boite(q, metal, new Vector3(bord - 1.6f, 2.8f, z + dz), new Vector3(0.25f, 3.4f, 0.25f));
            Boite(q, metal, new Vector3(bord - 0.4f, 4.6f, z), new Vector3(5.2f, 0.2f, longueur - 2f));
            quais[a] = q.gameObject;
        }
    }

    public int QuaisPoses { get { return quais.Count; } }
    public int TrainsPasses { get; private set; }
    public int AvionsPasses { get; private set; }

    void Start()
    {
        Instance = this;
        racine = new GameObject("Desserte").transform;
        racine.SetParent(transform.parent, false);
        PoserLaVoie();
        DegagerLeCouloir();
        train = ConstruireLeTrain();
        avion = ConstruireLAvion();
        train.gameObject.SetActive(false);
        avion.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    Material Peinture(Color c)
    {
        Material m;
        if (materiaux.TryGetValue(c, out m)) return m;
        m = new Material(Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Glossiness", 0.1f);
        materiaux[c] = m;
        return m;
    }

    Transform Boite(Transform parent, Color couleur, Vector3 centre, Vector3 taille)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = Peinture(couleur);
        return go.transform;
    }

    void PoserLaVoie()
    {
        Transform voie = new GameObject("VoieFerree").transform;
        voie.SetParent(racine, false);
        float x = XDeLaVoie, longueur = ZMax - ZMin, milieu = (ZMax + ZMin) / 2f;
        Boite(voie, new Color(0.62f, 0.60f, 0.55f), new Vector3(x, 0.2f, milieu), new Vector3(6f, 0.4f, longueur));
        Color rail = new Color(0.36f, 0.37f, 0.40f);
        Boite(voie, rail, new Vector3(x - 0.9f, 0.52f, milieu), new Vector3(0.18f, 0.2f, longueur));
        Boite(voie, rail, new Vector3(x + 0.9f, 0.52f, milieu), new Vector3(0.18f, 0.2f, longueur));
        Color traverse = new Color(0.30f, 0.23f, 0.18f);
        for (float z = ZMin; z < ZMax; z += 4f)
            Boite(voie, traverse, new Vector3(x, 0.42f, z), new Vector3(3f, 0.12f, 0.7f));
        // Des poteaux de caténaire, pour qu'on la voie de loin.
        Color poteau = new Color(0.30f, 0.32f, 0.34f);
        for (float z = ZMin; z < ZMax; z += 60f)
        {
            Boite(voie, poteau, new Vector3(x + 3.2f, 4f, z), new Vector3(0.3f, 8f, 0.3f));
            Boite(voie, poteau, new Vector3(x + 1.4f, 7.8f, z), new Vector3(3.8f, 0.2f, 0.2f));
        }
    }

    /// <summary>Les arbres et petits objets du décor plantés sur le tracé de la voie sont retirés de la vue.</summary>
    void DegagerLeCouloir()
    {
        Transform decor = transform.parent != null ? transform.parent.Find("Alentour") : null;
        if (decor == null) return;
        float x = XDeLaVoie;
        int retires = 0;
        foreach (Renderer r in decor.GetComponentsInChildren<Renderer>())
        {
            Bounds b = r.bounds;
            if (Mathf.Max(b.size.x, b.size.z) > 40f) continue;
            if (b.max.x < x - 5f || b.min.x > x + 5f) continue;
            r.enabled = false;
            retires++;
        }
        Debug.Log("Desserte : voie ferrée posée à x = " + x + ", " + retires + " objets du décor écartés.");
    }

    Transform ConstruireLeTrain()
    {
        Transform t = new GameObject("Train").transform;
        t.SetParent(racine, false);
        Color rouge = new Color(0.72f, 0.20f, 0.16f), creme = new Color(0.92f, 0.88f, 0.76f), sombre = new Color(0.20f, 0.20f, 0.23f), vitre = new Color(0.42f, 0.55f, 0.66f);
        for (int k = 0; k < 5; k++)
        {
            float z = -k * 19f;
            Boite(t, sombre, new Vector3(0f, 0.9f, z), new Vector3(2.4f, 0.6f, 17f));
            Boite(t, k == 0 ? rouge : creme, new Vector3(0f, 2.6f, z), new Vector3(2.9f, 2.9f, 18f));
            Boite(t, rouge, new Vector3(0f, 1.5f, z), new Vector3(2.96f, 0.5f, 18.04f));
            Boite(t, vitre, new Vector3(0f, 3.1f, z), new Vector3(2.98f, 0.9f, 15f));
            Boite(t, sombre, new Vector3(0f, 4.15f, z), new Vector3(2.5f, 0.2f, 17.4f));
        }
        Boite(t, vitre, new Vector3(0f, 3.1f, 8.6f), new Vector3(2.4f, 1f, 1f));
        return t;
    }

    Transform ConstruireLAvion()
    {
        Transform t = new GameObject("Avion").transform;
        t.SetParent(racine, false);
        Color blanc = new Color(0.95f, 0.95f, 0.93f), bleu = new Color(0.20f, 0.38f, 0.62f), gris = new Color(0.55f, 0.57f, 0.60f), vitre = new Color(0.30f, 0.40f, 0.52f);
        Boite(t, blanc, new Vector3(0f, 0f, 0f), new Vector3(3.4f, 3.4f, 30f));
        Boite(t, blanc, new Vector3(0f, 0.2f, 16f), new Vector3(2.4f, 2.4f, 3f));
        Boite(t, vitre, new Vector3(0f, 1.3f, 15.6f), new Vector3(2.2f, 0.7f, 1.6f));
        Boite(t, blanc, new Vector3(0f, -0.4f, 1f), new Vector3(32f, 0.4f, 5.5f));
        Boite(t, blanc, new Vector3(0f, 1.2f, -13f), new Vector3(11f, 0.3f, 3f));
        Boite(t, bleu, new Vector3(0f, 3.4f, -12.6f), new Vector3(0.4f, 5f, 4.4f));
        Boite(t, gris, new Vector3(-8f, -1.4f, 2f), new Vector3(1.6f, 1.6f, 3.8f));
        Boite(t, gris, new Vector3(8f, -1.4f, 2f), new Vector3(1.6f, 1.6f, 3.8f));
        Boite(t, bleu, new Vector3(0f, -0.6f, 0f), new Vector3(3.44f, 0.5f, 30.04f));
        return t;
    }

    Amenagement Aeroport(Ville v)
    {
        foreach (Amenagement a in v.Amenagements)
            if (a is Batiment && a.Nom == "Aéroport" && a.EstConnecte) return a;
        return null;
    }

    void Update()
    {
        Ville v = GameManager.VilleActive;
        if (v == null || train == null) return;
        float dt = v.JeuEnPause ? 0f : Time.deltaTime;
        TenirLesQuais(v);

        // ----- Le train -----
        if (trainEnRoute)
        {
            Vector3 p = train.position;
            p.z += sensDuTrain * 62f * dt;
            train.position = p;
            if (p.z > ZMax + 120f || p.z < ZMin - 120f)
            {
                trainEnRoute = false;
                train.gameObject.SetActive(false);
                TrainsPasses++;
                // Une ville raccordée voit passer bien plus de trains.
                prochainTrain = v.GaresFerroviaires > 0 ? Random.Range(8f, 16f) : Random.Range(35f, 60f);
            }
        }
        else if ((prochainTrain -= dt) <= 0f)
        {
            sensDuTrain = -sensDuTrain;
            train.position = new Vector3(XDeLaVoie, 0.2f, sensDuTrain > 0 ? ZMin - 100f : ZMax + 100f);
            train.rotation = Quaternion.Euler(0f, sensDuTrain > 0 ? 0f : 180f, 0f);
            train.gameObject.SetActive(true);
            trainEnRoute = true;
        }

        // ----- L'avion -----
        if (avionEnVol)
        {
            Vector3 p = avion.position + capDeLAvion * 95f * dt;
            p.y = Mathf.Min(260f, p.y + monteeDeLAvion * dt);
            avion.position = p;
            float milieu = Equilibrage.TailleCarte * Placement.TailleCase / 2f;
            if (Mathf.Abs(p.x - milieu) > 1900f || Mathf.Abs(p.z - milieu) > 1900f)
            {
                avionEnVol = false;
                avion.gameObject.SetActive(false);
                AvionsPasses++;
                prochainAvion = Aeroport(v) != null ? Random.Range(14f, 26f) : Random.Range(70f, 120f);
            }
        }
        else if ((prochainAvion -= dt) <= 0f)
        {
            float milieu = Equilibrage.TailleCarte * Placement.TailleCase / 2f;
            Amenagement aeroport = Aeroport(v);
            float angle = Random.Range(0, 4) * 90f + Random.Range(-25f, 25f);
            capDeLAvion = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            if (aeroport != null)
            {
                // Décollage : il part de la piste et grimpe.
                avion.position = Placement.CentreEmprise(aeroport, 6f);
                monteeDeLAvion = 22f;
            }
            else
            {
                // Simple survol, haut dans le ciel.
                avion.position = new Vector3(milieu, Random.Range(170f, 230f), milieu) - capDeLAvion * 1800f;
                monteeDeLAvion = 0f;
            }
            avion.rotation = Quaternion.LookRotation(capDeLAvion) * Quaternion.Euler(monteeDeLAvion > 0f ? -10f : 0f, 0f, 0f);
            avion.gameObject.SetActive(true);
            avionEnVol = true;
        }
    }

    /// <summary>Pour les captures automatiques : fait passer un train et un avion tout de suite.</summary>
    public void FairePasserMaintenant()
    {
        if (!trainEnRoute) prochainTrain = 0f;
        if (!avionEnVol) prochainAvion = 0f;
    }
}
