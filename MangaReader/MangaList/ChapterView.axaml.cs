using System;
using System.IO;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using MangaReader.DomainCommon;
using HtmlAgilityPack;
using Fizzler.Systems.HtmlAgilityPack;

namespace MangaReader.MangaDetail;

public partial class ChapterView : UserControl, IDisposable
{
    private readonly CancellationTokenSource cts = new();

    public ChapterView()
    {
        InitializeComponent();
    }

    public async void LoadChapter(Http http, string url)
    {
        try
        {
            var html = await http.GetStringAsync(url, cts.Token);

            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            
            var imgNodes = doc.DocumentNode.QuerySelectorAll("img");

            foreach (var img in imgNodes)
            {
                var src = img.GetAttributeValue("src", null);
                if (string.IsNullOrEmpty(src)) continue;

                var bytes = await http.GetBytesAsync(src, cts.Token);

                using var ms = new MemoryStream(bytes);
                var image = new Image
                {
                    Source = new Bitmap(ms),
                    Height = 500
                };

                ImagePanel.Children.Add(image);
            }
        }
        catch (Exception)
        {
            ImagePanel.Children.Add(new TextBlock { Text = "Load chapter failed!" });
        }
    }

    public void Dispose()
    {
        cts.Cancel();
        cts.Dispose();
    }
}