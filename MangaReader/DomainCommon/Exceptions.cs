using System;
namespace MangaReader.DomainCommon;

public class NetworkException : Exception
{
    public NetworkException(string message) : base(message)
    {
    }
}

public class ParseException : Exception
{
}