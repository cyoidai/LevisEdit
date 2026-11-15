using System.ComponentModel;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LevisEdit.Document;

/// <summary>
/// This interface represents a style for a Levis document.
/// </summary>
[JsonPolymorphic]
[JsonDerivedType(typeof(TextStyle), "text")]
public interface IStyle : INotifyPropertyChanged, INotifyPropertyChanging
{
    /// <summary>
    /// When registered with a document, gets the unique identifier for this
    /// style within this document.
    /// </summary>
    public uint Id { get; set; }
    /// <summary>
    /// Gets or sets a user-defined name for this style.
    /// </summary>
    public string Name { get; set; }
    /// <summary>
    /// When registered with a document, this value is true when there exists at
    /// least one word that is currently using this style.
    /// </summary>
    public bool IsInUse { get; set; }
    /// <summary>
    /// Returns a copy of this style.
    /// </summary>
    public IStyle Copy();
}

public abstract class BaseStyle : ObservableObject, IStyle
{
    protected uint _id = 0;
    protected string _name;
    protected bool _isInUse;

    public BaseStyle()
        : this(string.Empty)
    {}

    public BaseStyle(string name)
    {
        _name = name;
        _isInUse = false;
    }

    public uint Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }
    public bool IsInUse
    {
        get => _isInUse;
        set => SetProperty(ref _isInUse, value);
    }

    public abstract IStyle Copy();
    /// <summary>Alias of <see cref="Name"/></summary>
    public override string ToString() => _name;
}
