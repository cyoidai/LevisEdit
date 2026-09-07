using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LevisEdit.Document;

namespace LevisEdit.Shell.Core;

/// <summary>
/// This class is responsible for managing all opened documents.
/// </summary>
public class DocumentManager
{
    private readonly List<LevisDocument> m_documents = new();

    public DocumentManager()
    {}

    public LevisDocument Create(string path)
    {
        LevisDocument document = new LevisDocument();
        m_documents.Add(document);
        DocumentOpened?.Invoke(this, document);
        return document;
    }

    public LevisDocument Open(string path)
    {
        throw new NotImplementedException();
    }

    public void Close(LevisDocument document)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// This value is true if there exists at least one document that is dirty,
    /// otherwise false.
    /// </summary>
    public bool HasUnsavedWork
    {
        get
        {
            foreach (LevisDocument document in m_documents)
                if (document.IsDirty)
                    return true;
            return false;
        }
    }

    /// <summary>
    /// Gets a collection of opened documents managed by this document manager.
    /// </summary>
    public ReadOnlyCollection<LevisDocument> Documents => m_documents.AsReadOnly();
    /// <summary>
    /// This event is invoked when a new document is created or an existing
    /// document is opened. The document that was either created or opened is
    /// passed.
    /// </summary>
    public event EventHandler<LevisDocument>? DocumentOpened;
    /// <summary>
    /// This event is invoked when a document managed by this instance is dropped
    /// from its internal state. For instance, by calling
    /// <see cref="Close"/>. The document that was dropped is passed.
    /// </summary>
    public event EventHandler<LevisDocument>? DocumentClosed;
    /// <summary>
    /// This event is invoked when an already opened document is opened again.
    /// This event should be handled via the UI calling for the document to be
    /// refocused.
    /// </summary>
    public event EventHandler<LevisDocument>? DocumentRefocused;
}
