using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Les vues de la carte : un voile brun sur l'écran quand la ville est polluée, et trois lectures de la ville
/// en couleurs posées au sol — pollution (qui salit, qui assainit), voisinage (logements gênés ou valorisés,
/// et les zones qui en sont la cause), bonheur (chaque logement selon l'humeur de ses habitants).
/// </summary>
public class Vues : MonoBehaviour
{
    public static Vues Instance { get; private set; }

    public enum Vue { Aucune, Pollution, Voisinage, Bonheur }

    public Vue Courante { get; private set; }

    Image voile;
    Transform racine;
    readonly List<DalleAuSol> dalles = new List<DalleAuSol>();
    float prochainDessin;

    public void Installer(Transform canvas)
    {
        Instance = this;
        RectTransform rt = UiRuntime.CreerPanneau(canvas, "VoileDePollution", new Color(0.45f, 0.36f, 0.20f, 0f), 0);
        UiRuntime.Etirer(rt, 0, 0);
        rt.SetAsFirstSibling();
        voile = rt.GetComponent<Image>();
        voile.sprite = null;
        voile.raycastTarget = false;
        racine = new GameObject("Vues").transform;
        racine.SetParent(transform.parent, false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Opacité du voile, de 0 à 0,34 (pour les rapports automatiques).</summary>
    public float Voile { get { return voile != null ? voile.color.a : 0f; } }

    public static string Nom(Vue v)
    {
        return v == Vue.Pollution ? "Pollution" : v == Vue.Voisinage ? "Voisinage" : v == Vue.Bonheur ? "Bonheur" : "Carte normale";
    }

    public static string Legende(Vue v)
    {
        switch (v)
        {
            case Vue.Pollution: return "Vue Pollution : en rouge ce qui salit la ville (plus c'est vif, plus c'est fort), en vert ce qui l'assainit.";
            case Vue.Voisinage: return "Vue Voisinage : logements gênés en rouge, valorisés en vert ; les halos montrent d'où vient la gêne ou l'agrément.";
            case Vue.Bonheur: return "Vue Bonheur : chaque logement du rouge (on s'en va) au vert (on s'y plaît).";
            default: return "Carte normale.";
        }
    }

    public void Suivante()
    {
        Montrer((Vue)(((int)Courante + 1) % 4));
    }

    public void Montrer(Vue v)
    {
        Courante = v;
        prochainDessin = 0f;
    }

    void Update()
    {
        Ville v = GameManager.VilleActive;
        if (v == null || voile == null) return;
        // Le voile : rien sous 10 de pollution, puis de plus en plus épais.
        float cible = Mathf.Clamp01((v.Pollution - 10f) / 60f) * 0.34f;
        Color c = voile.color;
        c.a = Mathf.MoveTowards(c.a, cible, Time.unscaledDeltaTime * 0.08f);
        voile.color = c;

        if (Time.unscaledTime < prochainDessin) return;
        prochainDessin = Time.unscaledTime + 1f;
        Dessiner(v);
    }

    DalleAuSol Dalle(ref int n)
    {
        if (n >= dalles.Count) dalles.Add(Placement.CreerDalle(racine, "Vue"));
        DalleAuSol d = dalles[n++];
        d.gameObject.SetActive(true);
        return d;
    }

    static Color Entre(Color a, Color b, float t)
    {
        return Color.Lerp(a, b, Mathf.Clamp01(t));
    }

    void Dessiner(Ville v)
    {
        int n = 0;
        Color rouge = new Color(0.90f, 0.18f, 0.14f, 0.9f), vert = new Color(0.15f, 0.70f, 0.28f, 0.9f), jaune = new Color(1f, 0.78f, 0.10f, 0.9f);
        if (Courante != Vue.Aucune)
            foreach (Amenagement a in v.Amenagements)
            {
                if (a is Route) continue;
                if (Courante == Vue.Pollution)
                {
                    if (a.Pollution == 0) continue;
                    DalleAuSol d = Dalle(ref n);
                    d.Couvrir(a.PosX, a.PosY, a.Taille, 0.5f, -4f);
                    Color c = a.Pollution > 0 ? rouge : vert;
                    c.a = Mathf.Lerp(0.6f, 0.95f, Mathf.Abs(a.Pollution) / 30f);
                    d.Couleur(c);
                    // Le halo : la portée de ce qu'il rejette.
                    int rayon = Ville.RayonDeNuisance(a);
                    if (a.Pollution > 0 && rayon > 0)
                    {
                        DalleAuSol halo = Dalle(ref n);
                        halo.Couvrir(a.PosX - rayon, a.PosY - rayon, a.Taille + 2 * rayon, 0.36f + 0.004f * n, 0f);
                        halo.Couleur(new Color(0.90f, 0.18f, 0.14f, 0.30f));
                    }
                }
                else if (Courante == Vue.Voisinage)
                {
                    Logement l = a as Logement;
                    if (l != null)
                    {
                        float agrement = v.AgrementEn(l.PosX, l.PosY, l.Taille, l);
                        DalleAuSol d = Dalle(ref n);
                        d.Couvrir(a.PosX, a.PosY, a.Taille, 0.5f, -4f);
                        d.Couleur(agrement < -5f ? Entre(jaune, rouge, -agrement / 30f) : agrement > 5f ? Entre(jaune, vert, agrement / 30f) : jaune);
                        continue;
                    }
                    if (!a.EstConnecte) continue;
                    int nuisance = Ville.RayonDeNuisance(a), bienfait = Ville.RayonDAgrement(a);
                    if (nuisance > 0)
                    {
                        DalleAuSol halo = Dalle(ref n);
                        halo.Couvrir(a.PosX - nuisance, a.PosY - nuisance, a.Taille + 2 * nuisance, 0.36f + 0.004f * n, 0f);
                        halo.Couleur(new Color(0.90f, 0.18f, 0.14f, 0.30f));
                    }
                    if (bienfait > 0)
                    {
                        DalleAuSol halo = Dalle(ref n);
                        halo.Couvrir(a.PosX - bienfait, a.PosY - bienfait, a.Taille + 2 * bienfait, 0.36f + 0.004f * n, 0f);
                        halo.Couleur(new Color(0.22f, 0.72f, 0.32f, 0.30f));
                    }
                }
                else
                {
                    Logement l = a as Logement;
                    if (l == null) continue;
                    float bonheur = v.BonheurDuLogement(l);
                    DalleAuSol d = Dalle(ref n);
                    d.Couvrir(a.PosX, a.PosY, a.Taille, 0.5f, -4f);
                    d.Couleur(bonheur < 55f ? Entre(rouge, jaune, (bonheur - 25f) / 30f) : Entre(jaune, vert, (bonheur - 55f) / 30f));
                }
            }
        for (int i = n; i < dalles.Count; i++) dalles[i].gameObject.SetActive(false);
    }
}
