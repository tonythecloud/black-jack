using System.Collections.Generic;
using Godot;

namespace BlackjackGodot;

/// <summary>
/// Visual 2D playing card node that maps BlackJack.Core.Card to its PNG sprite
/// and animates dealing onto the table.
/// </summary>
public partial class CardView : Control
{
    private static readonly Dictionary<string, Texture2D> TextureCache = new();
    private const string CardBackPath = "res://assets/cards/Card_Back.png";

    private TextureRect _textureRect = null!;

    public override void _Ready()
    {
        _textureRect = GetNode<TextureRect>("TextureRect");
    }

    public void SetCard(Card? card, bool faceDown = false, bool animateDeal = false)
    {
        if (_textureRect is null)
        {
            _textureRect = GetNode<TextureRect>("TextureRect");
        }

        string path = (faceDown || card is null)
            ? CardBackPath
            : $"res://assets/cards/{card.Suit}_{card.Rank}.png";

        _textureRect.Texture = LoadCachedTexture(path);

        if (animateDeal)
        {
            Vector2 targetPos = Position;
            Position = targetPos + new Vector2(0, -28);
            Modulate = new Color(1f, 1f, 1f, 0f);

            Tween tween = CreateTween();
            tween.SetParallel(true);
            tween.TweenProperty(this, "position", targetPos, 0.22f)
                .SetTrans(Tween.TransitionType.Cubic)
                .SetEase(Tween.EaseType.Out);
            tween.TweenProperty(this, "modulate:a", 1.0f, 0.18f);
        }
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
