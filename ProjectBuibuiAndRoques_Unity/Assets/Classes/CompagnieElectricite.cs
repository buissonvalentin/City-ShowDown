using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ProjectRoquesAndBuiBui
{
    class CompagnieElectricite : Entreprise
    {
        private int energieProduite;
        private int energieRestante;
        int productionMin;
        int productionMax;

        public int EnergieProduite
        {
            get
            {
                return energieProduite;
            }

            set
            {
                energieProduite = value;
            }
        }

        public int EnergieRestante
        {
            get
            {
                return energieRestante;
            }

            set
            {
                energieRestante = value;
            }
        }

        public int ProductionMin
        {
            get
            {
                return productionMin;
            }

            set
            {
                productionMin = value;
            }
        }

        public int ProductionMax
        {
            get
            {
                return productionMax;
            }

            set
            {
                productionMax = value;
            }
        }

        public CompagnieElectricite(int productionMax, int NbrEmployeMaxAise, int NbrEmployeMaxMoyenne, int NbrEmployeMaxOuvriere, int coutMensuel, string nom, int prix, int taille, int niveau) : base(0.4f, 1.1f, NbrEmployeMaxAise, NbrEmployeMaxMoyenne, NbrEmployeMaxOuvriere, coutMensuel, nom, prix, taille, niveau)
        {
            this.energieProduite = productionMax / 2;
            productionMin = 0;
            this.productionMax = productionMax;
        }


        public override string ToString()
        {
            return base.ToString();
        }
        public override string AffichageAchat()
        {
            return base.AffichageAchat() + "\nEnergie max produite : " + productionMax;
        }

        public int EnergieUtilisee(int energieNecessaire)
        {
            int energieRenvoyee = energieNecessaire - energieProduite;
            if (energieRenvoyee < 0)
            {
                energieRestante = -energieRenvoyee;
                energieRenvoyee = 0;
            }
            else
            {
                energieRestante = 0;
            }
            return energieRenvoyee;
        }

        public void ModifierParametre()
        {
            // Réglage fait depuis l'interface Unity (curseurs de la fenêtre d'information).
        }

    }
}
