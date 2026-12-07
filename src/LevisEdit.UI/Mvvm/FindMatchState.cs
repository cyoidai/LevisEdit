using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LevisEdit.Document;

namespace LevisEdit.UI.Mvvm;

public class FindMatchState : ObservableObject
{
    private readonly ObservableCollection<TextSpan> m_spans;
    private readonly ReadOnlyObservableCollection<TextSpan> m_spansView;
    private int m_currentIndex;

    public FindMatchState()
        : this([])
    {}
    public FindMatchState(IEnumerable<TextSpan> instances, int currentIndex = 0)
    {
        m_spans = new ObservableCollection<TextSpan>(instances);
        m_spansView = new(m_spans);
        CurrentIndex = currentIndex;
    }

    public TextSpan? NextInstance()
    {
        if (IsEmpty) return null;
        CurrentIndex = (m_currentIndex + 1) % m_spans.Count;
        return m_spans[m_currentIndex];
    }

    public TextSpan? PreviousInstance()
    {
        if (IsEmpty) return null;
        CurrentIndex = (m_currentIndex - 1 + m_spans.Count) % m_spans.Count;
        return m_spans[m_currentIndex];
    }

    public ReadOnlyObservableCollection<TextSpan> Spans => m_spansView;
    public int CurrentIndex
    {
        get => m_currentIndex;
        set
        {
            if (m_spans.Count > 0)
                value = Math.Clamp(value, 0, m_spans.Count - 1);
            else
                value = 0;
            SetProperty(ref m_currentIndex, value);
        }
    }
    public TextSpan CurrentSpan => m_spans[m_currentIndex];
    public int Count => m_spans.Count;
    public bool IsEmpty => m_spans.Count == 0;
}
