using System.Globalization;
using System.Windows;

namespace OpenFolder.App.Presentation;

public partial class GuideWindow : Window
{
    /// <summary>
    /// How many times the guide greets the teacher on startup before it stays
    /// out of the way. The "?" button reopens it at any time.
    /// </summary>
    public const int AutomaticShowLimit = 5;

    /// <param name="notice">
    /// Safety text the teacher must acknowledge before sharing, or null when
    /// the guide is only informative.
    /// </param>
    /// <param name="remainingAutomaticShows">
    /// Times the guide will still appear by itself, or -1 to hide the note
    /// (used when the teacher opened it deliberately).
    /// </param>
    public GuideWindow(string? notice, int remainingAutomaticShows)
    {
        InitializeComponent();

        if (notice is { Length: > 0 })
        {
            NoticeText.Text = notice;
            NoticeBand.Visibility = Visibility.Visible;
            AcceptButton.Content = "Acepto y continúo";
            CancelButton.Visibility = Visibility.Visible;
            RequiresAcceptance = true;
        }

        ReminderText.Text = Reminder(remainingAutomaticShows);
    }

    public bool RequiresAcceptance { get; }

    private static string Reminder(int remainingAutomaticShows)
    {
        if (remainingAutomaticShows < 0)
        {
            return "";
        }

        if (remainingAutomaticShows == 0)
        {
            return "Esta es la última vez que la guía se abre sola. " +
                "Después, ábrela con el botón ? de la ventana principal.";
        }

        string times = remainingAutomaticShows == 1
            ? "una vez más"
            : string.Format(
                CultureInfo.CurrentCulture,
                "{0} veces más",
                remainingAutomaticShows);
        return $"La guía se abrirá sola {times}. " +
            "También puedes abrirla con el botón ?";
    }

    private void OnAccept(object sender, RoutedEventArgs eventArgs)
    {
        DialogResult = true;
    }
}
