using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using UnityEngine;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Côté d'un bâtiment. Sud est vers les y décroissants (l'avant du modèle 3D quand il n'est pas tourné) ;
    /// l'ordre est celui d'un quart de tour : un bâtiment tourné de 90° a son côté sud à l'ouest.
    /// </summary>
    public enum Cote { Sud = 0, Ouest = 1, Nord = 2, Est = 3 }

    public class Amenagement
    {
        static readonly Cote[] entreeParDefaut = { Cote.Sud };
        Cote[] entrees = entreeParDefaut;

        /// <summary>
        /// Côtés du modèle (non tourné) où se trouvent ses entrées. Fixé par le catalogue ; un bâtiment ne
        /// fonctionne que si chacune de ses entrées donne sur une route reliée à la sortie de la ville.
        /// </summary>
        public Cote[] Entrees
        {
            get { return entrees; }
            set { entrees = value ?? entreeParDefaut; }
        }

        /// <summary>Nombre de quarts de tour de la rotation actuelle (0 à 3).</summary>
        public int QuartsDeTour
        {
            get { return (((int)Math.Round(rotation.y / 90f)) % 4 + 4) % 4; }
        }

        /// <summary>Côté de la carte où se trouve une entrée, compte tenu de la rotation.</summary>
        public Cote CoteSurLaCarte(Cote entree)
        {
            return (Cote)(((int)entree + QuartsDeTour) % 4);
        }

        /// <summary>
        /// Cases de la carte situées juste devant une entrée : la case du milieu de la façade,
        /// ou les deux cases du milieu quand la façade a une largeur paire. Chaque case est donnée par (x, y).
        /// </summary>
        public List<int[]> CasesDevant(Cote entree)
        {
            List<int[]> cases = new List<int[]>();
            int milieu = taille / 2;
            int[] decalages = taille % 2 == 1 ? new[] { milieu } : new[] { milieu - 1, milieu };
            foreach (int d in decalages)
            {
                switch (CoteSurLaCarte(entree))
                {
                    case Cote.Sud: cases.Add(new[] { posX + d, posY - 1 }); break;
                    case Cote.Nord: cases.Add(new[] { posX + d, posY + taille }); break;
                    case Cote.Ouest: cases.Add(new[] { posX - 1, posY + d }); break;
                    default: cases.Add(new[] { posX + taille, posY + d }); break;
                }
            }
            return cases;
        }

        string type;
        string nom;
        int idAmenagement;
        int prix;
        int taille;
        Vector3 rotation;
        bool estConnecte; // true si le batiment est relié à la sortie de la ville par une route

        private static int globalIdAmenagement = 0;
        int posX;
        int posY;
        int niveau;

        public Amenagement(string nom, int prix, int taille, int niveau)
        {
            type = GetType().Name;
            this.nom = nom;
            this.idAmenagement = globalIdAmenagement;
            this.prix = prix;
            this.taille = taille;
            this.niveau = niveau;
            estConnecte = false;
            globalIdAmenagement += 1;
        }

        public Amenagement()
        {
        }

        /// <summary>
        /// Pollution émise par l'aménagement (négative s'il en absorbe, comme un parc ou une forêt).
        /// Fixée par le catalogue.
        /// </summary>
        public int Pollution { get; set; }

        /// <summary>Population que la ville doit avoir atteinte pour pouvoir le construire (0 : disponible d'emblée). Fixée par le catalogue.</summary>
        public int PopulationRequise { get; set; }

        public override string ToString()
        {
            return "";
        }

        public virtual string AffichageAchat()
        {
            return "";
        }


        public string Nom
        {
            get
            {
                return nom;
            }

            set
            {
                nom = value;
            }
        }

        public int IdAmenagement
        {
            get
            {
                return idAmenagement;
            }

            set
            {
                idAmenagement = value;
            }
        }

        public int Prix
        {
            get
            {
                return prix;
            }

            set
            {
                prix = value;
            }
        }

        public int Taille
        {
            get
            {
                return taille;
            }

            set
            {
                taille = value;
            }
        }

        public int PosX
        {
            get
            {
                return posX;
            }

            set
            {
                posX = value;
            }
        }

        public int PosY
        {
            get
            {
                return posY;
            }

            set
            {
                posY = value;
            }
        }

        public int Niveau
        {
            get
            {
                return niveau;
            }

            set
            {
                niveau = value;
            }
        }

        public bool EstConnecte
        {
            get
            {
                return estConnecte;
            }

            set
            {
                estConnecte = value;
            }
        }

        public Vector3 Rotation
        {
            get { return rotation; }
            set { rotation = value; }
        }

        public string Type
        {
            get { return type; }
            set { type = value; }
        }
    }
}
