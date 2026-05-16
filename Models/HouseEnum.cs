// Models/HouseEnum.cs
namespace Kumpas.Models;

public enum House
{
    Gryffindor,
    Slytherin,
    Hufflepuff,
    Ravenclaw
}

public static class HouseInfo
{
    public static readonly Dictionary<House, HouseDetails> Details = new()
    {
        [House.Gryffindor] = new("Gryffindor", "#740001", "#D3A625", "Lion",
            "Bravery, Nerve, Chivalry"),
        [House.Slytherin]  = new("Slytherin",  "#1A472A", "#AAAAAA", "Serpent",
            "Ambition, Cunning, Leadership"),
        [House.Hufflepuff] = new("Hufflepuff", "#ECB939", "#372E29", "Badger",
            "Patience, Loyalty, Hard Work"),
        [House.Ravenclaw]  = new("Ravenclaw",  "#0E1A40", "#946B2D", "Eagle",
            "Intelligence, Creativity, Wit"),
    };
}

public record HouseDetails(
    string Name,
    string PrimaryColor,
    string AccentColor,
    string Animal,
    string Traits);
