using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;

public class ImpotOuvriereBouton : MonoBehaviour {

    public float value;
    Ville v { get { return GameManager.VilleActive; } }

    // Use this for initialization
    void Start () {
        { }
        GetComponent<Button>().onClick.AddListener(() =>
        {
            v.CoefImpotOuvriere += value;
        });
    }
	
	// Update is called once per frame
	void Update () {
		
	}
}
