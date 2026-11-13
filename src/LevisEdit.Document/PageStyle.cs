using System.Drawing;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;
using LevisEdit.Document.Converters;

namespace LevisEdit.Document;

public class PageStyle : ObservableObject
{
    private Color m_color = Color.Empty;
    private Margin m_margin = new(32.0);

    [JsonConverter(typeof(ColorJsonConverter))]
    public Color Color
    {
        get => m_color;
        set => SetProperty(ref m_color, value);
    }

    [JsonConverter(typeof(MarginJsonConverter))]
    public Margin Margin
    {
        get => m_margin;
        set => SetProperty(ref m_margin, value);
    }
}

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
