using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using MangaReader.DomainCommon;

namespace MangaReader.MangaList;

public partial class View : Window, IView
{
    private readonly Presenter? presenter;
    private readonly Http? http;
    
    private readonly List<ItemControl> itemControls = new();

    public View()
    {
        InitializeComponent();
    }
    
    // public View(string baseUrl, Http http) : this()
    public View(string baseUrl, Http http, string dbFile):this()
    {
     
        this.http = http;
        // var domain = new Domain(baseUrl, http);
        var db = new Db(dbFile);
        var domain = new Domain(baseUrl, http, db);
        presenter = new Presenter(domain, this);
        this.ErrorPanel.RetryButton.Click += (sender, args) => presenter.Load();
    }

    private void ClearButtonOnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        FilterTextBox.Text = "";
    }
    
    public void ShowChapter(string url)
    {
        Console.WriteLine(url);
    }
    
    
    public string? GetFilterText()
    {
        return FilterTextBox.Text;
    }

    public void SetLoadingVisible(bool value)
    {
        this.LoadingProgressBar.IsVisible = value;
    }

    public void SetErrorPanelVisible(bool value)
    {
        this.ErrorPanel.IsVisible = value;
    }

    public void SetMainContentVisible(bool value)
    {
        this.MainContent.IsVisible = value;
    }

    public void SetTotalMangaNumber(string text)
    {
        this.TotalMangaNumberLabel.Content = text;
    }

    public void SetCurrentPageButtonContent(string content)
    {
        this.CurrentPageButton.Content = content;
    }

    public void SetCurrentMangaButtonEnabled(bool value)
    {
        this.CurrentPageButton.IsEnabled = value;
    }

    public void SetNumericUpDownMaximum(int value)
    {
        this.NumericUpDown.Maximum = value;
    }

    public void SetNumericUpDownValue(int value)
    {
        this.NumericUpDown.Value = value;
    }

    public int GetNumericUpDownValue()
    {
        return (int)this.NumericUpDown.Value!;
    }
    
    public void SetListBoxContent(IEnumerable<Item> items)
    {
        this.MangaListBox.Items.Clear();
        foreach (var itemControl in itemControls)
        {
            ViewCommon.Utils.DisposeImageSource(itemControl.CoverImage);
        }
        itemControls.Clear();
        var index = -1;
        foreach (var item in items)
        {
            // var itemControl = new ItemControl();
            // itemControl.TitleTextBlock.Text = item.Title;
            // itemControl.CategoryTextBlock.Text = item.Category;
            // itemControl.StatusTextBlock.Text = item.Status;
            // ToolTip.SetTip(itemControl.CoverBorder, item.ToolTip);
            index++;
            var itemControl = new ItemControl
            {
                Title = item.Title,
                Status = item.Status,
                CoverToolTip = item.ToolTip,
                IsFavorites = item.IsFavorites
            };
            var i = index;
            itemControl.FavoritesButton.Click += (sender, args) => presenter?.ToggleFavoritesManga(i);
            itemControls.Add(itemControl);
            this.MangaListBox.Items.Add(new ListBoxItem { Content = itemControl });
        }
    }

    public void SetCover(int index, byte[]? bytes)
    {
        var errorCoverBackground = Brushes.DeepPink;
        var itemControl = itemControls[index];
        if (bytes == null)
        {
            itemControl.CoverBorder.Background = errorCoverBackground;
        }

        using var ms = new MemoryStream(bytes);
        try
        {
            itemControl.CoverImage.Source = new Bitmap(ms);
        }
        catch (Exception)
        {
            itemControl.CoverBorder.Background = errorCoverBackground;
        }
        
    }

    public void SetFirstButtonAndPrevButtonEnabled(bool value)
    {
        this.FirstButton.IsEnabled = value;
        this.PrevButton.IsEnabled = value;
    }

    public void SetLastButtonAndNextButtonEnabled(bool value)
    {
        LastButton.IsEnabled = value;
        NextButton.IsEnabled = value;
    }


    public void HideFlyout()
    {
        this.CurrentPageButton.Flyout?.Hide();
    }

    public void SetErrorMessage(string text)
    {
        this.ErrorPanel.MessageTextBlock.Text = text;
    }

    private void MyListBox_OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        presenter?.SelectManga(this.MangaListBox.SelectedIndex);
    }

    private void MyListBox_OnKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            presenter?.SelectManga(this.MangaListBox.SelectedIndex);
        }
    }

    private void RefreshButton_OnClick(object? sender, RoutedEventArgs e)
    {
        presenter?.Load();
    }

    private void PrevButton_OnClick(object? sender, RoutedEventArgs e)
    {
        presenter?.GoPrevPage();
    }

    private void NextButton_OnClick(object? sender, RoutedEventArgs e)
    {
        presenter?.GoNextPage();
    }

    private void FirstButton_OnClick(object? sender, RoutedEventArgs e)
    {
        presenter?.GoFirstPage();
    }

    private void LastButton_OnClick(object? sender, RoutedEventArgs e)
    {
        presenter?.GoLastPage();
    }

    private void GoButton_OnClick(object? sender, RoutedEventArgs e)
    {
        presenter?.GoSpecificpage();
    }

    private void NumericUpDown_OnKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        presenter?.GoSpecificpage();
    }

    private void ClearButton_OnClick(object? sender, RoutedEventArgs e)
    {
        FilterTextBox.Text = "";
    }

    private void ApplyButton_OnClick(object? sender, RoutedEventArgs e)
    {
        presenter?.ApplyFilter();
    }

    private void FilterTextBox_OnKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            presenter?.ApplyFilter();
        }
    }
    public void OpenMangaDetail(string mangaUrl)
    {
        var detail = new MangaReader.MangaDetail.View(mangaUrl, this.http!);
        detail.Show();
    }

    public void SetFavoritesMangas(IEnumerable<string> mangaTitles)
    {
        this.FavoritesMenuItem.Items.Clear();
        var index = -1;
        foreach (var title in mangaTitles)
        {
            index++;
            var item = new MenuItem { Header = title };
            var i =  index;
            item.Click += (sender, args) => presenter?.SelectFavoritesManga(i);
            this.FavoritesMenuItem.Items.Add(item);
        }
    }

    public void UpdateFavoritesManga(int index, bool value)
    {
        itemControls[index].IsFavorites = value;
    }
    private void OnDefaultClick(object? sender, RoutedEventArgs e)
    {
        Application.Current.RequestedThemeVariant = ThemeVariant.Default;
    }

    private void OnLightClick(object? sender, RoutedEventArgs e)
    {
        Application.Current.RequestedThemeVariant = ThemeVariant.Light;
    }

    private void OnDarkClick(object? sender, RoutedEventArgs e)
    {
        Application.Current.RequestedThemeVariant = ThemeVariant.Dark;
    }

    
}
