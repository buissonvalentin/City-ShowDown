using ProjectRoquesAndBuiBui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Case à cocher d'une loi : l'adopte ou l'annule, si la ville peut payer.</summary>
public class CheckBoxLoi : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Sprite uncheckedSprite;
    public Sprite checkedSprite;

    GameManager gameManager;
    Image caseACocher;
    string nomLoi;

    void Start () {
        gameManager = FindObjectOfType<GameManager>();
        caseACocher = transform.Find("CheckboxImage").GetComponent<Image>();
        nomLoi = transform.Find("Title").GetComponent<Text>().text;

        caseACocher.GetComponent<Button>().onClick.AddListener(() =>
        {
            Ville v = gameManager.ville;
            Legislation loi = v.TrouverLoi(nomLoi);
            if (loi == null) return;

            if (loi.Active)
            {
                if (!v.DesactiverLegislation(nomLoi))
                    gameManager.Notifier("Pas assez d'argent pour annuler « " + nomLoi + " » (" + Texte.Nombre(loi.PrixAnnulation) + ").");
            }
            else
            {
                if (!v.ActiverLegislation(nomLoi))
                    gameManager.Notifier("Pas assez d'argent pour adopter « " + nomLoi + " » (" + Texte.Nombre(loi.PrixLoi) + ").");
            }
        });
    }

    void Update () {
        // L'image suit l'état réel de la loi (utile après le chargement d'une partie).
        if (gameManager == null || gameManager.ville == null) return;
        Legislation loi = gameManager.ville.TrouverLoi(nomLoi);
        if (loi != null) caseACocher.sprite = loi.Active ? checkedSprite : uncheckedSprite;
    }

    void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
    {
        transform.Find("CheckboxImage").GetComponent<RectTransform>().localScale = new Vector3(1.1f, 1.1f, 0);
    }

    void IPointerExitHandler.OnPointerExit(PointerEventData eventData)
    {
        transform.Find("CheckboxImage").GetComponent<RectTransform>().localScale = new Vector3(1f, 1f, 0);
    }
}
