using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Fait circuler des voitures sur les routes de la ville. Chaque voiture va d'un bâtiment relié
/// (ou de la sortie de la ville) à un autre, en suivant les cases de route et en roulant à droite.
/// Le nombre de voitures suit la population. Le trajet est calculé sur la grille de la simulation :
/// aucun maillage de navigation n'est nécessaire.
/// </summary>
public class Circulation : MonoBehaviour
{
    const int MaxVoitures = 80;
    const float HabitantsParVoiture = 30f;
    const float DecalageVoie = 2.2f;
    const float HauteurRoute = 0.22f;
    const float VitesseMin = 14f;
    const float VitesseMax = 20f;
    const float DistanceDeSecurite = 8f;
    const float PartDesTrajetsVersLaSortie = 0.35f;

    class Voiture
    {
        public Transform t;
        public List<Vector3> points;
        public List<Vector2Int> cases;
        public int prochain;
        public float vitesse;
        public float vitesseActuelle;
        public float age;
        public bool arrivee;
        public float disparition;
    }

    readonly List<Voiture> voitures = new List<Voiture>();
    readonly List<GameObject> modeles = new List<GameObject>();
    readonly List<Vector2Int> portes = new List<Vector2Int>();
    Transform reserve;
    Transform racine;
    int dernierNombreAmenagements = -1;
    float prochaineApparition;
    float prochainRecensement;

    public int NombreDeVoitures
    {
        get { return voitures.Count; }
    }

    void Start()
    {
        racine = new GameObject("Voitures").transform;
        racine.SetParent(transform.parent, false);

        // Les modèles d'origine portent un agent de navigation et un ancien script de conduite :
        // on en garde une copie nettoyée, rangée dans un objet inactif, qui sert de moule.
        reserve = new GameObject("ModelesVoitures").transform;
        reserve.SetParent(racine, false);
        reserve.gameObject.SetActive(false);
        BanqueInterface banque = BanqueInterface.Instance;
        if (banque == null) return;
        foreach (GameObject prefab in banque.voitures)
        {
            if (prefab == null) continue;
            GameObject copie = Instantiate(prefab, reserve);
            foreach (CarBehaviour c in copie.GetComponentsInChildren<CarBehaviour>(true)) DestroyImmediate(c);
            foreach (UnityEngine.AI.NavMeshAgent a in copie.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) DestroyImmediate(a);
            foreach (Collider col in copie.GetComponentsInChildren<Collider>(true)) DestroyImmediate(col);
            modeles.Add(copie);
        }
    }

    void Update()
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null || modeles.Count == 0) return;

        // Une partie chargée ou relancée : on repart d'une route vide.
        if (ville.Amenagements.Count != dernierNombreAmenagements || Time.time >= prochainRecensement)
        {
            dernierNombreAmenagements = ville.Amenagements.Count;
            prochainRecensement = Time.time + 4f;
            RecenserLesPortes(ville);
        }

        if (!ville.JeuEnPause && Time.time >= prochaineApparition)
        {
            prochaineApparition = Time.time + Random.Range(0.25f, 0.7f);
            int cible = Mathf.Min(MaxVoitures, Mathf.CeilToInt(ville.Population / HabitantsParVoiture));
            if (voitures.Count < cible) FaireApparaitre(ville);
        }

        float dt = ville.JeuEnPause ? 0f : Time.deltaTime;
        for (int i = voitures.Count - 1; i >= 0; i--)
        {
            Voiture v = voitures[i];
            if (dt > 0f) Avancer(v, ville, dt);
            if (v.arrivee && v.disparition <= 0f)
            {
                Destroy(v.t.gameObject);
                voitures.RemoveAt(i);
            }
        }
    }

    static bool EstRoute(Ville ville, int x, int y)
    {
        return Reseau.EstRoute(ville.Map, x, y);
    }

    /// <summary>Cases de route qui bordent un bâtiment relié : ce sont les départs et arrivées possibles.</summary>
    void RecenserLesPortes(Ville ville)
    {
        portes.Clear();
        foreach (Amenagement a in ville.Amenagements)
        {
            if (a is Route || !a.EstConnecte) continue;
            bool trouve = false;
            for (int i = 0; i < a.Taille && !trouve; i++)
            {
                // On longe les quatre côtés du bâtiment à la recherche d'une case de route.
                Vector2Int[] bord =
                {
                    new Vector2Int(a.PosX + i, a.PosY - 1), new Vector2Int(a.PosX + i, a.PosY + a.Taille),
                    new Vector2Int(a.PosX - 1, a.PosY + i), new Vector2Int(a.PosX + a.Taille, a.PosY + i),
                };
                foreach (Vector2Int c in bord)
                {
                    if (!EstRoute(ville, c.x, c.y)) continue;
                    portes.Add(c);
                    trouve = true;
                    break;
                }
            }
        }
    }

    void FaireApparaitre(Ville ville)
    {
        if (portes.Count == 0) return;
        Vector2Int sortie = new Vector2Int(Ville.SortieX, Ville.SortieY);
        Vector2Int depart = portes[Random.Range(0, portes.Count)];
        Vector2Int arrivee = portes[Random.Range(0, portes.Count)];
        if (portes.Count < 2 || Random.value < PartDesTrajetsVersLaSortie)
        {
            if (Random.value < 0.5f) depart = sortie; else arrivee = sortie;
        }
        if (depart == arrivee) return;

        List<Vector2Int> chemin = TrouverChemin(ville, depart, arrivee);
        if (chemin == null || chemin.Count < 2) return;

        List<Vector3> points = PointsDePassage(chemin);
        GameObject go = Instantiate(modeles[Random.Range(0, modeles.Count)], racine);
        go.SetActive(true);
        go.transform.position = points[0];
        go.transform.rotation = Quaternion.LookRotation(points[1] - points[0]);
        go.transform.localScale = Vector3.zero;

        Voiture v = new Voiture();
        v.t = go.transform;
        v.points = points;
        v.cases = chemin;
        v.prochain = 1;
        v.vitesse = Random.Range(VitesseMin, VitesseMax);
        voitures.Add(v);
    }

    static List<Vector2Int> TrouverChemin(Ville ville, Vector2Int depart, Vector2Int arrivee)
    {
        return Reseau.PlusCourtChemin(ville.Map, depart, arrivee);
    }

    static Vector3 Centre(Vector2Int c)
    {
        return new Vector3(c.x * 10f + 5f, HauteurRoute, c.y * 10f + 5f);
    }

    static Vector3 Droite(Vector3 direction)
    {
        return Vector3.Cross(Vector3.up, direction).normalized;
    }

    /// <summary>
    /// Transforme une suite de cases en points de passage décalés sur la voie de droite.
    /// Dans un virage, le point est décalé selon la voie d'arrivée et la voie de départ à la fois.
    /// </summary>
    static List<Vector3> PointsDePassage(List<Vector2Int> chemin)
    {
        List<Vector3> points = new List<Vector3>(chemin.Count);
        for (int i = 0; i < chemin.Count; i++)
        {
            Vector3 centre = Centre(chemin[i]);
            Vector3 avant = i > 0 ? (centre - Centre(chemin[i - 1])).normalized : Vector3.zero;
            Vector3 apres = i < chemin.Count - 1 ? (Centre(chemin[i + 1]) - centre).normalized : Vector3.zero;
            if (avant == Vector3.zero) avant = apres;
            if (apres == Vector3.zero) apres = avant;
            Vector3 decalage = Droite(avant) * DecalageVoie;
            if (Vector3.Dot(avant, apres) < 0.9f) decalage += Droite(apres) * DecalageVoie;
            points.Add(centre + decalage);
        }
        return points;
    }

    void Avancer(Voiture v, Ville ville, float dt)
    {
        v.age += dt;
        if (v.arrivee)
        {
            v.disparition -= dt;
            v.t.localScale = Vector3.one * Mathf.Clamp01(v.disparition / 0.3f);
            return;
        }
        v.t.localScale = Vector3.one * Mathf.Clamp01(v.age / 0.3f);

        // La route a pu être détruite sous les roues.
        Vector2Int prochaineCase = v.cases[Mathf.Min(v.prochain, v.cases.Count - 1)];
        if (!EstRoute(ville, prochaineCase.x, prochaineCase.y))
        {
            Terminer(v);
            return;
        }

        Vector2Int ici = Placement.Case(v.t.position);
        float saturation = ville.SaturationEn(ici.x, ici.y);
        float fluidite = saturation > 1f ? 0.3f : saturation > 0.8f ? 0.65f : 1f;
        float cible = v.vitesse * Ralentissement(v) * fluidite;
        v.vitesseActuelle = Mathf.MoveTowards(v.vitesseActuelle, cible, 30f * dt);

        float reste = v.vitesseActuelle * dt;
        while (reste > 0f && !v.arrivee)
        {
            Vector3 versPoint = v.points[v.prochain] - v.t.position;
            float distance = versPoint.magnitude;
            if (distance <= reste)
            {
                v.t.position = v.points[v.prochain];
                reste -= distance;
                v.prochain++;
                if (v.prochain >= v.points.Count) Terminer(v);
            }
            else
            {
                v.t.position += versPoint / distance * reste;
                reste = 0f;
            }
        }

        if (!v.arrivee)
        {
            Vector3 direction = v.points[v.prochain] - v.t.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
                v.t.rotation = Quaternion.RotateTowards(v.t.rotation, Quaternion.LookRotation(direction), 300f * dt);
        }
    }

    void Terminer(Voiture v)
    {
        v.arrivee = true;
        v.disparition = 0.3f;
    }

    /// <summary>Ralentit derrière une voiture qui roule devant, dans la même voie.</summary>
    float Ralentissement(Voiture v)
    {
        Vector3 avant = v.t.forward;
        float facteur = 1f;
        foreach (Voiture autre in voitures)
        {
            if (autre == v || autre.arrivee) continue;
            Vector3 ecart = autre.t.position - v.t.position;
            float devant = Vector3.Dot(ecart, avant);
            if (devant <= 0f || devant > DistanceDeSecurite) continue;
            float lateral = Mathf.Abs(Vector3.Dot(ecart, Droite(avant)));
            if (lateral > 1.6f || Vector3.Dot(autre.t.forward, avant) < 0.5f) continue;
            facteur = Mathf.Min(facteur, Mathf.Clamp01((devant - 5f) / (DistanceDeSecurite - 5f)));
        }
        return facteur;
    }
}
