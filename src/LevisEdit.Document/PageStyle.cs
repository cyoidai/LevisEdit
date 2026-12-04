using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;
using LevisEdit.Document.Converters;

namespace LevisEdit.Document;

/// <summary>
/// Contains document-wide styling for a <see cref="LevisDocument"/>.
/// <para>
/// This implementation does not conform to <see cref="IStyle"/> since it cannot
/// be applied to <see cref="IWord"/>s and does not participate in the way
/// document style management works.
/// </para>
/// </summary>
public class PageStyle : ObservableObject
{
    private LevisColor m_color = LevisColor.Empty;
    private Margin m_margin = new(32.0);

    /// <summary>Gets or sets the document background color.</summary>
    public LevisColor Color
    {
        get => m_color;
        set => SetProperty(ref m_color, value);
    }

    /// <summary>Gets or sets the page margins.</summary>
    public Margin Margin
    {
        get => m_margin;
        set => SetProperty(ref m_margin, value);
    }
}

[JsonConverter(typeof(MarginJsonConverter))]
public readonly struct Margin
{
    private readonly double m_top;
    private readonly double m_bottom;
    private readonly double m_left;
    private readonly double m_right;

    public Margin(double uniformLength)
    {
        m_top = uniformLength;
        m_bottom = uniformLength;
        m_left = uniformLength;
        m_right = uniformLength;
    }

    public Margin(double top, double bottom, double left, double right)
    {
        m_top = top;
        m_bottom = bottom;
        m_left = left;
        m_right = right;
    }

    public double Top => m_top;
    public double Bottom => m_bottom;
    public double Left => m_left;
    public double Right => m_right;
}
