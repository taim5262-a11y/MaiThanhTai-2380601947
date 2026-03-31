using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MangaReader.DomainCommon;
using Fizzler.Systems.HtmlAgilityPack;
using HtmlAgilityPack;
using  MangaReader.ViewCommon;

namespace MangaReader.MangaDetail;

public partial class Chapter
{
    public string Title { get; }
    public string Url { get; }
    
    public Chapter(string title, string url)
    {
        Title = title;
        Url = url;
    }
}

public class Manga
{
    public string Title { get; }
    public string Description { get; }
    public string CoverUrl { get; }
    public List<Chapter> Chapters { get; }

    public Manga(string title, string description, string coverUrl, List<Chapter> chapters)
    {
        Title = title;
        Description = description;
        CoverUrl = coverUrl;
        Chapters = chapters;
    }
}

public class Domain
{
    private readonly string mangaUrl;
    private readonly Http http;

    public Domain(string mangaUrl, Http http)
    {
        this.mangaUrl = mangaUrl;
        this.http = http;
    }

    public async Task<Manga> LoadManga(CancellationToken token)
    {
        var html = await http.GetStringAsync(mangaUrl, token);
        File.WriteAllText("Before.html", html);
        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        var docNode = doc.DocumentNode;
        var tNode = docNode.QuerySelector("head > title");
        var metaNodes = docNode.QuerySelectorAll("head > meta").ToArray();

        string ParseTitle()
        {
            string title = Html.Decode(tNode.InnerText.Trim());
            Console.WriteLine(title);
            return title;
        }

        string ParseDescription()
        {
            var desMeta = metaNodes.First(meta => meta.Attributes["name"]?.Value == "description");
            var desc = Html.Decode(desMeta.Attributes["content"].Value);
            Console.WriteLine(desc);
            return desc;
        }

        string ParseCoverUrl()
        {
            var imgMeta = metaNodes.First(meta => meta.Attributes["property"]?.Value == "og:image");
            var img = Html.Decode(imgMeta.Attributes["content"].Value); 
            //Add Url
            if (img.StartsWith("/"))
            {
                var baseUri = new Uri(mangaUrl);
                img = baseUri.Scheme + "://" + baseUri.Host + img;
            }

            Console.WriteLine(img);
            return img;
        }

        List<Chapter> ParseChapters()
        {
            var chapterNodes = docNode.QuerySelector(
                "body > main > div > section.manga-detail > div.manga-grid " +
                "> div.manga-main > section.chapters > div.chapter-table > div.chapter-body");
            var list = new List<Chapter>();
            foreach (var chapterNode in chapterNodes.QuerySelectorAll("a.chapter-row"))
            {
                var title = chapterNode.QuerySelector("span.chapter-title").InnerText.Trim();
                var url = chapterNode.Attributes["href"].Value;
                var chapter = new Chapter(title, url);
                Console.WriteLine($"Add Chapter: {title}:{url}");
                list.Add(chapter);  
            }
            Console.WriteLine("Finished loading chapters");
            return list;
        }

        try
        {
            return new Manga(
                title:ParseTitle(),
                description:ParseDescription(),
                coverUrl:ParseCoverUrl(),
                chapters:ParseChapters()
                
                );
        }
        catch (Exception e)
        {
            throw new ParseException();
        }
    }
}