using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualBasic;

namespace MgRequeteClients.Tools.Classes
{
    public class clsDate
    {
        private readonly static clsDate ClassesDate = new clsDate();
        public bool pvgTestSiDate(string vppValeurSaisie)
        {
            try
            {
                //Lui dire que le format de date est français (JJ/MM/AAAA)

                // IFormatProvider culture = new System.Globalization.CultureInfo("fr-FR", true);

                //DateTime dtTest = System.Convert.ToDateTime(vppValeurSaisie, culture);
                DateTime dt = DateTime.ParseExact(vppValeurSaisie, "dd/MM/yyyy", null);
                return true;
            }
            catch
            {
                return false;
                //XtraMessageBox.Show("Cette date n'est pas valide !");
            }
        }

        public static clsDate ClasseDate
        {
            get { return ClassesDate; }
        }

        public DateTime pvgDateAdd(DateTime vppDate, double vppDuree, string vppDureeType)
        {
            if (vppDureeType == "J") return DateAndTime.DateAdd("D", vppDuree - 1, vppDate);
            if (vppDureeType == "M") return DateAndTime.DateAdd("M", vppDuree, vppDate);
            return DateTime.Parse("01/01/1900");
        }



        public string pvgFormaterDate(string dateAFormater)
        {
            if (String.IsNullOrEmpty(dateAFormater))
            {
                return "01/01/1900";
            }
            else
            {
                return DateTime.Parse(dateAFormater).ToShortDateString();
            }
        }

        // Formats de date acceptes pour les dates saisies dans les ecrans (calendrier : jj/mm/aaaa ou jj-mm-aaaa)
        private static readonly string[] FormatsDateSaisie =
        {
            "dd/MM/yyyy", "dd-MM-yyyy", "dd.MM.yyyy", "d/M/yyyy", "d-M-yyyy", "yyyy-MM-dd",
            "dd/MM/yyyy HH:mm:ss", "dd-MM-yyyy HH:mm:ss", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss"
        };

        /// <summary>
        /// Analyse une date saisie. Formats explicites et culture invariante : le resultat ne depend plus de la
        /// culture du serveur (pas d'inversion jj/mm possible). Les autres formats restent lus comme avant (fr-FR).
        /// Date impossible (31/02/2026, texte...) : FormatException avec un message clair pour l'utilisateur.
        /// </summary>
        public DateTime pvgAnalyserDate(string vppValeur, string vppLibelleChamp)
        {
            string valeur = (vppValeur ?? "").Trim();
            DateTime resultat;
            if (DateTime.TryParseExact(valeur, FormatsDateSaisie, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out resultat))
                return resultat;
            if (DateTime.TryParse(valeur, new System.Globalization.CultureInfo("fr-FR"), System.Globalization.DateTimeStyles.None, out resultat))
                return resultat;
            throw new FormatException("La date « " + valeur + " » (" + vppLibelleChamp + ") n'est pas valide. Format attendu : jj/mm/aaaa.");
        }

    }
}
