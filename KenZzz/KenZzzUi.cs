using KenZzz.Bedtime;
using KenZzz.Talk;
using Meitou.Game.Ui;

namespace KenZzz;

/// <summary>
/// The mod's interface: the Sleep when tired button on the squad AI tab and the sleep text on the character panel.
/// </summary>
public sealed class KenZzzUi(SleepOptionUi option, SleepPanel panel) : IUiExtension
{
    public string Id => KenZzzMod.Id;

    public void Register(UiRegistration registration)
    {
        option.Register(registration);
        panel.Register(registration);
    }
}
