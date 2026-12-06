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

        /// <summary>
        /// Mois que le bâtiment peut encore tenir sans voir passer de camion (commerces, usines, fermes) : la
        /// marchandise qui reste en rayon, ou la place qui reste à l'entrepôt. À zéro, il est à l'arrêt.
        /// </summary>
        public float Autonomie = Equilibrage.AutonomieALaPose;
        /// <summary>Part du personnel arrivée à l'heure ce matin, entre 0 et 1 : la circulation la fixe chaque jour.</summary>
        public float Ponctualite = 1f;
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

        /// <summary>Profondeur à laquelle on disparaît en entrant quand rien d'autre n'est précisé (en unités, 10 par case).</summary>
        public const float ProfondeurDePorteParDefaut = 2.2f;
        float[] portesLaterales = new float[0], portesProfondeurs = new float[0];
        float[] fondsLateraux = new float[0], fondsProfondeurs = new float[0];

        /// <summary>
        /// Quand la porte n'est pas dans l'axe de l'allée (une fontaine, une haie à contourner) : après être entré
        /// tout droit jusqu'à la profondeur de <see cref="PlacerLaPorte"/>, on rejoint ce second point, où est la porte.
        /// </summary>
        public void PlacerLeFond(int entree, float lateral, float profondeur)
        {
            if (fondsLateraux.Length <= entree)
            {
                int avant = fondsLateraux.Length;
                Array.Resize(ref fondsLateraux, entree + 1);
                Array.Resize(ref fondsProfondeurs, entree + 1);
                for (int i = avant; i <= entree; i++) fondsProfondeurs[i] = -1f;
            }
            fondsLateraux[entree] = lateral;
            fondsProfondeurs[entree] = profondeur;
        }

        /// <summary>Vrai si l'entrée a un second point (la porte, au bout d'une allée qui tourne) ; il est alors rendu.</summary>
        public bool FondDeLaPorte(int entree, out float lateral, out float profondeur)
        {
            lateral = 0f; profondeur = 0f;
            if (entree < 0 || entree >= fondsLateraux.Length || fondsProfondeurs[entree] < 0f) return false;
            lateral = fondsLateraux[entree];
            profondeur = fondsProfondeurs[entree];
            return true;
        }

        /// <summary>
        /// Pour un lieu de plein air : rectangle où l'on peut aller et venir sans traverser un hangar, un bassin ou
        /// un étal, donné comme les portes (décalage le long de la façade de la première entrée, profondeur).
        /// Vide (ZoneMax inférieur à ZoneMin) : toute l'emprise convient.
        /// </summary>
        public float ZoneLateralMin, ZoneLateralMax = -1f, ZoneProfondeurMin, ZoneProfondeurMax = -1f;

        public bool AUneZone { get { return ZoneLateralMax >= ZoneLateralMin && ZoneProfondeurMax >= ZoneProfondeurMin; } }

        /// <summary>
        /// Point du monde (x, z) situé à un décalage et une profondeur donnés par rapport à une entrée,
        /// ramené à l'intérieur de l'emprise.
        /// </summary>
        public void PointRelatif(int entree, float lateral, float profondeur, out float x, out float z)
        {
            float px, pz, ax, az;
            PointDeLaPorte(entree, out px, out pz, out ax, out az);
            // La droite de qui entre : (az, -ax) tournée d'un quart de tour, soit Cross(haut, axe).
            float dx = az, dz = -ax;
            float ecart = lateral - LateralDeLaPorte(entree);
            x = px + dx * ecart + ax * profondeur;
            z = pz + dz * ecart + az * profondeur;
            x = Math.Max(posX * 10f + 0.4f, Math.Min((posX + taille) * 10f - 0.4f, x));
            z = Math.Max(posY * 10f + 0.4f, Math.Min((posY + taille) * 10f - 0.4f, z));
        }

        /// <summary>
        /// Place la porte d'une entrée sur sa façade : « lateral » est son décalage par rapport au milieu de la façade,
        /// vers la droite quand on regarde le bâtiment depuis la rue ; « profondeur » est la distance à parcourir depuis
        /// le bord de la parcelle pour atteindre la porte (en unités, 10 par case). Relevé sur les modèles 3D.
        /// </summary>
        public void PlacerLaPorte(int entree, float lateral, float profondeur)
        {
            if (portesLaterales.Length <= entree)
            {
                Array.Resize(ref portesLaterales, entree + 1);
                int avant = portesProfondeurs.Length;
                Array.Resize(ref portesProfondeurs, entree + 1);
                for (int i = avant; i <= entree; i++) portesProfondeurs[i] = ProfondeurDePorteParDefaut;
            }
            portesLaterales[entree] = lateral;
            portesProfondeurs[entree] = profondeur;
        }

        public float LateralDeLaPorte(int entree)
        {
            return entree >= 0 && entree < portesLaterales.Length ? portesLaterales[entree] : 0f;
        }

        public float ProfondeurDeLaPorte(int entree)
        {
            return entree >= 0 && entree < portesProfondeurs.Length ? portesProfondeurs[entree] : ProfondeurDePorteParDefaut;
        }

        /// <summary>Position de la porte le long de sa façade, de 0 à la largeur du bâtiment, dans le sens des x ou des y croissants.</summary>
        float AbscisseDeLaPorte(int entree)
        {
            Cote cote = CoteSurLaCarte(entrees[entree]);
            // La droite de qui regarde le bâtiment depuis la rue : vers les x croissants au sud, les y croissants à l'est.
            float sens = cote == Cote.Sud || cote == Cote.Est ? 1f : -1f;
            float u = taille * 5f + sens * LateralDeLaPorte(entree);
            return Math.Max(0.6f, Math.Min(taille * 10f - 0.6f, u));
        }

        /// <summary>
        /// Point de la porte sur le bord de la parcelle (px, pz, en unités du monde) et direction pour entrer (ax, az).
        /// </summary>
        public void PointDeLaPorte(int entree, out float px, out float pz, out float ax, out float az)
        {
            float u = AbscisseDeLaPorte(entree);
            ax = 0f; az = 0f;
            switch (CoteSurLaCarte(entrees[entree]))
            {
                case Cote.Sud: px = posX * 10f + u; pz = posY * 10f; az = 1f; break;
                case Cote.Nord: px = posX * 10f + u; pz = (posY + taille) * 10f; az = -1f; break;
                case Cote.Ouest: px = posX * 10f; pz = posY * 10f + u; ax = 1f; break;
                default: px = (posX + taille) * 10f; pz = posY * 10f + u; ax = -1f; break;
            }
        }

        /// <summary>
        /// Cases de la carte situées juste devant une entrée : la case qui fait face à la porte, plus sa voisine quand
        /// la porte est à moins d'une unité et demie de leur limite (au milieu d'une façade de largeur paire, par exemple).
        /// Chaque case est donnée par (x, y).
        /// </summary>
        public List<int[]> CasesDevant(Cote entree)
        {
            int index = Math.Max(0, Array.IndexOf(entrees, entree));
            float u = AbscisseDeLaPorte(index);
            int k = Math.Max(0, Math.Min(taille - 1, (int)Math.Floor(u / 10f)));
            List<int> decalages = new List<int>();
            if (k > 0 && u - k * 10f < 1.5f) decalages.Add(k - 1);
            decalages.Add(k);
            if (k < taille - 1 && (k + 1) * 10f - u < 1.5f) decalages.Add(k + 1);

            List<int[]> cases = new List<int[]>();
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

        /// <summary>Entrée (son rang) dont la case donnée est une case de porte ; -1 si aucune.</summary>
        public int EntreeDevant(int x, int y)
        {
            for (int i = 0; i < entrees.Length; i++)
                foreach (int[] c in CasesDevant(entrees[i]))
                    if (c[0] == x && c[1] == y) return i;
            return -1;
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


        /// <summary>
        /// Le nom montré au joueur. <see cref="Nom"/> reste la clé du catalogue, des modèles 3D et des sauvegardes :
        /// on ne la retouche pas, même pour une faute d'orthographe.
        /// </summary>
        public string NomAffiche { get { return Catalogue.NomAffiche(nom); } }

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
