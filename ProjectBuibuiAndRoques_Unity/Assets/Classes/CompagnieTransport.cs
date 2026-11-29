using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ProjectRoquesAndBuiBui
{
    class CompagnieTransport : Secondaire, IParametrable
    {
        int nombreTransport;
        int capaciteTransport;
        float prixTransport;
        int frequentation;

        public int NombreTransport
        {
            get
            {
                return nombreTransport;
            }

            set
            {
                nombreTransport = value;
            }
        }

        public int CapaciteTransport
        {
            get
            {
                return capaciteTransport;
            }

            set
            {
                capaciteTransport = value;
            }
        }

        public float PrixTransport
        {
            get
            {
                return prixTransport;
            }

            set
            {
                prixTransport = value;
            }
        }

        public int Frequentation
        {
            get
            {
                return frequentation;
            }

            set
            {
                frequentation = value;
            }
        }

        public CompagnieTransport( int coutMensuel, string nom, int prix, int taille, int niveau) : base(0.4f, 1.1f, coutMensuel, nom, prix, taille, niveau)
        {
            this.nombreTransport = 10;
            this.capaciteTransport = 20;
            this.prixTransport = 2;
            this.frequentation = 0;
        }



        public override string ToString()
        {
            return base.ToString()+"\nNombre de Transport : "+nombreTransport+"\nCapacité des transports : "+capaciteTransport+"\nPrix du ticket : "+prixTransport+"\nFréquentation : "+frequentation;
        }

        public void ModifierParametre()
        {
            // Réglage fait depuis l'interface Unity (curseurs de la fenêtre d'information).
        }

    }
}
