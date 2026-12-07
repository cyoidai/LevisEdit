using System;
using System.IO;
using LevisEdit.Document;
using LevisEdit.Document.Converters;

namespace LevisEdit.Shell.Core;

/// <summary>
/// This class is responsible for managing the currently open document for the
/// application. It is merely a fancy wrapper for a <see cref="LevisDocument"/>.
/// </summary>
public class DocumentManager : IDisposable
{
    private LevisDocument? m_document = null;

    public DocumentManager()
    {}

    /// <summary>
    /// Creates a new document. If an existing document is open, this action
    /// will drop the existing document, however, the old document can be
    /// accessed through <see cref="DocumentClosed"/>.
    /// </summary>
    /// <param name="factory">
    /// If not null, this will be used to for document creation instead of the
    /// default document constructor.
    /// </param>
    /// <returns>The newly created document.</returns>
    public LevisDocument Create(Func<LevisDocument>? factory = null)
    {
        if (m_document is not null)
            Close();
        LevisDocument document = factory is null
            ? new(includeDefaultStyles: true)
            : factory();
        m_document = document;
        DocumentOpened?.Invoke(this, document);
        return document;
    }

    /// <summary>
    /// Opens an existing document. This action will drop the existing document,
    /// if any. If the path supplied matches that of the existing document,
    /// the existing document is simply returned.
    /// </summary>
    /// <param name="path">Path to the document on disk</param>
    /// <returns>The new or existing document.</returns>
    public LevisDocument Open(string path)
    {
        string fullPath = Path.GetFullPath(path);
        // return the existing document if the same one is opened
        if (m_document is not null)
            if (!m_document.IsTemporary && m_document.Path == fullPath)
                return m_document;
        Close();
        if (path.EndsWith(".txt"))
            m_document = PlaintextToLevisDocumentConverter.Read(path);
        else
            m_document = LevisDocument.Read(path);
        DocumentOpened?.Invoke(this, m_document);
        return m_document;
    }

    /// <summary>
    /// Closes the current document, if any.
    /// </summary>
    public void Close()
    {
        if (m_document is null)
            return;
        LevisDocument document = m_document;
        document.Dispose();
        m_document = null;
        DocumentClosed?.Invoke(this, document);
    }

    /// <summary>
    /// Gets the current document. Returns null if no document is open.
    /// </summary>
    public LevisDocument? Document => m_document;
    /// <summary>
    /// Returns whether or not a document is open.
    /// </summary>
    public bool IsOpen => m_document is not null;
    /// <summary>
    /// Returns whether or not the current document is dirty. If there is no
    /// currently open document, this simply returns false.
    /// </summary>
    public bool HasUnsavedWork => m_document?.IsDirty ?? false;
    /// <summary>
    /// This event is invoked when a new document is created or an existing
    /// document is opened. The document that was either created or opened is
    /// passed.
    /// </summary>
    public event EventHandler<LevisDocument>? DocumentOpened;
    /// <summary>
    /// This event is invoked when the document managed by this instance is
    /// dropped from its internal state.
    /// </summary>
    public event EventHandler<LevisDocument>? DocumentClosed;

    public void Dispose()
    {
        Close();
    }
}
