// ============================================================================
// Auteur      : Can KESKIN
// Projet      : TP3 - Carte & Calendrier de Noël Auto & Sport Auto (.NET MAUI)
// Fichier     : MainPage.xaml.cs
// Description : Logique principale du calendrier de l'Avent :
//               1. Lecture du fichier calendrier.txt (prénom + 24 faits auto)
//               2. Utilisation stricte de la date réelle du système (DateTime.Today)
//               3. Verrouillage des jours suivants jusqu'à leur date réelle
//               4. Lecture de la musique de fond et d'un bruitage par case ouverte
//               5. Compte à rebours jusqu'au 25 décembre actualisé chaque seconde
// ============================================================================

using System.Globalization;
using AdventCalendar_Can_KESKIN.Models;
using AdventCalendar_Can_KESKIN.Services;

namespace AdventCalendar_Can_KESKIN;

/// <summary>
/// Page principale affichant la carte du jour et la grille des 24 cases.
/// </summary>
public partial class MainPage : ContentPage
{
    // Prénom lu sur la 1re ligne du fichier calendrier.txt
    private string _prenom = "Can";

    // Liste contenant les 24 faits automobiles chargés depuis calendrier.txt
    private readonly List<Message> _messages = new List<Message>();

    // Service qui gère la musique de fond et les bruitages de chaque case
    private readonly AudioService _audio = new AudioService();

    // Jour actuellement affiché sur la carte (par défaut : la date du jour)
    private DateTime _dateAffichee = DateTime.Today;

    // Timer pour rafraîchir le compte à rebours chaque seconde
    private IDispatcherTimer? _timerCompteARebours;

    // Liste des 24 boutons de la grille pour mettre à jour leur état (ouvert / verrouillé)
    private readonly List<Button> _boutonsJours = new List<Button>();

    /// <summary>
    /// Constructeur de la page principale.
    /// </summary>
    public MainPage()
    {
        InitializeComponent();

        // Construction des 24 boutons dans la grille
        CreerGrilleCalendrier();

        // Lancement du timer pour le décompte à la seconde
        DemarrerTimerCompteARebours();

        // Chargement du fichier calendrier.txt puis démarrage de la musique et du bruitage du jour
        _ = InitialiserCalendrierAsync();
    }

    /// <summary>
    /// Charge le fichier calendrier.txt, lance la musique de fond et affiche la carte du jour.
    /// </summary>
    private async Task InitialiserCalendrierAsync()
    {
        await ChargerCalendrierAsync();

        // On démarre la musique de fond en boucle dès l'ouverture
        await _audio.DemarrerMusiqueFondAsync();

        // On affiche la carte correspondant à la vraie date d'aujourd'hui (avec son bruitage)
        AfficherCarte(DateTime.Today, jouerSon: true);
    }

    /// <summary>
    /// Lit le fichier Resources/Raw/calendrier.txt, récupère le prénom (1re ligne)
    /// puis remplit la liste _messages avec chaque ligne "jour;image;son;texte".
    /// </summary>
    private async Task ChargerCalendrierAsync()
    {
        try
        {
            using Stream flux = await FileSystem.OpenAppPackageFileAsync("calendrier.txt");
            using StreamReader lecteur = new StreamReader(flux);

            string contenu = await lecteur.ReadToEndAsync();
            string[] lignes = contenu.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

            if (lignes.Length > 0)
            {
                _prenom = lignes[0].Trim();
            }

            _messages.Clear();

            // On lit les lignes suivantes à partir de l'indice 1
            for (int i = 1; i < lignes.Length; i++)
            {
                // Format attendu : jour;image;son;message
                string[] morceaux = lignes[i].Split(';');

                if (morceaux.Length >= 4 && int.TryParse(morceaux[0].Trim(), out int jour))
                {
                    string nomImage = morceaux[1].Trim();
                    string nomSon = morceaux[2].Trim();
                    string texte = morceaux[3].Trim();

                    _messages.Add(new Message(jour, nomImage, nomSon, texte));
                }
            }
        }
        catch (Exception ex)
        {
            LblMessage.Text = "Impossible de lire le fichier calendrier.txt : " + ex.Message;
        }
    }

    /// <summary>
    /// Crée dynamiquement les 24 cases (1 à 24) dans GrilleJours (6 colonnes x 4 lignes).
    /// </summary>
    private void CreerGrilleCalendrier()
    {
        GrilleJours.Children.Clear();
        _boutonsJours.Clear();

        for (int jour = 1; jour <= 24; jour++)
        {
            int ligne = (jour - 1) / 6;
            int colonne = (jour - 1) % 6;

            Button boutonJour = new Button
            {
                Text = jour.ToString(),
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 12,
                HeightRequest = 48,
                Padding = new Thickness(4),
                CommandParameter = jour
            };

            boutonJour.Clicked += OnCaseJourClicked;

            GrilleJours.Add(boutonJour, colonne, ligne);
            _boutonsJours.Add(boutonJour);
        }
    }

    /// <summary>
    /// Démarre un timer qui actualise le compte à rebours chaque seconde.
    /// </summary>
    private void DemarrerTimerCompteARebours()
    {
        _timerCompteARebours = Dispatcher.CreateTimer();
        _timerCompteARebours.Interval = TimeSpan.FromSeconds(1);
        _timerCompteARebours.Tick += (sender, e) => MettreAJourCompteARebours();
        _timerCompteARebours.Start();
    }

    /// <summary>
    /// Calcule quel est le numéro de case maximum accessible selon la date réelle du système.
    /// Avant décembre : 0. Du 1er au 24 décembre : le numéro du jour. À partir du 24 : 24.
    /// </summary>
    private int ObtenirJourMaxDebloque()
    {
        DateTime aujourdHui = DateTime.Today;

        if (aujourdHui.Month < 12)
        {
            return 0;
        }

        if (aujourdHui.Day >= 24)
        {
            return 24;
        }

        return aujourdHui.Day;
    }

    /// <summary>
    /// Événement déclenché lorsqu'on clique sur une case de la grille.
    /// Les jours futurs sont bloqués : on ne peut ouvrir que les jours déjà arrivés.
    /// </summary>
    private void OnCaseJourClicked(object? sender, EventArgs e)
    {
        if (sender is Button bouton && bouton.CommandParameter is int jourClique)
        {
            // Double sécurité : on interdit l'accès si le jour n'est pas encore arrivé
            if (jourClique > ObtenirJourMaxDebloque())
            {
                _ = _audio.JouerBruitageAsync("son_verrouille.wav");
                return;
            }

            DateTime dateCase = new DateTime(DateTime.Today.Year, 12, jourClique);
            AfficherCarte(dateCase, jouerSon: true);
        }
    }

    /// <summary>
    /// Active ou coupe la musique de fond et les bruitages.
    /// </summary>
    private void OnSonClicked(object? sender, EventArgs e)
    {
        bool actif = _audio.BasculerSon();
        BtnSon.Text = actif ? "🔊 Son : ON" : "🔇 Son : OFF";
        BtnSon.BackgroundColor = Color.FromArgb(actif ? "#1B5E3A" : "#3D0B10");
    }

    /// <summary>
    /// Met à jour l'affichage de la carte de Noël (prénom, date, image, fait auto, compte à rebours)
    /// et joue le bruitage associé si demandé.
    /// </summary>
    private void AfficherCarte(DateTime date, bool jouerSon)
    {
        _dateAffichee = date.Date;
        string sonAJouer = "";

        // 1. Prénom personnalisé
        LblPrenom.Text = $"Bonjour {_prenom} !";

        // 2. Date en français avec majuscule
        CultureInfo cultureFr = new CultureInfo("fr-FR");
        string dateFormatee = _dateAffichee.ToString("dddd d MMMM yyyy", cultureFr);
        LblDate.Text = char.ToUpper(dateFormatee[0]) + dateFormatee.Substring(1);

        // 3. Cas spéciaux selon la date réelle
        if (_dateAffichee.Month < 12)
        {
            // Avant le 1er décembre
            LblBadgeJour.Text = "Patience...";
            ImgJour.Source = "flocon.png";
            LblMessage.Text = "« Patience... La ligne de départ du calendrier s'ouvre le 1er décembre ! »";
            sonAJouer = "son_verrouille.wav";
        }
        else if (_dateAffichee.Month == 12 && _dateAffichee.Day == 25)
        {
            // Le 25 décembre : Joyeux Noël
            LblBadgeJour.Text = "🎄 25 Décembre 🏁";
            ImgJour.Source = "pere_noel.png";
            LblMessage.Text = $"« Joyeux Noël {_prenom} ! Le drapeau à damier est abaissé, profite bien des fêtes ! »";
            sonAJouer = "son_victoire.wav";
        }
        else if (_dateAffichee.Month == 12 && _dateAffichee.Day > 25)
        {
            // Après le 25 décembre
            LblBadgeJour.Text = "Fin de saison";
            ImgJour.Source = "drapeau.png";
            LblMessage.Text = "« La saison de Noël est terminée ! Rendez-vous au prochain départ en décembre. »";
            sonAJouer = "son_klaxon.wav";
        }
        else
        {
            // Du 1er au 24 décembre : on vérifie que le jour est bien déjà arrivé
            int maxDebloque = ObtenirJourMaxDebloque();
            if (_dateAffichee.Day > maxDebloque)
            {
                return;
            }

            LblBadgeJour.Text = $"🏁 Case n°{_dateAffichee.Day} / 24";

            Message? faitDuJour = null;
            foreach (Message msg in _messages)
            {
                if (msg.Jour == _dateAffichee.Day)
                {
                    faitDuJour = msg;
                    break;
                }
            }

            if (faitDuJour != null)
            {
                ImgJour.Source = faitDuJour.Image;
                LblMessage.Text = $"« {faitDuJour.Texte} »";
                sonAJouer = faitDuJour.Son;
            }
            else
            {
                ImgJour.Source = "f1.png";
                LblMessage.Text = "« Aucun fait trouvé pour ce jour dans calendrier.txt. »";
            }
        }

        // 4. Compte à rebours et grille des 24 cases
        MettreAJourCompteARebours();
        MettreAJourGrille();

        // 5. Lecture du bruitage de la case et petite animation de la carte
        if (jouerSon && !string.IsNullOrEmpty(sonAJouer))
        {
            _ = _audio.JouerBruitageAsync(sonAJouer);
        }

        _ = AnimerCarteAsync();
    }

    /// <summary>
    /// Met à jour le compte à rebours jusqu'au 25 décembre (jours, heures, minutes, secondes).
    /// </summary>
    private void MettreAJourCompteARebours()
    {
        DateTime aujourdHui = DateTime.Today;
        DateTime noel = new DateTime(aujourdHui.Year, 12, 25);

        if (aujourdHui.Month == 12 && aujourdHui.Day == 25)
        {
            LblCompteARebours.Text = "🎅 Joyeux Noël ! C'est le jour J ! 🏁";
            LblTimerSecondes.Text = "Profite bien des fêtes !";
            return;
        }

        if (aujourdHui > noel)
        {
            DateTime prochainNoel = new DateTime(aujourdHui.Year + 1, 12, 25);
            TimeSpan resteProchain = prochainNoel - aujourdHui;
            LblCompteARebours.Text = $"⏳ Plus que {resteProchain.Days} jours avant le prochain Noël !";
            LblTimerSecondes.Text = "Rendez-vous en décembre prochain";
            return;
        }

        // Calcul précis jusqu'au 25 décembre à minuit
        TimeSpan resteExact = noel - DateTime.Now;
        int jours = Math.Max(0, resteExact.Days);
        string motJour = jours <= 1 ? "jour" : "jours";

        LblCompteARebours.Text = $"⏳ Plus que {jours} {motJour} avant Noël !";
        LblTimerSecondes.Text = $"Chrono en direct : {jours}j {resteExact.Hours:D2}h {resteExact.Minutes:D2}m {resteExact.Seconds:D2}s";
    }

    /// <summary>
    /// Met à jour les 24 cases :
    /// - Cases <= jour actuel : débloquées et cliquables (dorée pour la case affichée, vertes pour les autres).
    /// - Cases futures (> jour actuel) : désactivées et verrouillées (🔒).
    /// </summary>
    private void MettreAJourGrille()
    {
        int maxJourDebloque = ObtenirJourMaxDebloque();
        int jourActif = (_dateAffichee.Month == 12 && _dateAffichee.Day <= 24) ? _dateAffichee.Day : 0;

        for (int i = 0; i < _boutonsJours.Count; i++)
        {
            int jour = i + 1;
            Button bouton = _boutonsJours[i];

            if (jour <= maxJourDebloque)
            {
                // Case accessible : on l'active
                bouton.IsEnabled = true;
                bouton.Text = jour.ToString();

                if (jour == jourActif)
                {
                    bouton.BackgroundColor = Color.FromArgb("#F4C430");
                    bouton.TextColor = Color.FromArgb("#2C1810");
                }
                else
                {
                    bouton.BackgroundColor = Color.FromArgb("#1B5E3A");
                    bouton.TextColor = Color.FromArgb("#FFFDF7");
                }
            }
            else
            {
                // Case future : strictement verrouillée avant le jour venu
                bouton.IsEnabled = false;
                bouton.Text = $"🔒 {jour}";
                bouton.BackgroundColor = Color.FromArgb("#3D0B10");
                bouton.TextColor = Color.FromArgb("#A9898D");
            }
        }
    }

    /// <summary>
    /// Petite animation d'échelle lors du changement de carte.
    /// </summary>
    private async Task AnimerCarteAsync()
    {
        CarteNoel.Scale = 0.97;
        await CarteNoel.ScaleToAsync(1.0, 180, Easing.CubicOut);
    }
}
