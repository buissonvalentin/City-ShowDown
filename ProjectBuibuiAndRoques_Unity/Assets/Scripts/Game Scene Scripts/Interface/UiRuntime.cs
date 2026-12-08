using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Boîte à outils pour construire l'interface par le code : thème (couleurs, police, coins arrondis)
/// et fabriques de panneaux, textes, boutons, icônes, listes défilantes.
/// </summary>
public static class UiRuntime
{
    // ----- Thème « carnet de croquis » : pages de papier jauni, traits de crayon, encre et crayon rouge -----
    public static readonly Color Fond = new Color(0.93f, 0.89f, 0.78f, 1f);          // page de carnet
    public static readonly Color FondLeger = new Color(0.97f, 0.94f, 0.86f, 1f);     // papier plus clair (lignes, cartes)
    public static readonly Color FondSurvol = new Color(0.84f, 0.78f, 0.64f, 1f);    // papier kraft
    public static readonly Color Accent = new Color(0.86f, 0.80f, 0.66f, 1f);        // boutons : kraft, texte à l'encre
    public static readonly Color AccentClair = new Color(0.16f, 0.30f, 0.50f, 1f);   // encre bleue (sous-titres)
    public static readonly Color Clair = new Color(0.17f, 0.16f, 0.19f, 1f);         // encre : le texte courant
    public static readonly Color Gris = new Color(0.32f, 0.30f, 0.31f, 1f);          // graphite
    public static readonly Color Vert = new Color(0.11f, 0.35f, 0.16f, 1f);          // crayon vert
    public static readonly Color Rouge = new Color(0.74f, 0.19f, 0.15f, 1f);         // crayon rouge
    public static readonly Color Orange = new Color(0.62f, 0.32f, 0.04f, 1f);        // ocre
    public static readonly Color Or = new Color(0.45f, 0.27f, 0.02f, 1f);            // brun doré (argent, primes)
    public static readonly Color Bleu = new Color(0.16f, 0.30f, 0.50f, 1f);          // encre bleue
    /// <summary>Lavis rouge posé sur l'onglet ou le bouton sélectionné.</summary>
    public static readonly Color Selection = new Color(0.74f, 0.19f, 0.15f, 0.22f);

    // Anciens noms, encore utilisés par quelques fenêtres.
    public static readonly Color FondSombre = Fond;
    public static readonly Color FondBouton = Accent;

    static Font police, policeManuscrite;
    static readonly Dictionary<int, Sprite> arrondis = new Dictionary<int, Sprite>();
    static Sprite cercle, papier, hachures;

    /// <summary>
    /// Police du jeu : une machine à écrire, Special Elite (licence Apache 2.0), embarquée dans
    /// Assets/Resources/Polices. À défaut, une police à chasse fixe du système.
    /// </summary>
    public static Font Police
    {
        get
        {
            if (police == null)
            {
                police = Resources.Load<Font>("Polices/SpecialElite-Regular");
                if (police == null) police = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Consolas", "Lucida Console", "Courier" }, 18);
                if (police == null) police = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return police;
        }
    }

    /// <summary>
    /// Écriture manuscrite pour les annotations (alertes, messages, titres du tutoriel) : Kalam
    /// (licence OFL), embarquée elle aussi. À défaut, une police manuscrite du système.
    /// </summary>
    public static Font PoliceManuscrite
    {
        get
        {
            if (policeManuscrite == null)
            {
                policeManuscrite = Resources.Load<Font>("Polices/Kalam-Regular");
                if (policeManuscrite == null) policeManuscrite = Font.CreateDynamicFontFromOSFont(new[] { "Segoe Print", "Ink Free", "Bradley Hand ITC", "Comic Sans MS" }, 18);
                if (policeManuscrite == null) policeManuscrite = Police;
            }
            return policeManuscrite;
        }
    }

    static float Bruit(int x, int y)
    {
        // Petit hachage reproductible, entre 0 et 1.
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xffff) / 65535f;
    }

    /// <summary>
    /// Page de carnet étirable : papier blanc granuleux (teinté par la couleur de l'image), bord légèrement
    /// déchiré et double trait de crayon tremblé à l'intérieur.
    /// </summary>
    public static Sprite Papier
    {
        get
        {
            if (papier != null) return papier;
            const int taille = 96, bord = 22;
            Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[taille * taille];
            for (int y = 0; y < taille; y++)
                for (int x = 0; x < taille; x++)
                {
                    float versBord = Mathf.Min(Mathf.Min(x, y), Mathf.Min(taille - 1 - x, taille - 1 - y));
                    // Bord irrégulier, comme une page arrachée.
                    float dechirure = 1.2f + 1.6f * Bruit((x + y) / 3, (x - y + 200) / 3);
                    float alpha = Mathf.Clamp01((versBord - dechirure + 1.2f) / 1.2f);
                    float clarte = 0.94f + 0.06f * Bruit(x, y);
                    // Deux traits de crayon tremblés, à 6 et 9 pixels du bord.
                    for (int trait = 0; trait < 2; trait++)
                    {
                        float tremble = 0.7f * Mathf.Sin((x + y) * 0.21f + trait * 2.1f) + 0.5f * Mathf.Sin((x - y) * 0.13f + trait);
                        float ecart = Mathf.Abs(versBord - (6f + trait * 3f + tremble));
                        if (ecart < 1f) clarte *= 1f - (trait == 0 ? 0.62f : 0.34f) * (1f - ecart) * (0.6f + 0.4f * Bruit(x / 2, y / 2 + 77));
                    }
                    pixels[y * taille + x] = new Color(clarte, clarte, clarte, alpha);
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            papier = Sprite.Create(tex, new Rect(0, 0, taille, taille), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(bord, bord, bord, bord));
            return papier;
        }
    }

    /// <summary>Hachures de crayon en diagonale, à répéter (remplissage des jauges).</summary>
    public static Sprite Hachures
    {
        get
        {
            if (hachures != null) return hachures;
            const int taille = 12;
            Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            Color32[] pixels = new Color32[taille * taille];
            for (int y = 0; y < taille; y++)
                for (int x = 0; x < taille; x++)
                    pixels[y * taille + x] = new Color(1f, 1f, 1f, (x + y) % 6 < 3 ? 1f : 0.28f);
            tex.SetPixels32(pixels);
            tex.Apply();
            hachures = Sprite.Create(tex, new Rect(0, 0, taille, taille), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            return hachures;
        }
    }

    public static string Hex(Color c)
    {
        return "#" + ColorUtility.ToHtmlStringRGB(c);
    }

    /// <summary>Rectangle blanc aux coins arrondis, étirable sans déformer les coins.</summary>
    public static Sprite Arrondi(int rayon)
    {
        // Les panneaux et les boutons sont des pages de carnet ; les petits rayons restent de simples rectangles (jauges, filets).
        if (rayon >= 10) return Papier;
        Sprite s;
        if (arrondis.TryGetValue(rayon, out s) && s != null) return s;
        int taille = rayon * 2 + 4;
        Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[taille * taille];
        for (int y = 0; y < taille; y++)
            for (int x = 0; x < taille; x++)
            {
                // Distance au bord du rectangle arrondi, pour un contour adouci d'un pixel.
                float cx = Mathf.Clamp(x + 0.5f, rayon, taille - rayon);
                float cy = Mathf.Clamp(y + 0.5f, rayon, taille - rayon);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float alpha = Mathf.Clamp01(rayon - d + 0.5f);
                pixels[y * taille + x] = new Color(1f, 1f, 1f, alpha);
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, taille, taille), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(rayon + 1, rayon + 1, rayon + 1, rayon + 1));
        arrondis[rayon] = s;
        return s;
    }

    public static Sprite Cercle
    {
        get
        {
            if (cercle != null) return cercle;
            const int taille = 64;
            Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[taille * taille];
            for (int y = 0; y < taille; y++)
                for (int x = 0; x < taille; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(taille / 2f, taille / 2f));
                    // Pastille de papier cerclée d'un trait de crayon.
                    float trait = Mathf.Abs(d - (taille / 2f - 3.5f + 0.6f * Mathf.Sin(Mathf.Atan2(y - taille / 2f, x - taille / 2f) * 5f)));
                    float clarte = trait < 1.3f ? 1f - 0.6f * (1f - trait / 1.3f) : 1f;
                    pixels[y * taille + x] = new Color(clarte, clarte, clarte, Mathf.Clamp01(taille / 2f - d));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            cercle = Sprite.Create(tex, new Rect(0, 0, taille, taille), new Vector2(0.5f, 0.5f));
            return cercle;
        }
    }

    /// <summary>Canvas plein écran calé sur une résolution de référence de 1920 x 1080.</summary>
    public static Canvas CreerCanvas(Transform parent, string nom, int ordre)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ordre;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform CreerVide(Transform parent, string nom)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    public static RectTransform CreerPanneau(Transform parent, string nom, Color couleur)
    {
        return CreerPanneau(parent, nom, couleur, 14);
    }

    /// <summary>Panneau coloré ; rayon 0 pour des coins droits.</summary>
    public static RectTransform CreerPanneau(Transform parent, string nom, Color couleur, int rayon)
    {
        RectTransform rt = CreerVide(parent, nom);
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = couleur;
        if (rayon > 0)
        {
            image.sprite = Arrondi(rayon);
            image.type = Image.Type.Sliced;
        }
        return rt;
    }

    public static Text CreerTexte(Transform parent, string nom, string contenu, int taille, TextAnchor alignement, Color couleur)
    {
        RectTransform rt = CreerVide(parent, nom);
        Text texte = rt.gameObject.AddComponent<Text>();
        texte.font = Police;
        // Pas de gras : Special Elite a déjà un trait appuyé, le gras simulé l'empâte en petit corps.
        texte.fontStyle = FontStyle.Normal;
        texte.fontSize = taille;
        texte.alignment = alignement;
        texte.color = couleur;
        texte.text = contenu;
        texte.supportRichText = true;
        texte.raycastTarget = false;
        texte.horizontalOverflow = HorizontalWrapMode.Wrap;
        texte.verticalOverflow = VerticalWrapMode.Overflow;
        return texte;
    }

    /// <summary>Image d'icône ; masquée si le sprite manque.</summary>
    public static Image CreerIcone(Transform parent, string nom, Sprite sprite, Color couleur)
    {
        RectTransform rt = CreerVide(parent, nom);
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = couleur;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = sprite != null;
        rt.gameObject.AddComponent<EncreIcone>();
        return image;
    }

    public static Button CreerBouton(Transform parent, string nom, string libelle, int taille, UnityAction action)
    {
        return CreerBouton(parent, nom, libelle, taille, action, Accent);
    }

    public static Button CreerBouton(Transform parent, string nom, string libelle, int taille, UnityAction action, Color couleur)
    {
        RectTransform rt = CreerPanneau(parent, nom, Color.white, 12);
        Button bouton = rt.gameObject.AddComponent<Button>();
        Teinter(bouton, couleur);
        if (action != null) bouton.onClick.AddListener(action);
        Text texte = CreerTexte(rt, "Text", libelle, taille, TextAnchor.MiddleCenter, Clair);
        Etirer(texte.rectTransform, 8, 4);
        return bouton;
    }

    /// <summary>Bouton portant une icône.</summary>
    public static Button CreerBoutonIcone(Transform parent, string nom, Sprite icone, UnityAction action, Color couleur, float margeIcone)
    {
        RectTransform rt = CreerPanneau(parent, nom, Color.white, 12);
        Button bouton = rt.gameObject.AddComponent<Button>();
        Teinter(bouton, couleur);
        if (action != null) bouton.onClick.AddListener(action);
        Image image = CreerIcone(rt, "Icone", icone, Clair);
        Etirer(image.rectTransform, margeIcone, margeIcone);
        return bouton;
    }

    /// <summary>Couleurs d'un bouton : normale, éclaircie au survol, assombrie à l'appui, grisée s'il est inactif.</summary>
    public static void Teinter(Button bouton, Color couleur)
    {
        ColorBlock c = bouton.colors;
        c.normalColor = couleur;
        c.highlightedColor = new Color(couleur.r * 0.90f, couleur.g * 0.88f, couleur.b * 0.84f, Mathf.Max(couleur.a, 0.25f));
        c.pressedColor = Color.Lerp(couleur, Color.black, 0.25f);
        c.selectedColor = couleur;
        c.disabledColor = new Color(couleur.r * 0.5f, couleur.g * 0.5f, couleur.b * 0.5f, 0.6f);
        c.fadeDuration = 0.08f;
        bouton.colors = c;
        if (bouton.targetGraphic != null) bouton.targetGraphic.color = Color.white;
    }

    /// <summary>Place un élément par rapport à un point d'ancrage de son parent.</summary>
    public static void Placer(RectTransform rt, Vector2 ancre, Vector2 pivot, Vector2 position, Vector2 taille)
    {
        rt.anchorMin = ancre;
        rt.anchorMax = ancre;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = taille;
    }

    /// <summary>Fait occuper à un élément tout son parent, avec des marges.</summary>
    public static void Etirer(RectTransform rt, float margeHorizontale, float margeVerticale)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(margeHorizontale, margeVerticale);
        rt.offsetMax = new Vector2(-margeHorizontale, -margeVerticale);
    }

    /// <summary>
    /// Liste verticale défilante à la molette, occupant tout son parent (moins les marges).
    /// Renvoie le conteneur où ajouter les lignes ; sa hauteur suit son contenu.
    /// </summary>
    public static RectTransform CreerListe(Transform parent, float margeGauche, float margeHaut, float margeDroite, float margeBas, float espacement)
    {
        RectTransform zone = CreerVide(parent, "Liste");
        zone.anchorMin = Vector2.zero;
        zone.anchorMax = Vector2.one;
        zone.offsetMin = new Vector2(margeGauche, margeBas);
        zone.offsetMax = new Vector2(-margeDroite, -margeHaut);
        Image fond = zone.gameObject.AddComponent<Image>();
        fond.color = new Color(0, 0, 0, 0);
        zone.gameObject.AddComponent<RectMask2D>();

        RectTransform contenu = CreerVide(zone, "Contenu");
        contenu.anchorMin = new Vector2(0, 1);
        contenu.anchorMax = new Vector2(1, 1);
        contenu.pivot = new Vector2(0.5f, 1);
        contenu.anchoredPosition = Vector2.zero;
        contenu.sizeDelta = Vector2.zero;
        VerticalLayoutGroup pile = contenu.gameObject.AddComponent<VerticalLayoutGroup>();
        pile.spacing = espacement;
        pile.childControlWidth = true;
        pile.childControlHeight = true;
        pile.childForceExpandWidth = true;
        pile.childForceExpandHeight = false;
        ContentSizeFitter ajusteur = contenu.gameObject.AddComponent<ContentSizeFitter>();
        ajusteur.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect defilement = zone.gameObject.AddComponent<ScrollRect>();
        defilement.viewport = zone;
        defilement.content = contenu;
        defilement.horizontal = false;
        defilement.movementType = ScrollRect.MovementType.Clamped;
        defilement.scrollSensitivity = 40f;
        return contenu;
    }

    /// <summary>Donne à un élément d'une liste une hauteur fixe.</summary>
    public static LayoutElement Hauteur(Component c, float hauteur)
    {
        LayoutElement e = c.GetComponent<LayoutElement>();
        if (e == null) e = c.gameObject.AddComponent<LayoutElement>();
        e.minHeight = hauteur;
        e.preferredHeight = hauteur;
        return e;
    }

    /// <summary>
    /// Met au style du carnet une interface dessinée dans la scène (menu principal, pause, réglages) :
    /// police, encre, boutons et fenêtres en papier. Les curseurs et cases à cocher gardent leurs images.
    /// </summary>
    public static void AppliquerPolice(Transform racine)
    {
        if (racine == null) return;
        foreach (Text t in racine.GetComponentsInChildren<Text>(true))
        {
            t.font = Police;
            t.fontStyle = FontStyle.Normal;
            t.color = Clair;
            // Le titre du jeu, posé sur le dessin de fond : à la main.
            if (t.name == "Title" && t.transform.parent == racine) t.font = PoliceManuscrite;
        }
        foreach (Image image in racine.GetComponentsInChildren<Image>(true))
        {
            Button bouton = image.GetComponent<Button>();
            bool fenetre = image.name.StartsWith("Box") && image.color.a > 0.3f;
            bool grandBouton = bouton != null && image.rectTransform.rect.width >= 150f && image.GetComponentInChildren<Text>(true) != null;
            if (!fenetre && !grandBouton) continue;
            image.sprite = Papier;
            image.type = Image.Type.Sliced;
            if (grandBouton) Teinter(bouton, Accent);
            else image.color = Fond;
        }
    }
}

/// <summary>Texte d'aide affiché quand la souris s'arrête sur un élément de l'interface.</summary>
public class Infobulle : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string texte;
    /// <summary>Si renseignée, calcule le texte au moment de l'affichage (valeurs à jour).</summary>
    public System.Func<string> source;
    /// <summary>Sous le texte, des chiffres à pictogramme (fiche d'achat d'un bâtiment), puis une note d'une ligne.</summary>
    public System.Func<System.Collections.Generic.List<Fiche.Picto>> chiffres;
    public System.Func<string> pied;

    public static Infobulle Ajouter(Component cible, string texte)
    {
        Infobulle i = cible.gameObject.AddComponent<Infobulle>();
        i.texte = texte;
        Graphic g = cible.GetComponent<Graphic>();
        if (g != null) g.raycastTarget = true;
        return i;
    }

    public static Infobulle Ajouter(Component cible, System.Func<string> source)
    {
        Infobulle i = Ajouter(cible, "");
        i.source = source;
        return i;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (InterfaceJeu.Instance != null) InterfaceJeu.Instance.MontrerInfobulle(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (InterfaceJeu.Instance != null) InterfaceJeu.Instance.CacherInfobulle(this);
    }

    void OnDisable()
    {
        if (InterfaceJeu.Instance != null) InterfaceJeu.Instance.CacherInfobulle(this);
    }

    public string Contenu
    {
        get { return source != null ? source() : texte; }
    }
}
