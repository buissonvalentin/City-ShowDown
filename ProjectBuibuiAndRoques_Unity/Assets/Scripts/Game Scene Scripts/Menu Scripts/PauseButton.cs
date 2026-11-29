using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;


public class PauseButton : MonoBehaviour {

    public Sprite spritePlay;
    public Sprite spritePause;
    bool jeuEnPause;
	// Use this for initialization
	void Start () {
        GetComponent<Button>().onClick.AddListener(() =>
        {
            GameManager gm = FindObjectOfType<GameManager>();
            if (gm.ville.JeuEnPause) gm.Play();
            else gm.Pause();
        });
	}

	void Update () {
        // L'icône reflète l'état réel (la fin de partie met aussi le jeu en pause).
        GameManager gm = FindObjectOfType<GameManager>();
        if (gm == null || gm.ville == null) return;
        jeuEnPause = gm.ville.JeuEnPause;
        GetComponent<Image>().sprite = jeuEnPause ? spritePlay : spritePause;
	}
}
