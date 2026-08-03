using System.Windows;

namespace OpenFolder.App.Presentation;

public partial class FatalErrorDialog : Window
{
    public FatalErrorDialog(string failureCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failureCode);
        InitializeComponent();
        FailureCode = failureCode;
        Message = UiText.Error(failureCode);
        MessageText.Text = Message;
    }

    public string FailureCode { get; }

    public string Message { get; }
}
