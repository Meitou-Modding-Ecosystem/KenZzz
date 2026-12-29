using Meitou.Simulation;

namespace FleshAndFear.Mind;

/// <summary>
/// Short lines people say when fear takes them or leaves them, when the weather gets to them, and about water. Display only: nothing here enters a save or the state hash.
/// </summary>
public sealed class Voice
{
    /// <summary>
    /// Ticks between two lines of one person, so nobody chatters.
    /// </summary>
    const long Quiet = 1800;

    static readonly string[] Panicking = ["No. No, no, no!", "I can't. I can't!", "Run! Just run!", "I'm not dying here!"];

    static readonly string[] Dreading = ["Not the {0} again...", "{0}. I remember what they did.", "Keep the {0} away from me."];

    static readonly string[] Overcoming = ["That's the last time I fear the {0}.", "So the {0} can bleed.", "I'm not afraid of you anymore."];

    static readonly string[] Chilling = ["It's getting cold. We need a fire.", "I can see my breath.", "I need something warmer to wear."];

    static readonly string[] Freezing = ["I can't feel my hands...", "So cold... I just want to sleep.", "We'll freeze out here."];

    static readonly string[] Heating = ["This heat is unbearable.", "Is there any shade out here?", "I'm sweating like a pack bull."];

    static readonly string[] Burning = ["Everything's spinning...", "I have to get out of this sun.", "The ground is moving..."];

    static readonly string[] Soaked = ["I'm wet to the bone.", "Great. Soaked.", "These clothes will never dry."];

    readonly Dictionary<CharacterId, long> _last = [];

    /// <summary>
    /// Someone breaks and runs.
    /// </summary>
    public void Panic(World world, CharacterId who) => Say(world, who, Panicking, "", always: true);

    /// <summary>
    /// Someone sees a kind it fears.
    /// </summary>
    public void Dread(World world, CharacterId who, string kind) => Say(world, who, Dreading, kind, always: false);

    /// <summary>
    /// Someone beat a fear.
    /// </summary>
    public void Overcome(World world, CharacterId who, string kind) => Say(world, who, Overcoming, kind, always: true);

    /// <summary>
    /// Someone's heat or wetness went past the point where it hurts.
    /// </summary>
    public void Weather(World world, CharacterId who, float heatBefore, float heat, float wetBefore, float wet)
    {
        string[]? lines = heat <= -75 && heatBefore > -75 ? Freezing : heat >= 75 && heatBefore < 75 ? Burning
            : heat <= -40 && heatBefore > -40 ? Chilling : heat >= 40 && heatBefore < 40 ? Heating
            : wet >= 60 && wetBefore < 60 ? Soaked : null;
        if (lines is not null) Say(world, who, lines, "", always: false);
    }

    /// <summary>
    /// What people say about water, drink, the dead and their frozen limbs.
    /// </summary>
    public enum Topic
    {
        /// <summary>
        /// Thirsty in acid water.
        /// </summary>
        AcidWater,

        /// <summary>
        /// The water at the fire is good now.
        /// </summary>
        Boiled,

        /// <summary>
        /// Foul water strikes.
        /// </summary>
        Sick,

        /// <summary>
        /// Giving water to someone drying out.
        /// </summary>
        Giving,

        /// <summary>
        /// A frozen limb came back.
        /// </summary>
        LimbSaved,

        /// <summary>
        /// A frozen limb is dead.
        /// </summary>
        LimbDead,

        /// <summary>
        /// Many dead lie around.
        /// </summary>
        ManyDead,

        /// <summary>
        /// A bottle emptied.
        /// </summary>
        Drunk,

        /// <summary>
        /// A mood takes hold, in the order of <see cref="Moods"/>.
        /// </summary>
        Confident,

        /// <inheritdoc cref="Confident"/>
        Anxious,

        /// <inheritdoc cref="Confident"/>
        Gloomy,

        /// <summary>
        /// A hot cup of tea, and why not: no fire, or one not long ago.
        /// </summary>
        Tea,

        /// <inheritdoc cref="Tea"/>
        TeaNeedsFire,

        /// <inheritdoc cref="Tea"/>
        TeaEnough,

        /// <summary>
        /// A wet cloth around the neck, and why not: it is not hot.
        /// </summary>
        Cooled,

        /// <inheritdoc cref="Cooled"/>
        NotHot,

        /// <summary>
        /// Tea or a cloth without water.
        /// </summary>
        NeedsWater,

        /// <summary>
        /// Comforting someone.
        /// </summary>
        Comforting,
    }

    static readonly Dictionary<Topic, string[]> About = new()
    {
        [Topic.AcidWater] = ["Drink that and it eats you from inside.", "Water everywhere, and all of it acid."],
        [Topic.Boiled] = ["That should be safe to drink now.", "Boiled. Tastes of smoke, but it won't kill me."],
        [Topic.Sick] = ["Ugh... that water was bad.", "My stomach... I should have boiled it."],
        [Topic.Giving] = ["Here. Small sips.", "Drink. Don't you die on me.", "Take mine."],
        [Topic.LimbSaved] = ["It burns... good. It's still alive.", "I can move it again."],
        [Topic.LimbDead] = ["It's gone black. I can't feel it.", "It's dead. Somebody has to take it off."],
        [Topic.ManyDead] = ["So many dead...", "What happened here?", "Let's not stay among them."],
        [Topic.Confident] = ["Let them come.", "We're getting good at this."],
        [Topic.Anxious] = ["I keep looking over my shoulder.", "I can't sleep. Something's coming."],
        [Topic.Gloomy] = ["What's the point of any of this?", "I just want to sit down for a while."],
        [Topic.Tea] = ["Hot. I can feel my hands again.", "Tea by a fire. Almost like home."],
        [Topic.TeaNeedsFire] = ["I need a fire to brew this.", "Cold tea? Not that desperate. I need a fire."],
        [Topic.TeaEnough] = ["Still warm from the last cup."],
        [Topic.Cooled] = ["Ahh... that's cool.", "Worth the water."],
        [Topic.NotHot] = ["It's not hot enough to waste water on."],
        [Topic.NeedsWater] = ["I'd need some water for that."],
        [Topic.Comforting] = ["Breathe. I'm right here.", "Look at me. We get through this.", "You're not alone in this."],
        [Topic.Drunk] = ["Ahh. That's better.", "That burns. Good.", "To those who didn't make it."],
    };

    /// <summary>
    /// The character in <paramref name="slot"/> says something about <paramref name="topic"/>.
    /// </summary>
    public void Say(World world, int slot, Topic topic) =>
        Say(world, world.Characters.IdOf(slot), About[topic], "", always: topic is not (Topic.AcidWater or Topic.ManyDead));

    void Say(World world, CharacterId who, string[] lines, string kind, bool always)
    {
        if (!always && _last.TryGetValue(who, out long last) && world.Tick - last < Quiet) return;

        _last[who] = world.Tick;
        int pick = (int)((ulong)(world.Tick + who.Slot) % (ulong)lines.Length);
        world.Bark(who, string.Format(System.Globalization.CultureInfo.InvariantCulture, lines[pick], kind));
    }
}
