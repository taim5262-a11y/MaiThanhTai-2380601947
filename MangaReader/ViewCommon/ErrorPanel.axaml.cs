using Avalonia.Controls;

namespace MangaReader.ViewCommon;

public partial class ErrorPanel : UserControl
{
    public ErrorPanel()
    {
        InitializeComponent();
    }

    // ===== PUBLIC API (View khác dùng) =====

    public void SetMessage(string message)
    {
        MessageTextBlock.Text = message;
    }

    public void Show(string message)
    {
        SetMessage(message);
        IsVisible = true;
    }

    public void Hide()
    {
        IsVisible = false;
    }

    // Expose Retry button (để View gắn event)
    public Button RetryButtonControl => RetryButton;
}