using Aetherfall.Client.Gfx;

namespace Aetherfall.Client.Ui;

public abstract class Screen
{
    protected App App { get; }
    protected Screen(App app) { App = app; }
    public virtual void OnEnter() { }
    public abstract void Update(float dt, InputState input);
    public abstract void Draw(Gx d);
}
