using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using HtmlAgilityPack;
using Fizzler.Systems.HtmlAgilityPack;
using MangaReader.DomainCommon;

namespace MangaReader.MangaList;

public class FavoriteManga
{
    public string Url { get; }
    public string Title { get; }

    public FavoriteManga(string url, string title)
    {
        Url = url;
        Title = title;
    }
}
public class Manga
{
    public Manga(string title, string category, string coverUrl,string status, string mangaUrl)
    {
        Title = title;
        Category = category;
        CoverUrl = coverUrl;
        Status = status;
        MangaUrl = mangaUrl;
    }

    public string Title{get;}
    public string Category { get; }
    public string CoverUrl { get; }
    public string Status { get; }
    public string MangaUrl { get; }

    public class FavoriteManga
    {
        public string Url { get; }
        public string Title { get; }

        public FavoriteManga(string url, string title)
        {
            Url = url;
            Title = title;
        }
    }
    
}
public class MangaList
{
    public int TotalMangaNumber { get;}
    public int TotalPageNumber { get;}
    public List<Manga> CurrentPage { get; }

    public MangaList(int totalMangaNumber, int totalPageNumber, List<Manga> currentPage)
    {
        TotalMangaNumber = totalMangaNumber;
        TotalPageNumber = totalPageNumber;
        CurrentPage = currentPage;
    }
}

public class Domain
{
    
    private readonly string baseUrl;
    private readonly Http http;
    private readonly List<FavoriteManga> favoriteMangas;
    private readonly IDb db;
    
    public Domain(string baseUrl, Http http, IDb db)
    {
        this.baseUrl = baseUrl;
        this.http = http;
        
        this.db = db;
        favoriteMangas = db.LoadFavoritesMangas();
        this.SortFavoriteMangas();
    }
    
    private void SortFavoriteMangas()
    {
        favoriteMangas.Sort((manga1, manga2) =>
            string.Compare(manga1.Title, manga2.Title, StringComparison.OrdinalIgnoreCase)   
            );
    }
    private Task<string> DownloadHtml(int page, string filterText)
    {
        if (page < 1) page = 1;

        string url = $"{baseUrl}/truyen-tranh?page={page}&q={filterText}";
        return http.GetStringAsync(url);
    }

    private List<Manga> ParseMangaList(HtmlNode section)
    {
        var mangas = new List<Manga>();
        
        var bookNodes = section.QuerySelectorAll("article").ToArray();
        foreach (var node in bookNodes)
        {
            var linkNode = node.SelectSingleNode(".//a[contains(@class, 'manga-link')]");
            var titleNode = node.SelectSingleNode(".//h3[contains(@class, 'manga-title')]");
            var imageNode = node.SelectSingleNode(".//div[contains(@class, 'cover-bg')]");
            var chapterNode = node.SelectSingleNode(".//span[contains(@class, 'pill')]");
            
            var title = titleNode?.InnerText.Trim();
            var raw = chapterNode?.InnerText.Trim() ?? "";
            var number = new string(raw.Where(char.IsDigit).ToArray());

            var status = string.IsNullOrEmpty(number)
                ? "Chapter ?"
                : $"Chapter {number}";
            var category = "Đang cập nhật";
            var coverUrl = imageNode?.GetAttributeValue("style", " ");
            if (!string.IsNullOrEmpty(coverUrl))
            {
                var startIndex = coverUrl.IndexOf("/");
                var endIndex = coverUrl.IndexOf("');");

                if (startIndex >= 0 && endIndex > startIndex)
                {
                    coverUrl = baseUrl + coverUrl.Substring(startIndex, endIndex - startIndex);
                }
            }
            var mangaUrl = linkNode?.GetAttributeValue("href", " ");
            var manga = new Manga(title, category, coverUrl, status, mangaUrl);


            mangas.Add(manga);
        }

        return mangas;
    }

    private MangaList Parse(string html)
    {
        try
        {
            var xmlStartAt = html.IndexOf("<!-- Series Grid -->");
            var xmlEndAt = html.IndexOf("<!-- Footer -->");
            html = html.Substring(xmlStartAt, xmlEndAt - xmlStartAt);
            
            File.WriteAllText("Page.html", html);
            var doc = new HtmlDocument();
            doc.LoadHtml("<html> <head> </head> <body> <main> <div>" + html + "</body> </html>");

            var section = doc.DocumentNode;
            if (section == null)
                return new MangaList(0, 0, new List<Manga>());
            
            var pageLinks = section
                .SelectNodes("//ul[contains(@class, 'pagination')]//a[contains(@class, 'page-link')]");

            var pageNumbers = (pageLinks ?? Enumerable.Empty<HtmlNode>())
                .Select(a => a.InnerText.Trim())
                .Where(text => int.TryParse(text, out _))
                .Select(int.Parse);
            
            var totalPages = pageNumbers.Any()  ? pageNumbers.Max() : 1;

            return new MangaList(totalPages * 24, totalPages, ParseMangaList(section));
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
            throw new ParseException();
        }
    }

    public async Task<MangaList> LoadMangaList(int page, string filterText = "")
    {
        var html = await this.DownloadHtml(page,  filterText);
        return Parse(html);
    }

    public Task<byte[]> LoadBytes(string url, CancellationToken token)
    {
        return http.GetBytesAsync(url, token);
    }

    public IEnumerable<string> GetFavoritesMangaTitles()
    {
        return favoriteMangas.Select(f => f.Title);
    }

    public string? GetFavoritesMangaUrl(int index)
    {
        if (index < 0 || index > favoriteMangas.Count)
            return  null;
        return favoriteMangas[index].Url;
    }

    public bool IsFavoritesManga(string mangaUrl)
    {
        return favoriteMangas.Exists(manga => manga.Url == mangaUrl);
    }

    public void AddFavoriteManga(string url, string title)
    {
        if (IsFavoritesManga(url)) return;

        var manga = new FavoriteManga(url, title);
        favoriteMangas.Add(manga);
        SortFavoriteMangas();
        db.InsertFavoritesManga(manga);
    }

    public void RemoveFavoriteManga(string url)
    {
        // this.favoriteMangas.RemoveAll(manga => manga.Url == url);
        favoriteMangas.RemoveAll(manga => manga.Url == url);
        db.DeleteFavoritesManga(url);
    }

    public void ClearFavoritesManga()
    {
        favoriteMangas.Clear();
        db.ClearFavoritesManga();
    }
}