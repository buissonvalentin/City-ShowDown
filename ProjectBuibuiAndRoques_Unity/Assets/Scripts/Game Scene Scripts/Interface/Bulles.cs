using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Ce qui demande l'attention du maire se montre là où ça se passe : une bulle au-dessus du bâtiment concerné
/// (la demande d'un habitant et son délai, un bâtiment sans route, un bâtiment à l'arrêt). La demande reste
/// accrochée au bord de l'écran quand son immeuble est hors champ, pour qu'on ne la rate pas.
/// Les humeurs — un sourire ou une grimace — passent quelques secondes au-dessus des logements qu'un nouveau
/// bâtiment vient de valoriser ou de gêner.
/// </summary>
public class Bulles : MonoBehaviour
{
    public static Bulles Instance { get; private set; }

    class Sujet
    {
        public Amenagement cible;
        public string icone, texte, aide;
        public Color couleur;
        public bool tientAuBord;
        public System.Action clic;
    }

    class Bulle
    {
        public RectTransform rt;
        public Image icone, pointe;
        public Outline trait;
        public Text texte;
        public Button bouton;
        public Infobulle aide;
        public Sujet sujet;
    }

    class Humeur
    {
        public RectTransform rt;
        public Image image;
        public Vector3 monde;
        public float naissance;
    }

    const int BullesParSorte = 6;
    const float DureeHumeur = 3.2f;

    InterfaceJeu hud;
    GameManager gm;
    MouseRayCast souris;
    RectTransform couche, coucheDevant;
    readonly List<Bulle> bulles = new List<Bulle>();
    readonly List<Sujet> sujets = new List<Sujet>();
    readonly List<Humeur> humeurs = new List<Humeur>();
    float prochainCalcul;

    /// <summary>Nombre de bulles montrées (pour les rapports automatiques).</summary>
    public int Montrees { get; private set; }

    public void Installer(InterfaceJeu interfaceJeu, Transform racine)
    {
        Instance = this;
        hud = interfaceJeu;
        gm = GetComponent<GameManager>();
        souris = FindObjectOfType<MouseRayCast>(true);
        couche = UiRuntime.CreerVide(racine, "Bulles");
        UiRuntime.Etirer(couche, 0, 0);
        // Sous tout le reste de l'interface : une bulle ne passe jamais devant un panneau.
        couche.SetAsFirstSibling();
    }

    void Start()
    {
        // Créée après toute l'interface, donc par-dessus : une bulle retenue au bord de l'écran ne doit pas
        // disparaître sous une colonne d'alertes.
        coucheDevant = UiRuntime.CreerVide(couche.parent, "BullesAuBord");
        UiRuntime.Etirer(coucheDevant, 0, 0);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Recenser()
    {
        sujets.Clear();
        Ville v = gm.ville;
        if (v == null || gm.PartieTerminee) return;

        Demande d = v.DemandeEnCours;
        if (d != null && d.Qui != null && d.Qui.Logement != null)
        {
            int reste = Mathf.Max(0, d.Echeance - v.NumeroTour);
            sujets.Add(new Sujet
            {
                cible = d.Qui.Logement,
                icone = "Chat",
                texte = reste + " mois",
                couleur = reste <= 3 ? UiRuntime.Rouge : UiRuntime.Bleu,
                tientAuBord = true,
                aide = "<b>Demande d'un habitant</b>  ·  encore " + reste + " mois\n" + d.Texte + "\n<b>Tenue</b> : +" + Equilibrage.PointsParDemande + " points et +" + Equilibrage.BonheurParDemandeTenue + " de bonheur pour sa classe. Sinon elle tombe, sans sanction.\n<b>Cliquez</b> pour aller voir.",
                clic = () => hud.MontrerLaDemande(),
            });
        }

        int sansRoute = 0, arretes = 0;
        foreach (Amenagement a in v.Amenagements)
        {
            if (!(a is Batiment)) continue;
            Amenagement cible = a;
            if (!a.EstConnecte)
            {
                if (sansRoute++ >= BullesParSorte) continue;
                sujets.Add(new Sujet
                {
                    cible = a,
                    icone = "Chainlink",
                    texte = "sans route",
                    couleur = UiRuntime.Rouge,
                    aide = "<b>« " + a.NomAffiche + " » n'est pas relié</b>\nUne route qui mène à la sortie de la ville doit passer devant son entrée. Cliquez : les cases où elle doit passer sont marquées au sol.",
                    clic = () => { if (souris != null) { souris.AllerVoir(cible); souris.Selectionner(cible); } },
                });
            }
            else if (v.ALArret(a))
            {
                if (arretes++ >= BullesParSorte) continue;
                sujets.Add(new Sujet
                {
                    cible = a,
                    icone = "Sandclock",
                    texte = "à l'arrêt",
                    couleur = UiRuntime.Orange,
                    aide = "<b>« " + a.NomAffiche + " » est à l'arrêt</b>\nSon camion de livraison n'arrive pas (bouchon, détour trop long, tronçon interdit) : il ne rapporte plus rien. Élargissez la rue ou ouvrez un autre accès.",
                    clic = () => { if (souris != null) { souris.AllerVoir(cible); souris.Selectionner(cible); } },
                });
            }
        }
    }

    Bulle Creer()
    {
        Bulle b = new Bulle();
        b.rt = UiRuntime.CreerPanneau(couche, "Bulle", UiRuntime.FondLeger, 14);
        b.rt.anchorMin = b.rt.anchorMax = new Vector2(0.5f, 0.5f);
        b.rt.pivot = new Vector2(0.5f, 0f);
        b.rt.GetComponent<Image>().raycastTarget = true;
        b.trait = b.rt.gameObject.AddComponent<Outline>();
        b.trait.effectDistance = new Vector2(2f, -2f);
        // La pointe de la bulle : un petit carré de papier posé sur la pointe.
        RectTransform pointe = UiRuntime.CreerPanneau(b.rt, "Pointe", UiRuntime.FondLeger, 0);
        UiRuntime.Placer(pointe, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(14, 14));
        pointe.localRotation = Quaternion.Euler(0, 0, 45f);
        b.pointe = pointe.GetComponent<Image>();
        b.pointe.raycastTarget = false;
        b.icone = UiRuntime.CreerIcone(b.rt, "Icone", null, UiRuntime.Clair);
        UiRuntime.Placer(b.icone.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(28, 28));
        b.icone.raycastTarget = false;
        b.texte = UiRuntime.CreerTexte(b.rt, "Texte", "", 21, TextAnchor.MiddleLeft, UiRuntime.Clair);
        b.texte.font = UiRuntime.PoliceManuscrite;
        b.texte.horizontalOverflow = HorizontalWrapMode.Overflow;
        b.texte.raycastTarget = false;
        UiRuntime.Placer(b.texte.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(48, 0), new Vector2(200, 34));
        b.bouton = b.rt.gameObject.AddComponent<Button>();
        UiRuntime.Teinter(b.bouton, UiRuntime.FondLeger);
        b.aide = Infobulle.Ajouter(b.bouton, "");
        Bulle moi = b;
        b.bouton.onClick.AddListener(() => { if (moi.sujet != null && moi.sujet.clic != null) moi.sujet.clic(); });
        bulles.Add(b);
        return b;
    }

    /// <summary>Position, dans la couche, d'un point du monde ; faux s'il est derrière la caméra.</summary>
    bool Projeter(Vector3 monde, out Vector2 local)
    {
        local = Vector2.zero;
        Camera camera = Camera.main;
        if (camera == null) return false;
        Vector3 ecran = camera.WorldToScreenPoint(monde);
        bool devant = ecran.z > 0f;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(couche, ecran, null, out local);
        if (!devant) local = -local * 4f;
        return devant;
    }

    static Vector3 AuDessusDe(Amenagement a)
    {
        return Placement.CentreEmprise(a, Placement.TailleCase * (1.6f + a.Taille * 0.55f));
    }

    void LateUpdate()
    {
        long chrono = Mesures.Debut();
        ActualiserLesBulles();
        Mesures.Fin("bulles", chrono);
    }

    void ActualiserLesBulles()
    {
        if (gm == null || couche == null) return;
        if (Time.unscaledTime >= prochainCalcul)
        {
            prochainCalcul = Time.unscaledTime + 0.5f;
            Recenser();
        }
        bool cachees = hud != null && hud.FinAffichee;
        Rect cadre = couche.rect;
        int montrees = 0;
        for (int i = 0; i < Mathf.Max(sujets.Count, bulles.Count); i++)
        {
            Bulle b = i < bulles.Count ? bulles[i] : Creer();
            Sujet s = i < sujets.Count ? sujets[i] : null;
            b.sujet = s;
            if (s == null || cachees) { b.rt.gameObject.SetActive(false); continue; }

            Vector2 p;
            bool devant = Projeter(AuDessusDe(s.cible), out p);
            // Marges : le bandeau du haut, la barre du bas, les colonnes de côté.
            float gauche = cadre.xMin + 90f, droite = cadre.xMax - 90f, bas = cadre.yMin + 150f, haut = cadre.yMax - 200f;
            bool dedans = devant && p.x >= gauche && p.x <= droite && p.y >= bas && p.y <= haut;
            if (!dedans && !s.tientAuBord) { b.rt.gameObject.SetActive(false); continue; }
            if (!dedans)
            {
                // Retenue au bord, à l'écart des colonnes d'alertes et de plaintes.
                p.x = Mathf.Clamp(p.x, cadre.xMin + 560f, cadre.xMax - 460f);
                p.y = Mathf.Clamp(p.y, bas + 110f, haut - 40f);
            }
            RectTransform parent = dedans || coucheDevant == null ? couche : coucheDevant;
            if (b.rt.parent != parent) b.rt.SetParent(parent, false);

            b.rt.gameObject.SetActive(true);
            montrees++;
            b.icone.sprite = BanqueInterface.Sprite(s.icone);
            b.icone.color = s.couleur;
            b.icone.enabled = b.icone.sprite != null;
            b.texte.text = s.texte;
            b.texte.color = s.couleur;
            b.aide.texte = s.aide;
            b.pointe.enabled = dedans;
            b.trait.effectColor = new Color(s.couleur.r, s.couleur.g, s.couleur.b, 0.85f);
            float largeur = 64f + b.texte.preferredWidth;
            b.rt.sizeDelta = new Vector2(largeur, 46f);
            // Une demande qui presse bat doucement, pour attirer l'œil.
            float battement = s.tientAuBord ? 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f) : 1f;
            b.rt.localScale = new Vector3(battement, battement, 1f);
            b.rt.anchoredPosition = p + new Vector2(0f, 8f);
        }
        Montrees = montrees;
        AnimerLesHumeurs(cachees);
    }

    /// <summary>
    /// Un bâtiment vient d'être posé : les logements qu'il valorise sourient, ceux qu'il gêne grimacent, quelques
    /// secondes. Un logement réagit à ce qui l'entoure déjà.
    /// </summary>
    public void Reagir(Amenagement pose)
    {
        Ville v = gm != null ? gm.ville : null;
        if (v == null || pose == null || pose is Route) return;
        if (pose is Logement)
        {
            float agrement = v.AgrementEn(pose.PosX, pose.PosY, pose.Taille, pose);
            if (Mathf.Abs(agrement) >= 5f) Humer(pose, agrement > 0f);
            return;
        }
        if (Ville.RayonDeNuisance(pose) <= 0 && Ville.RayonDAgrement(pose) <= 0) return;
        int n = 0;
        foreach (Amenagement b in v.Amenagements)
        {
            if (!(b is Logement)) continue;
            float effet = Ville.EffetSurVoisin(pose, b.PosX, b.PosY, b.Taille);
            if (Mathf.Abs(effet) < 1f) continue;
            Humer(b, effet > 0f);
            if (++n >= 40) break;
        }
    }

    void Humer(Amenagement logement, bool content)
    {
        Humeur h = new Humeur();
        RectTransform fond = UiRuntime.CreerVide(couche, "Humeur");
        fond.anchorMin = fond.anchorMax = new Vector2(0.5f, 0.5f);
        fond.sizeDelta = new Vector2(46, 46);
        Image rond = UiRuntime.CreerIcone(fond, "Rond", UiRuntime.Cercle, UiRuntime.FondLeger);
        UiRuntime.Etirer(rond.rectTransform, 0, 0);
        rond.raycastTarget = false;
        h.image = UiRuntime.CreerIcone(fond, "Visage", BanqueInterface.Sprite(content ? "SmileyHappy" : "SmileyUnhappy"), content ? UiRuntime.Vert : UiRuntime.Rouge);
        UiRuntime.Etirer(h.image.rectTransform, 5, 5);
        h.image.raycastTarget = false;
        h.rt = fond;
        h.monde = AuDessusDe(logement);
        h.naissance = Time.unscaledTime;
        humeurs.Add(h);
    }

    void AnimerLesHumeurs(bool cachees)
    {
        for (int i = humeurs.Count - 1; i >= 0; i--)
        {
            Humeur h = humeurs[i];
            float age = (Time.unscaledTime - h.naissance) / DureeHumeur;
            if (age >= 1f || cachees)
            {
                Destroy(h.rt.gameObject);
                humeurs.RemoveAt(i);
                continue;
            }
            Vector2 p;
            bool devant = Projeter(h.monde, out p);
            h.rt.gameObject.SetActive(devant);
            if (!devant) continue;
            // Il apparaît d'un coup, monte un peu, puis s'efface.
            float apparition = Mathf.Clamp01(age * 8f);
            float alpha = age < 0.65f ? 1f : 1f - (age - 0.65f) / 0.35f;
            h.rt.anchoredPosition = p + new Vector2(0f, 40f * age);
            h.rt.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, apparition);
            foreach (Image image in h.rt.GetComponentsInChildren<Image>())
            {
                Color c = image.color;
                c.a = alpha;
                image.color = c;
            }
        }
    }

    public int HumeursEnCours { get { return humeurs.Count; } }
}
