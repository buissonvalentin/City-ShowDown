using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;

public class InfoOverPopUpPopulation : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Transform popUp;
    Ville ville { get { return GameManager.VilleActive; } }
    // Use this for initialization
    void Start () {
        { }
	}
	
	// Update is called once per frame
	void Update () {
		
	}

    public void OnPointerEnter(PointerEventData eventData)
    {
        popUp.gameObject.SetActive(true);
        (popUp.transform as RectTransform).position  = new Vector2((popUp.transform as RectTransform).position.x, (transform as RectTransform).position.y);
        popUp.Find("Text").GetComponent<Text>().text = "Population Aisee : " + ville.PopulationAisee;
        popUp.Find("Text1").GetComponent<Text>().text = "Population Moyenne : " + ville.PopulationMoyenne;
        popUp.Find("Text2").GetComponent<Text>().text = "Population Ouvriere : " + ville.PopulationOuvriere;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        popUp.gameObject.SetActive(false);
    }
}
