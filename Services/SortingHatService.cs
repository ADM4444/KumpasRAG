// Services/SortingHatService.cs
using Kumpas.Models;

namespace Kumpas.Services;

/// <summary>Randomly assigns a house with weighted probabilities.</summary>
public class SortingHatService
{
	private static readonly (House House, int Weight)[] _weights =
	{
		(House.Gryffindor, 25),
		(House.Slytherin,  25),
		(House.Hufflepuff, 25),
		(House.Ravenclaw,  25),
	};

	private readonly Random _rng = Random.Shared;

	public House Sort()
	{
		var total = _weights.Sum(w => w.Weight);
		var roll = _rng.Next(total);
		var cumul = 0;

		foreach (var (house, weight) in _weights)
		{
			cumul += weight;
			if (roll < cumul) return house;
		}

		return House.Gryffindor; // fallback
	}

	// Returns a dramatic sorting hat "deliberation" message
	public string GetCeremonyMessage(House house) => house switch
	{
		House.Gryffindor => "Hmm... plenty of courage I see, and a good mind too. There's talent, yes, and a thirst to prove yourself — GRYFFINDOR!",
		House.Slytherin => "Ah, cunning... resourceful... a hunger to succeed. You'll do great things, yes, but you want to. Better be... SLYTHERIN!",
		House.Hufflepuff => "A good heart, true and hard-working. Loyal to the end and patient. You belong in a house of kindness — HUFFLEPUFF!",
		House.Ravenclaw => "A thirst for knowledge, a mind that never stops. Wit, creativity, learning for its own sake — RAVENCLAW!",
		_ => "GRYFFINDOR!"
	};
}
