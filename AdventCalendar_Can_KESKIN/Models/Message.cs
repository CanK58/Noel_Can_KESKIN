// ============================================================================
// Auteur      : Can KESKIN
// Projet      : TP3 - Carte & Calendrier de Noël Auto & Sport Auto (.NET MAUI)
// Fichier     : Models/Message.cs
// Description : Classe représentant une case (un jour) du calendrier de l'Avent.
//               Chaque objet contient le numéro du jour, l'image, le bruitage
//               et le fait automobile ou sport auto à afficher.
// ============================================================================

namespace AdventCalendar_Can_KESKIN.Models;

/// <summary>
/// Représente une entrée du fichier calendrier.txt (un jour de l'Avent).
/// </summary>
public class Message
{
    /// <summary>
    /// Numéro du jour dans le mois de décembre (de 1 à 24).
    /// </summary>
    public int Jour { get; set; }

    /// <summary>
    /// Nom du fichier image associé (ex: "f1.png").
    /// </summary>
    public string Image { get; set; }

    /// <summary>
    /// Nom du fichier bruitage associé (ex: "son_moteur.wav").
    /// </summary>
    public string Son { get; set; }

    /// <summary>
    /// Fait ou anecdote automobile / sport auto affiché sur la carte du jour.
    /// </summary>
    public string Texte { get; set; }

    /// <summary>
    /// Constructeur permettant de créer une case complète en une seule ligne.
    /// </summary>
    /// <param name="jour">Le numéro du jour (1 à 24).</param>
    /// <param name="image">Le nom du fichier image.</param>
    /// <param name="son">Le nom du fichier audio (.wav).</param>
    /// <param name="texte">Le fait automobile du jour.</param>
    public Message(int jour, string image, string son, string texte)
    {
        Jour = jour;
        Image = image;
        Son = son;
        Texte = texte;
    }
}
