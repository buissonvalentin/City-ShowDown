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
    // ----- Thème : panneaux bleu nuit translucides, accent violet (la couleur d'origine du jeu) -----
    public static readonly Color Fond = new Color(0.09f, 0.10f, 0.15f, 0.93f);
    public static readonly Color FondLeger = new Color(0.17f, 0.19f, 0.27f, 0.96f);
    public static readonly Color FondSurvol = new Color(0.24f, 0.26f, 0.37f, 1f);
    public static readonly Color Accent = new Color(0.56f, 0.42f, 0.80f, 1f);
    public static readonly Color AccentClair = new Color(0.72f, 0.60f, 0.93f, 1f);
    public static readonly Color Clair = new Color(0.97f, 0.97f, 0.99f, 1f);
    public static readonly Color Gris = new Color(0.68f, 0.71f, 0.80f, 1f);
    public static readonly Color Vert = new Color(0.42f, 0.86f, 0.52f, 1f);
    public static readonly Color Rouge = new Color(0.96f, 0.42f, 0.42f, 1f);
    public static readonly Color Orange = new Color(1f, 0.67f, 0.28f, 1f);
    public static readonly Color Or = new Color(1f, 0.83f, 0.30f, 1f);
    public static readonly Color Bleu = new Color(0.40f, 0.72f, 1f, 1f);

    // Anciens noms, encore utilisés par quelques fenêtres.
    public static readonly Color FondSombre = Fond;
    public static readonly Color FondBouton = Accent;

    static Font police;
    static readonly Dictionary<int, Sprite> arrondis = new Dictionary<int, Sprite>();
    static Sprite cercle;

    public static Font Police
    {
        get
        {
            if (police == null)
            {
                BanqueInterface banque = BanqueInterface.Instance;
                if (banque != null && banque.police != null) police = banque.police;
                else police = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return police;
        }
    }

    public static string Hex(Color c)
    {
        return "#" + ColorUtility.ToHtmlStringRGB(c);
    }

    /// <summary>Rectangle blanc aux coins arrondis, étirable sans déformer les coins.</summary>
    public static Sprite Arrondi(int rayon)
    {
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
                    pixels[y * taille + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(taille / 2f - d));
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
        c.highlightedColor = Color.Lerp(couleur, Color.white, 0.22f);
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

    /// <summary>Applique la police du jeu à tous les textes d'une interface dessinée dans la scène.</summary>
    public static void AppliquerPolice(Transform racine)
    {
        if (racine == null) return;
        foreach (Text t in racine.GetComponentsInChildren<Text>(true)) t.font = Police;
    }
}

/// <summary>Texte d'aide affiché quand la souris s'arrête sur un élément de l'interface.</summary>
public class Infobulle : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string texte;
    /// <summary>Si renseignée, calcule le texte au moment de l'affichage (valeurs à jour).</summary>
    public System.Func<string> source;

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
