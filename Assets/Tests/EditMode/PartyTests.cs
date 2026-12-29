using System.Linq;
using NUnit.Framework;

// The table before a fight: entering heroes in any order and taking seats.
public class PartyTests
{
    private Party _party;

    [SetUp]
    public void CreateParty() => _party = new Party();

    private void Enter(HeroType hero, ClassType heroClass, string name)
    {
        _party.SetHero(hero);
        _party.SetClass(heroClass);
        _party.SetName(name);
    }

    [Test]
    public void CardsAndNameFirstThenTheSeat()
    {
        Enter(HeroType.Elf, ClassType.Mage, "Lisa");
        Assert.That(_party.IsEmpty, Is.True);
        _party.TapSeat(3);

        PartyMember lisa = _party.GetMember(3);
        Assert.That((lisa.name, lisa.hero, lisa.heroClass), Is.EqualTo(("Lisa", HeroType.Elf, ClassType.Mage)));
        Assert.That(_party.Draft.IsEmpty, Is.True);
    }

    [Test]
    public void SeatFirstThenNameAndCards()
    {
        _party.TapSeat(2);
        Assert.That(_party.ChosenSeat, Is.EqualTo(2));
        _party.SetName("Ben");
        _party.SetClass(ClassType.Druid);
        Assert.That(_party.IsEmpty, Is.True);
        _party.SetHero(HeroType.Troll);

        Assert.That(_party.GetMember(2).name, Is.EqualTo("Ben"));
        Assert.That(_party.ChosenSeat, Is.Null);
    }

    [Test]
    public void ANameIsOptionalWhenTheSeatIsTappedLast()
    {
        Enter(HeroType.Dwarf, ClassType.Warrior, " ");
        _party.TapSeat(0);
        Assert.That(_party.CreatePlayers().Single().DisplayName, Is.EqualTo("Zwergen-Krieger"));
    }

    [Test]
    public void ASeatedHeroCanBePickedUpChangedAndSeatedElsewhere()
    {
        Enter(HeroType.Dwarf, ClassType.Warrior, "Lisa");
        _party.TapSeat(0);
        _party.TapSeat(0);
        Assert.That(_party.IsEmpty, Is.True);

        _party.SetClass(ClassType.Rogue);
        Assert.That(_party.IsEmpty, Is.True, "The hero must not sit down without a tap.");
        _party.TapSeat(5);
        Assert.That(_party.GetMember(5).heroClass, Is.EqualTo(ClassType.Rogue));
    }

    [Test]
    public void ATapOnAHeroKeepsAHalfEnteredOne()
    {
        Enter(HeroType.Dwarf, ClassType.Warrior, "Lisa");
        _party.TapSeat(0);
        _party.SetHero(HeroType.Elf);
        _party.TapSeat(0);

        Assert.That(_party.GetMember(0).name, Is.EqualTo("Lisa"));
        Assert.That(_party.Draft.hero, Is.EqualTo(HeroType.Elf));
    }

    [Test]
    public void PlayersAreNumberedClockwise()
    {
        foreach (int seat in new[] { 6, 1, 4 })
        {
            Enter(HeroType.Elf, ClassType.Mage, $"Seat {seat}");
            _party.TapSeat(seat);
        }

        Assert.That(_party.CreatePlayers().Select(player => (player.PlayerNumber, player.DisplayName)),
            Is.EqualTo(new[] { (1, "Seat 1"), (2, "Seat 4"), (3, "Seat 6") }));
        Assert.That(_party.CreatePlayers().Select(player => player.Seat), Is.EqualTo(new int?[] { 1, 4, 6 }));
    }
}
