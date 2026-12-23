using Microsoft.Xna.Framework.Graphics;

namespace GloomAndGlitter2.Scenes;

/// <summary>A full-screen game mode (title, gameplay, credits). Draws into <see cref="GlitterGame.Final"/>.</summary>
public abstract class Scene
{
    protected Scene(GlitterGame game) => Game = game;

    public GlitterGame Game { get; }

    public abstract void Update(float dt);

    public abstract void Draw(SpriteBatch sb);
}

/// <summary>A modal layer on top of gameplay (dialogue, menus). Returns false from Update when finished.</summary>
public interface IOverlay
{
    bool Update(float dt);
    void Draw(SpriteBatch sb);

    /// <summary>True if the world should keep simulating underneath (e.g. toast messages).</summary>
    bool PausesWorld => true;
}
