using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Modding;

namespace FleshAndFear.Animations;

/// <summary>
/// Makes the game know the animation files that are there: for each slot with a file, an ANIMATION record of the slot's name and an ANIMATION_FILE
/// every people race links. A slot without a file gets nothing, and <see cref="AnimationPlayer"/> then plays nothing for it.
/// </summary>
public static class AnimationData
{
    /// <summary>
    /// The folder of the slots' folders, below the mod's. The group's packager ships items/ whole.
    /// </summary>
    public const string Folder = "items/animations";

    /// <summary>
    /// The slots that have a file, filled by <see cref="Link"/>.
    /// </summary>
    static readonly HashSet<string> Made = [];

    /// <summary>
    /// Whether the slot called <paramref name="name"/> has a file.
    /// </summary>
    public static bool Has(string name) => Made.Contains(name);

    /// <summary>
    /// Adds the records of every slot that has a file.
    /// </summary>
    public static void Link(ModDataContext context)
    {
        Made.Clear();
        var links = new List<string>();
        foreach (var slot in AnimationSlot.All)
        {
            if (Files(context.Folder, slot) is not var (male, female)) continue;

            foreach (var record in Records(slot, male, female)) context.Apply(record);
            links.Add(FileId(slot));
            Made.Add(slot.Name);
        }

        context.Log($"{links.Count} of {AnimationSlot.All.Count} animations have a file");
        if (links.Count == 0) return;

        foreach (string race in PeopleRaces(context.Data))
        {
            var files = context.Edit(race).References["animation files"] = [];
            files.AddRange(links.Select(link => new FcsReference(link, 0, 0, 0)));
        }
    }

    /// <summary>
    /// The slot's two files as the records name them; one sex's file serves both when the other is missing. Null when there is neither.
    /// </summary>
    public static (string Male, string Female)? Files(string modFolder, AnimationSlot slot)
    {
        string folder = Path.Combine(modFolder, Folder, slot.Name);
        string? male = Existing(slot.FileName(female: false));
        string? female = Existing(slot.FileName(female: true));
        return (male ?? female, female ?? male) is ({ } m, { } f) ? (m, f) : null;

        string? Existing(string file) => File.Exists(Path.Combine(folder, file)) ? $"{Folder}/{slot.Name}/{file}" : null;
    }

    /// <summary>
    /// The slot's ANIMATION and ANIMATION_FILE records.
    /// </summary>
    public static IReadOnlyList<FcsRecord> Records(AnimationSlot slot, string male, string female)
    {
        var clip = new FcsRecord { StringId = $"{slot.Name}-FleshAndFear.mod", RecordType = FcsRecordType.Animation, Name = slot.Name };
        clip.Strings["anim name"] = slot.Name;
        clip.Strings["layer"] = "all";
        clip.Bools["is action"] = true;
        clip.Bools["loop"] = slot.Loop;
        clip.Bools["disables movement"] = true;
        clip.Floats["play speed"] = 1;
        // Either hand full or empty, in or out of a fight, sneaking or not.
        foreach (string either in new[] { "has weapon L", "has weapon R", "is combat mode", "stealth mode" }) clip.Ints[either] = 2;

        var file = new FcsRecord { StringId = FileId(slot), RecordType = FcsRecordType.AnimationFile, Name = slot.Name + " file" };
        file.Filenames["male animation"] = male;
        file.Filenames["female animation"] = female;
        return [clip, file];
    }

    /// <summary>
    /// The string id of the slot's ANIMATION_FILE record.
    /// </summary>
    static string FileId(AnimationSlot slot) => $"{slot.Name}-file-FleshAndFear.mod";

    /// <summary>
    /// The races no animal is of, by string id: the files are made for a person's skeleton.
    /// </summary>
    public static IReadOnlyList<string> PeopleRaces(GameDatabase data)
    {
        var animals = data.OfType(FcsRecordType.AnimalCharacter).SelectMany(a => a.GetReferences("race")).Select(r => r.TargetStringId).ToHashSet();
        return [.. data.OfType(FcsRecordType.Race).Select(r => r.StringId).Where(id => !animals.Contains(id)).Order(StringComparer.Ordinal)];
    }
}
