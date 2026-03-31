using System.Collections.Generic;

namespace MangaReader.MangaList;

public interface IDb
{
    List<FavoriteManga> LoadFavoritesMangas();
    void InsertFavoritesManga(FavoriteManga manga);
    void DeleteFavoritesManga(string url);
    void ClearFavoritesManga();
}