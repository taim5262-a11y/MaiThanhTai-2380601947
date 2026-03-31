using System.Collections.Generic;
using System.Linq;
using LiteDB;

namespace MangaReader.MangaList;

public class FavoritesMangaDto
{
    [BsonId]
    public string Url { get; set; } = null!;
    
    public string Title { get; set; } = null!;
}

public class Db : IDb
{
    private readonly string dbFile;

    public Db(string dbFile)
    {
        this.dbFile = dbFile;
    }

    private ILiteCollection<FavoritesMangaDto> GetCollection(ILiteDatabase db)
    {
        return db.GetCollection<FavoritesMangaDto>("FavoritesMangas");
    }

    public List<FavoriteManga> LoadFavoritesMangas()
    {
        using var db = new LiteDatabase(dbFile);

        return GetCollection(db)
            .FindAll()
            .Select(x => new FavoriteManga(x.Url, x.Title))
            .ToList();
    }

    public void InsertFavoritesManga(FavoriteManga manga)
    {
        using var db = new LiteDatabase(dbFile);

        GetCollection(db).Insert(new FavoritesMangaDto
        {
            Url = manga.Url,
            Title = manga.Title
        });
    }

    public void DeleteFavoritesManga(string url)
    {
        using var db = new LiteDatabase(dbFile);

        GetCollection(db).Delete(url);
    }

    public void ClearFavoritesManga()
    {
        using var db = new LiteDatabase(dbFile);

        GetCollection(db).DeleteAll();
    }
}