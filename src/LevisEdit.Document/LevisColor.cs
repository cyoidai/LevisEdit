using System.Drawing;
using System.Text.Json.Serialization;
using LevisEdit.Document.Converters;

namespace LevisEdit.Document;

/// <summary>
/// This class represents an invertible color. It is a simple wrapper for
/// <see cref="System.Drawing.Color"/> that adds an additional flag for color
/// inversion when a GUI requests rendering in dark theme.
/// </summary>
[JsonConverter(typeof(LevisColorJsonConverter))]
public readonly struct LevisColor
{
    private readonly Color m_color;
    private readonly bool m_invertWhenDark;

    /// <summary>
    /// Initializes an empty color that should not invert on dark theme.
    /// </summary>
    public LevisColor()
        : this(Color.Empty, invertWhenDark: false)
    {}

    /// <summary>
    /// Initializes a color that should not invert on dark theme.
    /// </summary>
    /// <param name="color"></param>
    public LevisColor(Color color)
        : this(color, invertWhenDark: false)
    {}

    public LevisColor(Color color, bool invertWhenDark)
    {
        m_color = color;
        m_invertWhenDark = invertWhenDark;
    }

    public Color Color => m_color;
    public bool InvertWhenDark => m_invertWhenDark;
    public bool IsEmpty => Color.IsEmpty;

    /// <summary>
    /// Represents an empty color that should not invert on dark theme.
    /// </summary>
    public static LevisColor Empty => new();

    public override string ToString()
        => $"({m_color},{nameof(InvertWhenDark)}: {m_invertWhenDark})";
}
