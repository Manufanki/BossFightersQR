// A part of the fight HUD. Listens to the GameSession of the fight.
public abstract class HudView : UiView
{
    protected GameSession Session { get; }

    // For everything the players do.
    protected IFightControl Control { get; }

    protected HudView(GameSession session, IFightControl control = null)
    {
        Session = session;
        Control = control ?? new LocalFightControl(session);
    }

    // Whether the players at this screen answer the question or make the choice that is open.
    protected bool MayDecide => Control.Controls(Session.Dialogs.DecidingHero);
}
