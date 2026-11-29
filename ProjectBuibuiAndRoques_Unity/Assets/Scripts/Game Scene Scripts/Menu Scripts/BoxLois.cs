using ProjectRoquesAndBuiBui;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Remplit la fenêtre des lois : une ligne par loi, avec son prix et ses effets.
/// La fenêtre a été dessinée pour quelques lois ; la liste défile donc à la molette quand elle est plus longue.
/// </summary>
public class BoxLois : MonoBehaviour {

    public Transform loiModel;

	void Start () {
        Ville v = FindObjectOfType<GameManager>().ville;
        RectTransform conteneur = (RectTransform)transform.Find("Container");

        foreach(Legislation l in v.LoisExistantes)
        {
            Transform temp = Instantiate(loiModel, conteneur);
            temp.Find("Title").GetComponent<Text>().text = l.Nom;
            temp.Find("Description").GetComponent<Text>().text = l.Resume();
            temp.gameObject.SetActive(true);
        }

        RendreDefilable(conteneur);
	}

    /// <summary>
    /// Place la liste dans une zone de défilement qui occupe exactement l'emplacement
    /// où les lignes étaient affichées (sous le titre, jusqu'au bas de la fenêtre).
    /// </summary>
    void RendreDefilable(RectTransform conteneur)
    {
        HorizontalOrVerticalLayoutGroup miseEnPage = conteneur.GetComponent<HorizontalOrVerticalLayoutGroup>();
        if (miseEnPage == null) return;

        // La marge haute de la mise en page réservait la place du titre : elle devient le bord de la zone visible.
        int margeHaute = miseEnPage.padding.top;
        int margeBasse = miseEnPage.padding.bottom;

        GameObject zone = new GameObject("ZoneDefilement", typeof(RectTransform));
        RectTransform zoneRt = zone.GetComponent<RectTransform>();
        zoneRt.SetParent(conteneur.parent, false);
        zoneRt.SetSiblingIndex(conteneur.GetSiblingIndex());
        zoneRt.anchorMin = conteneur.anchorMin;
        zoneRt.anchorMax = conteneur.anchorMax;
        zoneRt.pivot = conteneur.pivot;
        zoneRt.offsetMin = conteneur.offsetMin + new Vector2(0, margeBasse);
        zoneRt.offsetMax = conteneur.offsetMax - new Vector2(0, margeHaute);

        // Une image invisible pour recevoir la molette, et un masque pour couper ce qui dépasse.
        Image fond = zone.AddComponent<Image>();
        fond.color = new Color(0, 0, 0, 0);
        zone.AddComponent<RectMask2D>();

        // L'image de fond du conteneur, s'il en a une, ne doit pas défiler avec les lignes.
        Image fondConteneur = conteneur.GetComponent<Image>();
        if (fondConteneur != null) fondConteneur.enabled = false;

        conteneur.SetParent(zoneRt, false);
        conteneur.anchorMin = new Vector2(0, 1);
        conteneur.anchorMax = new Vector2(1, 1);
        conteneur.pivot = new Vector2(0.5f, 1);
        conteneur.anchoredPosition = Vector2.zero;
        conteneur.sizeDelta = Vector2.zero;
        miseEnPage.padding.top = 0;
        miseEnPage.padding.bottom = 0;
        miseEnPage.childAlignment = TextAnchor.UpperCenter;

        ContentSizeFitter ajusteur = conteneur.GetComponent<ContentSizeFitter>();
        if (ajusteur == null) ajusteur = conteneur.gameObject.AddComponent<ContentSizeFitter>();
        ajusteur.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        ajusteur.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect defilement = zone.AddComponent<ScrollRect>();
        defilement.viewport = zoneRt;
        defilement.content = conteneur;
        defilement.horizontal = false;
        defilement.vertical = true;
        defilement.movementType = ScrollRect.MovementType.Clamped;
        defilement.scrollSensitivity = 45f;

        // Rappel discret, à droite du titre
        Text rappel = UiRuntime.CreerTexte(transform, "RappelMolette", "Molette pour voir toutes les lois", 20, TextAnchor.MiddleRight, UiRuntime.Gris);
        RectTransform rappelRt = rappel.rectTransform;
        rappelRt.anchorMin = new Vector2(conteneur.parent == zoneRt ? zoneRt.anchorMin.x : 0, zoneRt.anchorMax.y);
        rappelRt.anchorMax = new Vector2(zoneRt.anchorMax.x, zoneRt.anchorMax.y);
        rappelRt.pivot = new Vector2(1, 0);
        rappelRt.offsetMin = new Vector2(0, zoneRt.offsetMax.y + 4);
        rappelRt.offsetMax = new Vector2(-340, zoneRt.offsetMax.y + 34);
    }
}
