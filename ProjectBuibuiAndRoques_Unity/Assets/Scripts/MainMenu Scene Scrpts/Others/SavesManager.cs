using ProjectRoquesAndBuiBui;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;

namespace Assets.Scripts.Others
{
    /// <summary>
    /// Sauvegardes de partie et réglages du joueur, rangés dans le dossier de données de l'application
    /// (Application.persistentDataPath) pour fonctionner aussi dans le jeu compilé.
    /// </summary>
    public class SavesManager
    {
        const string listSaveFiles = "Saves.txt";
        const string settingFile = "Settings.txt";
        const string formatDate = "yyyy-MM-dd HH:mm:ss";

        static string DossierSaves
        {
            get { return Path.Combine(Application.persistentDataPath, "Saves"); }
        }

        static string CheminListe
        {
            get { return Path.Combine(DossierSaves, listSaveFiles); }
        }

        static string CheminSave(string cle)
        {
            return Path.Combine(DossierSaves, cle + ".json");
        }

        static string CheminSettings
        {
            get { return Path.Combine(Application.persistentDataPath, settingFile); }
        }

        static void Journal(string message)
        {
            LogBox journal = UnityEngine.Object.FindObjectOfType<LogBox>();
            if (journal != null) journal.WriteLog(message);
            else Debug.Log(message);
        }

        public static void SaveGame(Ville v)
        {
            string cle = GetKey();
            try
            {
                Directory.CreateDirectory(DossierSaves);
                string json = JsonConvert.SerializeObject(EtatPartie.Capturer(v), Formatting.None);
                File.WriteAllText(CheminSave(cle), json);
                File.AppendAllText(CheminListe, cle + "\\" + DateTime.Now.ToString(formatDate, CultureInfo.InvariantCulture) + "\n");
                Journal("Partie sauvegardée");
            }
            catch (Exception e)
            {
                Journal("Erreur pendant la sauvegarde : " + e.Message);
            }
        }

        public static void DeleteSave(string saveKey)
        {
            try
            {
                File.Delete(CheminSave(saveKey));
                if (!File.Exists(CheminListe)) return;
                List<string> restantes = new List<string>();
                foreach (string line in File.ReadAllLines(CheminListe))
                {
                    if (line != "" && line.Split('\\')[0] != saveKey) restantes.Add(line);
                }
                File.WriteAllLines(CheminListe, restantes.ToArray());
            }
            catch (IOException)
            {
                Journal("Erreur pendant la suppression de la sauvegarde");
            }
        }

        public static List<Save> FetchSaves()
        {
            List<Save> saves = new List<Save>();
            if (!File.Exists(CheminListe)) return saves;

            try
            {
                foreach (string line in File.ReadAllLines(CheminListe))
                {
                    if (line == "") continue;
                    string[] morceaux = line.Split('\\');
                    DateTime date;
                    if (morceaux.Length == 2 && DateTime.TryParseExact(morceaux[1], formatDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                        saves.Add(new Save(morceaux[0], date));
                    else
                        Journal("Ligne illisible dans la liste des sauvegardes");
                }
            }
            catch (IOException)
            {
                Journal("Erreur de lecture de la liste des sauvegardes");
            }

            return saves;
        }

        public static void LoadGame(string saveKey)
        {
            Ville v;
            try
            {
                EtatPartie etat = JsonConvert.DeserializeObject<EtatPartie>(File.ReadAllText(CheminSave(saveKey)));
                if (etat == null) throw new InvalidDataException("sauvegarde vide");
                v = etat.Restaurer();
            }
            catch (Exception e)
            {
                Journal("Impossible de charger la sauvegarde : " + e.Message);
                return;
            }

            UnityEngine.Object.FindObjectOfType<Manager>().StartGame(ConfigPartie.Pour(v.Mode));
            UnityEngine.Object.FindObjectOfType<GameManager>().LoadGame(v);
            PopulateMap(v);
        }

        /// <summary>Recrée les modèles 3D des bâtiments de la ville chargée.</summary>
        static void PopulateMap(Ville v)
        {
            BuildingInventory inventaire = UnityEngine.Object.FindObjectOfType<BuildingInventory>();
            foreach(Amenagement a in v.Amenagements)
            {
                // La route de sortie fait partie du décor : elle n'a pas de modèle à recréer.
                if (a is Route && (a as Route).EstSortie) continue;

                GameObject prefab = inventaire.GetPrefebBuilding(a.Nom);
                if (prefab == null) continue;
                GameObject go = UnityEngine.Object.Instantiate(prefab);
                if (a.Taille % 2 == 0)
                {
                    go.transform.position = new Vector3(a.PosX * 10 + (a.Taille - 1) * 5f + 5f, 0.1f, a.PosY * 10 + (a.Taille - 1) * 5f + 5f);
                }
                else
                {
                    go.transform.position = new Vector3(a.PosX * 10 + Mathf.Max(0, a.Taille - 2) * 10f + 5f, 0.1f, a.PosY * 10 + Mathf.Max(0, a.Taille - 2) * 10f + 5f);
                }
                go.GetComponent<AmenagementPrefab>().Amenagement = a;
                go.transform.rotation = Quaternion.Euler(a.Rotation);
            }
        }

        static string GetKey()
        {
            string key = "";
            for (int i = 0; i < 15; i++)
            {
                key += (char)UnityEngine.Random.Range(97, 123);
            }
            return key;
        }

        public static void SaveSettings()
        {
            Settings set = UnityEngine.Object.FindObjectOfType<Manager>().Settings;
            try
            {
                File.WriteAllText(CheminSettings, JsonConvert.SerializeObject(set, Formatting.None));
            }
            catch(Exception)
            {
                Journal("Erreur sauvegarder parametres");
            }
        }

        /// <summary>Réglages enregistrés, ou null s'il n'y en a pas encore (ou s'ils sont illisibles).</summary>
        public static Settings LoadSettings()
        {
            if (!File.Exists(CheminSettings)) return null;
            try
            {
                return JsonConvert.DeserializeObject<Settings>(File.ReadAllText(CheminSettings));
            }
            catch (Exception e)
            {
                Journal("Réglages illisibles, valeurs par défaut utilisées : " + e.Message);
                return null;
            }
        }
    }

    public class Save
    {
        string key;
        DateTime saveDate;

        public Save(string key, DateTime date)
        {
            this.key = key;
            saveDate = date;
        }

        public string Key
        {
            get { return key; }
        }

        public DateTime SaveDate
        {
            get { return saveDate; }
        }
    }
}
