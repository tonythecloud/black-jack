using System.Collections.Generic;
using Godot;

namespace BlackjackGodot;

/// <summary>
/// Visual 2D playing card node that maps BlackJack.Core.Card to its PNG sprite,
/// renders a soft drop shadow, animates dealing from the shoe, and supports a 3D-style flip.
/// </summary>
public partial class CardView : Control
{
    private static readonly Dictionary<string, Texture2D> TextureCache = new();
    private const string CardBackPath = "res://assets/cards/Card_Back.png";

    private TextureRect _textureRect = null!;

    public override void _Ready()
    {
        _textureRect = GetNode<TextureRect>("TextureRect");
        PivotOffset = Size * 0.5f;
    }

    public void SetCard(Card? card, bool faceDown = false, bool animateDeal = false, float fanAngleDegrees = 0f)
    {
        if (_textureRect is null)
        {
            _textureRect = GetNode<TextureRect>("TextureRect");
        }

        PivotOffset = Size * 0.5f;

        string path = (faceDown || card is null)
            ? CardBackPath
            : $"res://assets/cards/{card.Suit}_{card.Rank}.png";

        _textureRect.Texture = LoadCachedTexture(path);

        if (animateDeal)
        {
            Vector2 targetPos = Position;
            float targetRot = fanAngleDegrees + (float)GD.RandRange(-1.8, 1.8);

            Position = targetPos + new Vector2(80f, -110f);
            RotationDegrees = targetRot - 12f;
            Scale = new Vector2(0.84f, 0.84f);
            Modulate = new Color(1f, 1f, 1f, 0f);

            Tween tween = CreateTween().SetParallel(true);
            tween.TweenProperty(this, "position", targetPos, 0.28f)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(this, "rotation_degrees", targetRot, 0.28f)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(this, "scale", Vector2.One, 0.26f)
                .SetTrans(Tween.TransitionType.Back)
                .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(this, "modulate:a", 1.0f, 0.16f);
        }
        else
        {
            RotationDegrees = fanAngleDegrees;
        }
    }

    public void FlipToCard(Card card)
    {
        if (_textureRect is null)
        {
            _textureRect = GetNode<TextureRect>("TextureRect");
        }

        PivotOffset = Size * 0.5f;
        string path = $"res://assets/cards/{card.Suit}_{card.Rank}.png";

        Tween tween = CreateTween();
        tween.TweenProperty(this, "scale:x", 0.0f, 0.13f)
            .SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() => _textureRect.Texture = LoadCachedTexture(path)));
        tween.TweenProperty(this, "scale:x", 1.0f, 0.16f)
            .SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);
    }

    private static Texture2D LoadCachedTexture(string resourcePath)
    {
        if (TextureCache.TryGetValue(resourcePath, out Texture2D? cached))
        {
            return cached;
        }

        Texture2D loaded = ResourceLoader.Load<Texture2D>(resourcePath);
        TextureCache[resourcePath] = loaded;
        return loaded;
    }
}
