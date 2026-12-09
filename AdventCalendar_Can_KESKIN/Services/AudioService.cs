// ============================================================================
// Auteur      : Can KESKIN
// Projet      : TP3 - Carte & Calendrier de Noël Auto & Sport Auto (.NET MAUI)
// Fichier     : Services/AudioService.cs
// Description : Service simple pour jouer la musique de fond en boucle
//               et les bruitages de chaque case (moteur, départ F1, turbo, etc.).
// ============================================================================

#if MACCATALYST || IOS
using AVFoundation;
using Foundation;
#endif

namespace AdventCalendar_Can_KESKIN.Services;

/// <summary>
/// Gère la lecture de la musique de fond et des bruitages de l'application.
/// </summary>
public class AudioService
{
    // Indique si le son (musique + bruitages) est activé par l'utilisateur
    public bool SonActive { get; private set; } = true;

    // Mémorise les fichiers déjà copiés dans le dossier cache pour éviter de les réécrire
    private readonly HashSet<string> _fichiersEnCache = new HashSet<string>();

#if MACCATALYST || IOS
    // Lecteur dédié à la musique de fond (boucle infinie)
    private AVAudioPlayer? _lecteurMusique;

    // Lecteur dédié au bruitage de la case en cours
    private AVAudioPlayer? _lecteurBruitage;
#elif WINDOWS
    private Windows.Media.Playback.MediaPlayer? _lecteurMusique;
    private Windows.Media.Playback.MediaPlayer? _lecteurBruitage;
#elif ANDROID
    private Android.Media.MediaPlayer? _lecteurMusique;
    private Android.Media.MediaPlayer? _lecteurBruitage;
#endif

    /// <summary>
    /// Copie un fichier audio depuis Resources/Raw vers le cache local pour pouvoir le lire.
    /// </summary>
    private async Task<string> PreparerFichierAsync(string nomFichier)
    {
        string cheminCache = Path.Combine(FileSystem.CacheDirectory, nomFichier);

        if (!_fichiersEnCache.Contains(nomFichier))
        {
            using Stream flux = await FileSystem.OpenAppPackageFileAsync(nomFichier);
            using FileStream sortie = File.Create(cheminCache);
            await flux.CopyToAsync(sortie);
            _fichiersEnCache.Add(nomFichier);
        }

        return cheminCache;
    }

    /// <summary>
    /// Lance la musique de fond de Noël en boucle à volume modéré.
    /// </summary>
    public async Task DemarrerMusiqueFondAsync()
    {
        try
        {
            string chemin = await PreparerFichierAsync("musique_fond.wav");

#if MACCATALYST || IOS
            NSUrl url = NSUrl.FromFilename(chemin);
            _lecteurMusique?.Stop();
            _lecteurMusique = AVAudioPlayer.FromUrl(url);
            if (_lecteurMusique != null)
            {
                _lecteurMusique.NumberOfLoops = -1; // -1 signifie boucle infinie
                _lecteurMusique.Volume = 0.35f;
                _lecteurMusique.PrepareToPlay();
                if (SonActive)
                {
                    _lecteurMusique.Play();
                }
            }
#elif WINDOWS
            _lecteurMusique?.Dispose();
            _lecteurMusique = new Windows.Media.Playback.MediaPlayer
            {
                Source = Windows.Media.Core.MediaSource.CreateFromUri(new Uri(chemin)),
                IsLoopingEnabled = true,
                Volume = 0.35
            };
            if (SonActive)
            {
                _lecteurMusique.Play();
            }
#elif ANDROID
            _lecteurMusique?.Release();
            _lecteurMusique = new Android.Media.MediaPlayer();
            _lecteurMusique.SetDataSource(chemin);
            _lecteurMusique.Looping = true;
            _lecteurMusique.SetVolume(0.35f, 0.35f);
            _lecteurMusique.Prepare();
            if (SonActive)
            {
                _lecteurMusique.Start();
            }
#endif
        }
        catch
        {
            // On ignore les erreurs audio éventuelles pour ne jamais bloquer l'application
        }
    }

    /// <summary>
    /// Joue le bruitage associé à une case (ex: "son_moteur.wav", "son_depart.wav").
    /// </summary>
    public async Task JouerBruitageAsync(string nomFichier)
    {
        if (!SonActive || string.IsNullOrWhiteSpace(nomFichier))
        {
            return;
        }

        try
        {
            string chemin = await PreparerFichierAsync(nomFichier);

#if MACCATALYST || IOS
            NSUrl url = NSUrl.FromFilename(chemin);
            _lecteurBruitage?.Stop();
            _lecteurBruitage = AVAudioPlayer.FromUrl(url);
            if (_lecteurBruitage != null)
            {
                _lecteurBruitage.NumberOfLoops = 0; // Lecture une seule fois
                _lecteurBruitage.Volume = 0.85f;
                _lecteurBruitage.PrepareToPlay();
                _lecteurBruitage.Play();
            }
#elif WINDOWS
            _lecteurBruitage?.Dispose();
            _lecteurBruitage = new Windows.Media.Playback.MediaPlayer
            {
                Source = Windows.Media.Core.MediaSource.CreateFromUri(new Uri(chemin)),
                Volume = 0.85
            };
            _lecteurBruitage.Play();
#elif ANDROID
            _lecteurBruitage?.Release();
            _lecteurBruitage = new Android.Media.MediaPlayer();
            _lecteurBruitage.SetDataSource(chemin);
            _lecteurBruitage.SetVolume(0.85f, 0.85f);
            _lecteurBruitage.Prepare();
            _lecteurBruitage.Start();
#endif
        }
        catch
        {
            // On ignore les erreurs audio pour préserver la fluidité de l'interface
        }
    }

    /// <summary>
    /// Active ou coupe la musique de fond et les bruitages.
    /// </summary>
    /// <returns>Le nouvel état (true = son activé, false = muet).</returns>
    public bool BasculerSon()
    {
        SonActive = !SonActive;

#if MACCATALYST || IOS
        if (_lecteurMusique != null)
        {
            if (SonActive)
                _lecteurMusique.Play();
            else
                _lecteurMusique.Pause();
        }
        if (!SonActive)
        {
            _lecteurBruitage?.Stop();
        }
#elif WINDOWS
        if (_lecteurMusique != null)
        {
            if (SonActive)
                _lecteurMusique.Play();
            else
                _lecteurMusique.Pause();
        }
#elif ANDROID
        if (_lecteurMusique != null)
        {
            if (SonActive)
                _lecteurMusique.Start();
            else
                _lecteurMusique.Pause();
        }
#endif

        return SonActive;
    }
}
