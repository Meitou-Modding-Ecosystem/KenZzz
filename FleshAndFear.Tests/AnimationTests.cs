using System.Text.Json;
using FleshAndFear.Animations;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Modding;

namespace FleshAndFear.Tests;

/// <summary>
/// The animation slots: a file dropped in its folder is all it takes.
/// </summary>
public sealed class AnimationTests
{
    static FcsRecord New(string id, FcsRecordType type) => new() { StringId = id, RecordType = type, Name = id };

    [Fact]
    public void Every_slot_has_its_folder_with_a_brief()
    {
        foreach (var slot in AnimationSlot.All)
            Assert.True(File.Exists(Path.Combine(Repo(), "FleshAndFear", AnimationData.Folder, slot.Name, "brief.txt")), slot.Name);
    }

    [Fact]
    public void A_dropped_file_is_found_and_serves_both_sexes()
    {
        string mod = Directory.CreateTempSubdirectory("flesh-and-fear-").FullName;
        try
        {
            var slot = AnimationSlot.Named("ff_vomit");
            Assert.Null(AnimationData.Files(mod, slot));

            string folder = Directory.CreateDirectory(Path.Combine(mod, AnimationData.Folder, slot.Name)).FullName;
            File.WriteAllText(Path.Combine(folder, "ff_vomit_female.skeleton"), "");
            var files = AnimationData.Files(mod, slot)!.Value;
            Assert.Equal(files.Female, files.Male);

            File.WriteAllText(Path.Combine(folder, "ff_vomit_male.skeleton"), "");
            files = AnimationData.Files(mod, slot)!.Value;
            Assert.EndsWith("ff_vomit_male.skeleton", files.Male);
            Assert.EndsWith("ff_vomit_female.skeleton", files.Female);
        }
        finally
        {
            Directory.Delete(mod, recursive: true);
        }
    }

    [Fact]
    public void The_game_reads_the_records_and_links_the_file()
    {
        var slot = AnimationSlot.Named("ff_shiver");
        var race = New("race", FcsRecordType.Race);
        race.References["animation files"] = [new FcsReference(AnimationData.Records(slot, "a/m.skeleton", "a/f.skeleton")[1].StringId, 0, 0, 0)];
        var file = new FcsFile();
        file.Records.Add(race);
        foreach (var record in AnimationData.Records(slot, "a/m.skeleton", "a/f.skeleton")) file.Records.Add(record);
        var db = new GameDatabase();
        db.Apply(file, "FleshAndFear.mod");

        Assert.Empty(db.Issues);
        Assert.Equal(["a/f.skeleton"], AnimationFiles.Of(db, db.Find("race")!, null, female: true));
        var clip = AnimationDefinition.From(db.OfType(FcsRecordType.Animation).Single());
        Assert.Equal(("ff_shiver", "ff_shiver", true, 1f), (clip.Name, clip.Clip, clip.Loop, clip.PlaySpeed));
    }

    [Fact]
    public void Animals_races_are_left_out()
    {
        var animal = New("goat", FcsRecordType.AnimalCharacter);
        animal.References["race"] = [new FcsReference("goat race", 0, 0, 0)];
        var file = new FcsFile();
        file.Records.AddRange([New("human", FcsRecordType.Race), New("goat race", FcsRecordType.Race), animal]);
        var db = new GameDatabase();
        db.Apply(file, "a.mod");

        Assert.Equal(["human"], AnimationData.PeopleRaces(db));
    }

    [Fact]
    public void Without_a_file_nothing_plays()
    {
        var (world, _) = TestWorld.New();
        var cold = world.Characters.Cold(TestWorld.Put(world).Slot)!;

        Assert.False(AnimationPlayer.Play(world, cold, AnimationSlot.Named("ff_vomit")));
        Assert.Null(cold.ModClip);
    }

    [Fact]
    public void The_manifest_names_the_entry_and_its_id()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo(), "FleshAndFear", "meitou.json")));
        var entry = typeof(FleshAndFearMod).Assembly.GetType(manifest.RootElement.GetProperty("entry").GetString()!);

        Assert.True(typeof(IMod).IsAssignableFrom(entry));
        Assert.Equal(FleshAndFearMod.Id, manifest.RootElement.GetProperty("id").GetString());
    }

    /// <summary>
    /// The repository: the folder above the test output that has KenZzz.slnx.
    /// </summary>
    static string Repo()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir.FullName, "KenZzz.slnx"))) dir = dir.Parent!;
        return dir.FullName;
    }
}
