using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Petite boîte à outils pour construire de l'interface par le code (défis, choix du mode, record),
/// sans avoir à modifier la scène à la main.
/// </summary>
public static class UiRuntime
{
    // Mêmes teintes que l'interface d'origine : panneaux gris sombre, boutons violets.
    public static readonly Color FondSombre = new Color(0.20f, 0.20f, 0.20f, 0.93f);
    public static readonly Color FondBouton = new Color(0.49f, 0.38f, 0.64f, 1f);
    public static readonly Color Clair = new Color(0.96f, 0.96f, 0.96f, 1f);
    public static readonly Color Vert = new Color(0.45f, 0.86f, 0.45f, 1f);
    public static readonly Color Gris = new Color(0.72f, 0.74f, 0.78f, 1f);
    public static readonly Color Or = new Color(1f, 0.82f, 0.25f, 1f);

    static Font police;

    public static Font Police
    {
        get
        {
            if (police == null) police = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return police;
        }
    }

    /// <summary>Canvas plein écran calé sur la même résolution de référence que l'interface du jeu.</summary>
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
        scaler.matchWidthOrHeight = 0f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform CreerPanneau(Transform parent, string nom, Color couleur)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = couleur;
        return go.GetComponent<RectTransform>();
    }

    public static Text CreerTexte(Transform parent, string nom, string contenu, int taille, TextAnchor alignement, Color couleur)
    {
        GameObject go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text texte = go.AddComponent<Text>();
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

    public static Button CreerBouton(Transform parent, string nom, string libelle, int taille, UnityAction action)
    {
        RectTransform rt = CreerPanneau(parent, nom, FondBouton);
        Button bouton = rt.gameObject.AddComponent<Button>();
        if (action != null) bouton.onClick.AddListener(action);
        Text texte = CreerTexte(rt, "Text", libelle, taille, TextAnchor.MiddleCenter, Clair);
        Etirer(texte.rectTransform, 8, 4);
        return bouton;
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
}
