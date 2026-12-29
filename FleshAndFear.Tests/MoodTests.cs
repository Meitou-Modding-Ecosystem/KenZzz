using FleshAndFear.Effects;
using FleshAndFear.Mind;
using FleshAndFear.Needs;
using FleshAndFear.Show;
using Meitou.Simulation;

namespace FleshAndFear.Tests;

/// <summary>
/// The slow moods (<see cref="Moods"/>), and that a month of rough living leaves most people level.
/// </summary>
public sealed class MoodTests
{
    static readonly Kind Bandit = new("faction:b", "Dust Bandits");

    [Fact]
    public void Moods_come_from_what_happened_and_may_be_felt_together()
    {
        var person = new Person();
        for (int k = 0; k < 12; k++) Nerves.Won(person, Bandit);
        Moods.Grieve(person);
        Moods.Maim(person);
        Assert.Equal((1, 0, 2), (Moods.Tier(person, Moods.Confidence), Moods.Tier(person, Moods.Anxiety), Moods.Tier(person, Moods.Gloom)));

        person.Stress = 90;
        for (int hour = 0; hour < 48; hour++) Moods.Pass(person, TestWorld.AllOn(), 1, 3, false, false);
        Assert.True(Moods.Tier(person, Moods.Anxiety) >= 1);
    }

    [Fact]
    public void Every_mood_fades_and_company_and_rest_help()
    {
        static Person After(bool good)
        {
            var person = new Person();
            Array.Fill(person.Moods, 60);
            for (int hour = 0; hour < 48; hour++) Moods.Pass(person, TestWorld.AllOn(), 1, 3, good, good);
            return person;
        }

        Person alone = After(false), cared = After(true);
        Assert.All(alone.Moods, mood => Assert.True(mood < 60));
        Assert.True(cared.Moods[Moods.Anxiety] < alone.Moods[Moods.Anxiety] && cared.Moods[Moods.Gloom] < alone.Moods[Moods.Gloom]);
        for (int hour = 0; hour < 24 * 22; hour++) Moods.Pass(alone, TestWorld.AllOn(), 1, 3, false, false);
        Assert.All(alone.Moods, mood => Assert.Equal(0, mood));
    }

    [Fact]
    public void Nobody_is_ever_past_calming()
    {
        var person = new Person();
        Array.Fill(person.Moods, 100);
        Assert.InRange(Moods.Calm(person), 0.35f, 0.5f);
        Assert.Equal(1, Moods.StressGain(person));
        person.Moods[Moods.Confidence] = 0;
        Assert.Equal(1.2f, Moods.StressGain(person), 0.001f);
    }

    [Fact]
    public void Off_means_none()
    {
        var person = new Person();
        Array.Fill(person.Moods, 80);
        var settings = TestWorld.AllOn();
        settings.Moods = false;
        Moods.Pass(person, settings, 1, 3, false, false);
        Assert.All(person.Moods, mood => Assert.Equal(0, mood));
    }

    [Fact]
    public void Moods_are_saved_shown_and_have_effects()
    {
        var (world, system) = TestWorld.New();
        var who = TestWorld.Put(world);
        var person = system.Book.Of(world.LastingIds.GetOrGive(who));
        (person.Moods[0], person.Moods[1], person.Moods[2]) = (80, 50, 25);
        TestWorld.MedicalOf(world, who).Hunger = 3;
        system.SlowWorld(world);
        Assert.Equal(2, NeedEffects.Moods[0].On(world, who)?.Stacks);
        Assert.Equal(1, NeedEffects.Moods[1].On(world, who)?.Stacks);
        Assert.Null(NeedEffects.Moods[2].On(world, who));

        var stream = new MemoryStream();
        system.Book.Write(stream);
        stream.Position = 0;
        var book = new PeopleBook();
        book.Read(stream);
        Assert.Equal(person.Moods, book.People.Single().Moods);

        var icons = Gauge.Of(NeedsReading.Of(person, TestWorld.AllOn())).ToList();
        Assert.Equal(["water", "heat", "stress", "confident", "anxious", "gloomy"], icons.Select(i => i.Id));
        Assert.Contains("Getting gloomy", icons[5].Tooltip, StringComparison.Ordinal);
        Assert.Equal(3, Gauge.Of(NeedsReading.Of(new Person(), TestWorld.AllOn())).Count());
    }

    /// <summary>
    /// Many lives of a month: fights, now and then a loss, a hungry or cold day. Each hour as the game runs it.
    /// </summary>
    [Theory]
    [InlineData(0.15f, 0.8f, 0.004f, 0.02f, 0.05f, 0.25f)]
    [InlineData(0.6f, 0.65f, 0.02f, 0.1f, 0.45f, 0.8f)]
    public void Most_people_stay_in_one_piece_over_a_month(float fightADay, float wins, float lossADay, float miseryADay, float least, float most)
    {
        var dice = new Random(5);
        var settings = TestWorld.AllOn();
        int felt = 0, broken = 0, samples = 0;
        var each = new int[Moods.Count];
        for (int who = 0; who < 300; who++)
        {
            var person = new Person();
            float bad = 0;
            for (int hour = 0; hour < 24 * 30; hour++)
            {
                if (dice.NextSingle() < fightADay / 24)
                {
                    person.Stress = MathF.Min(person.Stress + 45 * Moods.StressGain(person), 100);
                    // Two or so enemies each, or the one that won.
                    if (dice.NextSingle() < wins) for (int k = 0; k < 2; k++) Nerves.Won(person, Bandit);
                    else Moods.Beaten(person);
                }

                if (dice.NextSingle() < lossADay / 24) Moods.Grieve(person);
                if (dice.NextSingle() < miseryADay / 24) bad = 12;
                bad = MathF.Max(bad - 1, 0);
                bool night = hour % 24 < 8;
                person.Stress = MathF.Max(person.Stress - (night ? 15 : 10) * Moods.Calm(person), 0);
                Moods.Pass(person, settings, 1, bad > 0 ? 0.5f : 2.5f, night, company: true);
                if (hour < 24 * 10 || hour % 24 != 12) continue;

                samples++;
                for (int m = 0; m < Moods.Count; m++) if (Moods.Tier(person, m) > 0) each[m]++;
                if (Enumerable.Range(0, Moods.Count).Any(m => Moods.Tier(person, m) > 0)) felt++;
                if (Moods.Tier(person, Moods.Anxiety) == 2 || Moods.Tier(person, Moods.Gloom) == 2) broken++;
            }
        }

        Assert.True((float)felt / samples >= least && (float)felt / samples <= most, $"felt {(float)felt / samples:0.00}, broken {(float)broken / samples:0.00}, each {string.Join(" ", each.Select(n => (float)n / samples))}");
        Assert.True((float)broken / samples < 0.05f, $"broken {(float)broken / samples:0.00}");
    }
}
