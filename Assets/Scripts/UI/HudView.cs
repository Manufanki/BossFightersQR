// A part of the fight HUD. Listens to the GameSession of the fight.
public abstract class HudView : UiView
{
    protected GameSession Session { get; }

    protected HudView(GameSession session)
    {
        Session = session;
    }
}
