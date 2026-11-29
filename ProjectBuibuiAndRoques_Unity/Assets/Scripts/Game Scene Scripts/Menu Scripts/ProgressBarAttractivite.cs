using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;

public class ProgressBarAttractivite : MonoBehaviour {

    Ville v { get { return GameManager.VilleActive; } }

	// Use this for initialization
	void Start () {
        
    }
	
	// Update is called once per frame
	void Update () {
        if(v != null)
        {
            transform.Find("ProgressBar").GetComponent<Image>().fillAmount = (float)(v.Attractivite / 100);
            transform.Find("Text").GetComponent<Text>().text = ProjectRoquesAndBuiBui.Texte.Pourcent(v.Attractivite);
        }
        else
        {
            { }
        }
    }
}
