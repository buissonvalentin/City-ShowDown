using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Le train et l'avion. Une voie ferrée longe le bord est de la carte : au début les trains passent sans
/// s'arrêter ; une gare ferroviaire posée contre la voie raccorde la ville, et les trains se font plus nombreux.
/// La voie sort d'un tunnel au sud et disparaît dans un autre au nord : on ne voit jamais un train naître ou
/// s'évanouir à découvert. Des avions traversent le ciel de temps en temps ; avec un aéroport, ils décollent
/// de sa piste. Tout est dessiné avec des boîtes, sans collision : c'est du décor.
/// </summary>
public class Desserte : MonoBehaviour
{
    public static Desserte Instance { get; private set; }

    /// <summary>Axe de la voie, juste à l'est de la dernière colonne de cases.</summary>
    public static float XDeLaVoie { get { return Equilibrage.TailleCarte * Placement.TailleCase + 5.2f; } }

    // ----- Le tracé, relevé sur le décor par l'outil d'éditeur ReliefDeLaVoie -----
    /// <summary>Les deux bouts de la voie, chacun sous une colline.</summary>
    public const float BoutSud = -350f, BoutNord = 1530f;
    /// <summary>
    /// Les collines que la voie traverse : pour chacune, le z où la pente commence à recouvrir les rails côté sud,
    /// puis côté nord. La première et la dernière cachent les bouts de la voie.
    /// </summary>
    public static readonly float[] Collines = { -360f, -180f, 1216f, 1258f, 1288f, 1347f, 1371f, 1545f };
    /// <summary>
    /// Longueur de la galerie à chaque entrée, dans le même ordre : la distance qu'il faut à la pente pour passer
    /// au-dessus du toit. Zéro : pas d'entrée de ce côté, la voie s'arrête sous la colline.
    /// </summary>
    static readonly float[] Galeries = { 0f, 48f, 7f, 12f, 7f, 14f, 11f, 0f };
    /// <summary>Le long de la carte, un pied de colline recouvrait les rails : il est taillé, et un mur le retient.</summary>
    public const float TrancheeDebut = 112f, TrancheeFin = 194f;

    // Le convoi mesure 94 de long : il part et s'arrête entièrement caché sous la colline.
    const float DepartSud = -245f, ArriveeSud = -311f, DepartNord = 1440f, ArriveeNord = 1470f;
    const float AvantDuTrain = 9.2f, ArriereDuTrain = 85.2f;

    Transform racine, train, avion;
    readonly Dictionary<Color, Material> materiaux = new Dictionary<Color, Material>();
    readonly List<Mesh> maillages = new List<Mesh>();
    readonly Dictionary<MeshFilter, Mesh> reliefDOrigine = new Dictionary<MeshFilter, Mesh>();
    float prochainTrain = 6f, prochainAvion = 20f;
    bool trainEnRoute, avionEnVol;
    int sensDuTrain = 1;
    Vector3 capDeLAvion;
    float monteeDeLAvion;

    /// <summary>Position du train le long de la voie, ou NaN s'il n'y en a pas en route.</summary>
    public float ZDuTrain { get { return trainEnRoute && train != null ? train.position.z - sensDuTrain * 40f : float.NaN; } }
    /// <summary>Faux si le convoi dépasse d'un bout de la voie : il roulerait dans le vide.</summary>
    public bool TrainSurSaVoie
    {
        get
        {
            if (!trainEnRoute || train == null) return true;
            float tete = train.position.z + sensDuTrain * AvantDuTrain, queue = train.position.z - sensDuTrain * ArriereDuTrain;
            return Mathf.Min(tete, queue) >= BoutSud - 0.5f && Mathf.Max(tete, queue) <= BoutNord + 0.5f;
        }
    }
    /// <summary>Entrées de tunnel construites, mur de soutènement posé, passage à niveau du décor retiré : pour les contrôles.</summary>
    public int EntreesDeTunnel { get; private set; }
    public bool MurDeSoutenementPose { get; private set; }
    public bool PassageANiveauRetire { get; private set; }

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
        Transform decor = transform.parent != null ? transform.parent.Find("Alentour") : null;
        PoserLaVoie();
        PercerLesTunnels();
        if (decor != null)
        {
            DegagerLeCouloir(decor);
            TaillerLaTranchee(decor);
            RetirerLePassageANiveau(decor);
        }
        train = ConstruireLeTrain();
        avion = ConstruireLAvion();
        train.gameObject.SetActive(false);
        avion.gameObject.SetActive(false);
        Debug.Log("Desserte : voie de z " + BoutSud + " à " + BoutNord + ", " + EntreesDeTunnel + " entrées de tunnel, mur de soutènement "
            + (MurDeSoutenementPose ? "posé" : "absent") + ", passage à niveau du décor " + (PassageANiveauRetire ? "retiré" : "laissé") + ".");
    }

    void OnDestroy()
    {
        // Le décor retrouve son relief d'origine : une prochaine partie le retaillera.
        foreach (KeyValuePair<MeshFilter, Mesh> o in reliefDOrigine)
            if (o.Key != null) o.Key.sharedMesh = o.Value;
        reliefDOrigine.Clear();
        foreach (Mesh m in maillages) if (m != null) Destroy(m);
        maillages.Clear();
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

    /// <summary>Le noir d'un tunnel : aucune lumière ne s'y accroche.</summary>
    Material Obscurite()
    {
        Material m = Peinture(new Color(0.012f, 0.012f, 0.016f));
        m.SetFloat("_Glossiness", 0f);
        m.SetFloat("_SpecularHighlights", 0f);
        m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.SetFloat("_GlossyReflections", 0f);
        m.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
        return m;
    }

    Transform Boite(Transform parent, Color couleur, Vector3 centre, Vector3 taille)
    {
        return Boite(parent, Peinture(couleur), centre, taille);
    }

    Transform Boite(Transform parent, Material materiau, Vector3 centre, Vector3 taille)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = materiau;
        return go.transform;
    }

    /// <summary>
    /// Réunit les boîtes d'un ensemble en un seul objet par couleur. La voie compte des centaines de traverses :
    /// autant d'objets que l'affichage n'a plus à traiter un par un.
    /// </summary>
    void Fusionner(Transform parent)
    {
        Dictionary<Material, List<CombineInstance>> lots = new Dictionary<Material, List<CombineInstance>>();
        List<GameObject> pieces = new List<GameObject>();
        Matrix4x4 versLeParent = parent.worldToLocalMatrix;
        foreach (MeshFilter mf in parent.GetComponentsInChildren<MeshFilter>())
        {
            Renderer r = mf.GetComponent<Renderer>();
            // Une pièce qu'on ne peut pas lire : on laisse l'ensemble tel quel.
            if (r == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return;
            List<CombineInstance> lot;
            if (!lots.TryGetValue(r.sharedMaterial, out lot)) lots[r.sharedMaterial] = lot = new List<CombineInstance>();
            lot.Add(new CombineInstance { mesh = mf.sharedMesh, transform = versLeParent * mf.transform.localToWorldMatrix });
            pieces.Add(mf.gameObject);
        }
        foreach (KeyValuePair<Material, List<CombineInstance>> lot in lots)
        {
            GameObject go = new GameObject("Lot");
            go.layer = 2;
            go.transform.SetParent(parent, false);
            Mesh m = new Mesh();
            m.name = parent.name;
            if (lot.Value.Count * 24 > 65000) m.indexFormat = IndexFormat.UInt32;
            m.CombineMeshes(lot.Value.ToArray(), true, true);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = lot.Key;
            maillages.Add(m);
        }
        foreach (GameObject piece in pieces) Destroy(piece);
    }

    /// <summary>Vrai sous une colline, au-delà de l'entrée du tunnel : rien de ce qu'on y poserait ne se verrait.</summary>
    static bool SousUneColline(float z, float marge)
    {
        for (int i = 0; i + 1 < Collines.Length; i += 2)
            if (z > Collines[i] - marge && z < Collines[i + 1] + marge) return true;
        return false;
    }

    void PoserLaVoie()
    {
        Transform voie = new GameObject("VoieFerree").transform;
        voie.SetParent(racine, false);
        float x = XDeLaVoie, longueur = BoutNord - BoutSud, milieu = (BoutNord + BoutSud) / 2f;
        Boite(voie, new Color(0.62f, 0.60f, 0.55f), new Vector3(x, 0.2f, milieu), new Vector3(6f, 0.4f, longueur));
        Color rail = new Color(0.36f, 0.37f, 0.40f);
        Boite(voie, rail, new Vector3(x - 0.9f, 0.52f, milieu), new Vector3(0.18f, 0.2f, longueur));
        Boite(voie, rail, new Vector3(x + 0.9f, 0.52f, milieu), new Vector3(0.18f, 0.2f, longueur));
        Color traverse = new Color(0.30f, 0.23f, 0.18f);
        for (float z = BoutSud + 2f; z < BoutNord; z += 4f)
            if (!SousUneColline(z, -1f)) Boite(voie, traverse, new Vector3(x, 0.42f, z), new Vector3(3f, 0.12f, 0.7f));
        // Des poteaux de caténaire, pour qu'on la voie de loin ; aucun dans les tunnels ni devant leurs entrées.
        Color poteau = new Color(0.30f, 0.32f, 0.34f);
        for (float z = -420f; z < BoutNord; z += 60f)
        {
            if (z < BoutSud || SousUneColline(z, 12f)) continue;
            Boite(voie, poteau, new Vector3(x + 3.2f, 4f, z), new Vector3(0.3f, 8f, 0.3f));
            Boite(voie, poteau, new Vector3(x + 1.4f, 7.8f, z), new Vector3(3.8f, 0.2f, 0.2f));
        }
        Fusionner(voie);
    }

    /// <summary>Une entrée de tunnel à chaque flanc de colline que la voie franchit.</summary>
    void PercerLesTunnels()
    {
        Transform tunnels = new GameObject("Tunnels").transform;
        tunnels.SetParent(racine, false);
        for (int i = 0; i < Collines.Length; i++)
        {
            if (Galeries[i] <= 0f) continue;
            // Les rangs pairs sont les flancs sud : leur entrée regarde vers le sud.
            Portail(tunnels, Collines[i], i % 2 == 0 ? -1f : 1f, Galeries[i]);
            EntreesDeTunnel++;
        }
        Fusionner(tunnels);
    }

    /// <summary>
    /// Une entrée de tunnel : une galerie de béton qui sort de la pente, un fronton de pierre, et le noir dedans.
    /// « dehors » vaut +1 quand l'entrée regarde vers le nord, -1 vers le sud ; « pied » est le z où la pente
    /// commence à recouvrir les rails.
    /// </summary>
    void Portail(Transform parent, float pied, float dehors, float longueur)
    {
        float x = XDeLaVoie, bouche = pied + dehors * 4f, fond = pied - dehors * longueur;
        float milieu = (bouche + fond) / 2f, portee = Mathf.Abs(bouche - fond);
        Color beton = new Color(0.66f, 0.64f, 0.60f), pierre = new Color(0.77f, 0.74f, 0.67f);
        Boite(parent, beton, new Vector3(x - 3.2f, 3.35f, milieu), new Vector3(0.6f, 6.7f, portee));
        Boite(parent, beton, new Vector3(x + 3.2f, 3.35f, milieu), new Vector3(0.6f, 6.7f, portee));
        Boite(parent, beton, new Vector3(x, 6.45f, milieu), new Vector3(7f, 0.5f, portee));
        // Le fronton, un peu en avant de la galerie.
        float devant = bouche + dehors * 0.2f;
        Boite(parent, pierre, new Vector3(x - 3.5f, 3.7f, devant), new Vector3(1.2f, 7.4f, 1.2f));
        Boite(parent, pierre, new Vector3(x + 3.5f, 3.7f, devant), new Vector3(1.2f, 7.4f, 1.2f));
        Boite(parent, pierre, new Vector3(x, 6.75f, devant), new Vector3(8.2f, 1.3f, 1.2f));
        Boite(parent, pierre, new Vector3(x, 7.55f, devant), new Vector3(8.8f, 0.3f, 1.5f));
        // L'obscurité, trois mètres derrière le fronton : le train s'y enfonce et disparaît, et la pente
        // qui recouvre les rails un peu plus loin ne se voit pas.
        float seuil = bouche - dehors * 3f;
        Boite(parent, Obscurite(), new Vector3(x, 3.1f, (seuil + fond) / 2f), new Vector3(5.78f, 6.16f, Mathf.Abs(seuil - fond)));
    }

    /// <summary>Les arbres et petits objets du décor plantés sur le tracé de la voie sont retirés de la vue.</summary>
    void DegagerLeCouloir(Transform decor)
    {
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

    // ----- La tranchée -----

    /// <summary>
    /// Entre TrancheeDebut et TrancheeFin, le pied d'une colline du décor recouvrait les rails. Il est taillé à la
    /// verticale, à l'est de la voie, et un mur de soutènement retient ce qui reste de la pente.
    /// </summary>
    void TaillerLaTranchee(Transform decor)
    {
        float xMur = XDeLaVoie + 4.3f;
        // Les arêtes de la taille, deux points par arête : le mur en épouse le profil.
        List<Vector3> coupe = new List<Vector3>();
        foreach (MeshFilter mf in decor.GetComponentsInChildren<MeshFilter>())
        {
            Mesh origine = mf.sharedMesh;
            Renderer r = mf.GetComponent<Renderer>();
            if (origine == null || r == null || !r.enabled) continue;
            Bounds b = r.bounds;
            // Une colline : grande et haute. Les petits objets ont déjà été écartés.
            if (b.size.y < 8f || Mathf.Max(b.size.x, b.size.z) <= 40f) continue;
            if (b.min.x > xMur || b.max.x < xMur - 12f || b.max.z < TrancheeDebut || b.min.z > TrancheeFin) continue;
            if (!origine.isReadable)
            {
                Debug.Log("Desserte : la colline « " + mf.name + " » ne peut pas être taillée (maillage illisible).");
                continue;
            }
            Mesh taille = Tailler(mf.transform.localToWorldMatrix, origine, xMur, coupe);
            if (taille == null) continue;
            reliefDOrigine[mf] = origine;
            mf.sharedMesh = taille;
            maillages.Add(taille);
        }
        if (coupe.Count == 0) return;

        Transform mur = new GameObject("MurDeSoutenement").transform;
        mur.SetParent(racine, false);
        Color pierre = new Color(0.70f, 0.67f, 0.61f), chaperon = new Color(0.79f, 0.76f, 0.69f);
        const float pas = 3f;
        for (float z = TrancheeDebut - 6f; z < TrancheeFin + 6f; z += pas)
        {
            float h = 0f;
            for (float dz = -1.5f; dz <= pas + 1.5f; dz += 0.5f) h = Mathf.Max(h, HauteurDeLaCoupe(coupe, z + dz));
            if (h < 0.15f) continue;
            // Le mur dépasse la pente d'un bon demi-mètre, par paliers d'un demi-mètre.
            h = Mathf.Ceil((h + 0.5f) * 2f) / 2f;
            Boite(mur, pierre, new Vector3(xMur - 0.1f, h / 2f, z + pas / 2f), new Vector3(0.8f, h, pas + 0.02f));
            Boite(mur, chaperon, new Vector3(xMur - 0.1f, h + 0.1f, z + pas / 2f), new Vector3(1.1f, 0.2f, pas + 0.02f));
            MurDeSoutenementPose = true;
        }
        Fusionner(mur);
    }

    /// <summary>Hauteur de la pente au droit du mur, à cette abscisse z : la plus haute des arêtes de la taille.</summary>
    static float HauteurDeLaCoupe(List<Vector3> coupe, float z)
    {
        float h = 0f;
        for (int i = 0; i + 1 < coupe.Count; i += 2)
        {
            Vector3 p = coupe[i], q = coupe[i + 1];
            if (z < Mathf.Min(p.z, q.z) || z > Mathf.Max(p.z, q.z)) continue;
            float t = Mathf.Abs(q.z - p.z) < 0.0001f ? 0f : (z - p.z) / (q.z - p.z);
            h = Mathf.Max(h, Mathf.Lerp(p.y, q.y, t));
        }
        return h;
    }

    /// <summary>
    /// Copie du maillage d'une colline, privée de ce qui dépasse à l'ouest du mur (x plus petit que xMur) le long
    /// de la tranchée. Les triangles à cheval sont recoupés ; les arêtes neuves sont notées dans « coupe ».
    /// Rend null si la colline ne touche pas la tranchée.
    /// </summary>
    static Mesh Tailler(Matrix4x4 versLeMonde, Mesh origine, float xMur, List<Vector3> coupe)
    {
        List<Vector3> sommets = new List<Vector3>(), normales = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>();
        List<Vector4> tangentes = new List<Vector4>();
        List<Color> couleurs = new List<Color>();
        origine.GetVertices(sommets);
        origine.GetNormals(normales);
        origine.GetUVs(0, uv);
        origine.GetUVs(1, uv2);
        origine.GetTangents(tangentes);
        origine.GetColors(couleurs);
        int n = sommets.Count;
        bool avecNormales = normales.Count == n, avecUv = uv.Count == n, avecUv2 = uv2.Count == n, avecTangentes = tangentes.Count == n, avecCouleurs = couleurs.Count == n;
        List<Vector3> monde = new List<Vector3>(n);
        for (int i = 0; i < n; i++) monde.Add(versLeMonde.MultiplyPoint3x4(sommets[i]));

        // Un sommet neuf sur l'arête i-j, là où elle traverse le plan du mur.
        System.Func<int, int, int> couper = (i, j) =>
        {
            float t = Mathf.Clamp01((xMur - monde[i].x) / (monde[j].x - monde[i].x));
            sommets.Add(Vector3.Lerp(sommets[i], sommets[j], t));
            monde.Add(Vector3.Lerp(monde[i], monde[j], t));
            if (avecNormales) normales.Add(Vector3.Lerp(normales[i], normales[j], t).normalized);
            if (avecUv) uv.Add(Vector2.Lerp(uv[i], uv[j], t));
            if (avecUv2) uv2.Add(Vector2.Lerp(uv2[i], uv2[j], t));
            if (avecTangentes) tangentes.Add(Vector4.Lerp(tangentes[i], tangentes[j], t));
            if (avecCouleurs) couleurs.Add(Color.Lerp(couleurs[i], couleurs[j], t));
            return sommets.Count - 1;
        };

        bool touche = false;
        List<int>[] parties = new List<int>[origine.subMeshCount];
        for (int s = 0; s < origine.subMeshCount; s++)
        {
            int[] t = origine.GetTriangles(s);
            List<int> gardes = new List<int>(t.Length);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                bool da = monde[a].x < xMur, db = monde[b].x < xMur, dc = monde[c].x < xMur;
                int dehors = (da ? 1 : 0) + (db ? 1 : 0) + (dc ? 1 : 0);
                float zMin = Mathf.Min(monde[a].z, Mathf.Min(monde[b].z, monde[c].z)), zMax = Mathf.Max(monde[a].z, Mathf.Max(monde[b].z, monde[c].z));
                // Du bon côté du mur, ou hors de la tranchée : le triangle reste tel quel.
                if (dehors == 0 || zMax < TrancheeDebut - 2f || zMin > TrancheeFin + 2f)
                {
                    gardes.Add(a); gardes.Add(b); gardes.Add(c);
                    continue;
                }
                touche = true;
                if (dehors == 3) continue;
                // On tourne le triangle pour que son sommet isolé vienne en premier, sans changer son sens.
                bool isole = dehors == 1;
                if ((isole ? db : !db)) { int tmp = a; a = b; b = c; c = tmp; }
                else if ((isole ? dc : !dc)) { int tmp = c; c = b; b = a; a = tmp; }
                int ab = couper(a, b), ca = couper(c, a);
                if (isole)
                {
                    // Un seul sommet retiré : il reste un quadrilatère.
                    gardes.Add(ab); gardes.Add(b); gardes.Add(c);
                    gardes.Add(ab); gardes.Add(c); gardes.Add(ca);
                }
                else
                {
                    // Un seul sommet gardé : il reste un triangle plus petit.
                    gardes.Add(a); gardes.Add(ab); gardes.Add(ca);
                }
                coupe.Add(monde[ab]);
                coupe.Add(monde[ca]);
            }
            parties[s] = gardes;
        }
        if (!touche) return null;

        Mesh copie = new Mesh();
        copie.name = origine.name + " (taillé)";
        copie.indexFormat = sommets.Count > 65000 ? IndexFormat.UInt32 : origine.indexFormat;
        copie.SetVertices(sommets);
        if (avecNormales) copie.SetNormals(normales);
        if (avecUv) copie.SetUVs(0, uv);
        if (avecUv2) copie.SetUVs(1, uv2);
        if (avecTangentes) copie.SetTangents(tangentes);
        if (avecCouleurs) copie.SetColors(couleurs);
        copie.subMeshCount = origine.subMeshCount;
        for (int s = 0; s < parties.Length; s++) copie.SetTriangles(parties[s], s);
        copie.RecalculateBounds();
        return copie;
    }

    // ----- Le passage à niveau du décor -----

    /// <summary>
    /// Derrière la gare du décor, à l'ouest, une route coupait la voie à niveau pour quelques mètres de rails en
    /// cul-de-sac. La voie s'arrête désormais avant la route, contre un heurtoir : plus aucune route ne croise de
    /// rails à niveau (l'autre rencontre, sur l'autoroute, est un viaduc).
    /// </summary>
    void RetirerLePassageANiveau(Transform decor)
    {
        string[] retires = { "SPW_Urban_RailRoad_2way Road Cross_01", "SPW_Urban_RailRoad_01 (31)", "SPW_Urban_RailRoad_02 (4)" };
        int n = 0;
        foreach (string nom in retires)
        {
            Transform t = decor.Find(nom);
            if (t == null) continue;
            t.gameObject.SetActive(false);
            n++;
        }
        PassageANiveauRetire = n == retires.Length;
        Transform heurtoir = decor.Find("SPW_Urban_Road Props_Stop Barrier_02 (28)"), dernierRail = decor.Find("SPW_Urban_RailRoad_01 (30)");
        if (PassageANiveauRetire && heurtoir != null && dernierRail != null)
            heurtoir.position = new Vector3(dernierRail.position.x, heurtoir.position.y, dernierRail.position.z + 8.5f);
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
        Fusionner(t);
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
        Fusionner(t);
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
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("train et avion", chrono);
    }

    void Actualiser()
    {
        Ville v = GameManager.VilleActive;
        if (v == null || train == null) return;
        float dt = v.JeuEnPause ? 0f : Time.deltaTime;
        TenirLesQuais(v);

        // ----- Le train : il sort d'un tunnel, longe la carte et disparaît dans le tunnel d'en face -----
        if (trainEnRoute)
        {
            Vector3 p = train.position;
            p.z += sensDuTrain * 62f * dt;
            train.position = p;
            if (sensDuTrain > 0 ? p.z >= ArriveeNord : p.z <= ArriveeSud)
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
            train.position = new Vector3(XDeLaVoie, 0.2f, sensDuTrain > 0 ? DepartSud : DepartNord);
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
