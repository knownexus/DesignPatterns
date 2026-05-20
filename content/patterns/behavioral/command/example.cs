// ====================================================
// COMMAND with UNDO — Text editor
// ====================================================
public interface ICommand
{
    void Execute();
    void Undo();
    string Description { get; }
}

// The receiver
public sealed class Document
{
    private readonly StringBuilder _content = new();
    public string Content => _content.ToString();

    public void Insert(int pos, string text) => _content.Insert(pos, text);
    public void Delete(int pos, int length)  => _content.Remove(pos, length);
}

// Concrete command — stores everything needed to execute AND undo
public sealed class InsertTextCommand : ICommand
{
    private readonly Document _doc;
    private readonly int      _position;
    private readonly string   _text;

    public string Description => $"Insert '{_text}' at {_position}";

    public InsertTextCommand(Document doc, int position, string text)
        => (_doc, _position, _text) = (doc, position, text);

    public void Execute() => _doc.Insert(_position, _text);
    public void Undo()    => _doc.Delete(_position, _text.Length);
}

public sealed class DeleteTextCommand : ICommand
{
    private readonly Document _doc;
    private readonly int      _position;
    private readonly int      _length;
    private string            _deleted = string.Empty; // captured during Execute

    public string Description => $"Delete {_length} chars at {_position}";

    public DeleteTextCommand(Document doc, int position, int length)
        => (_doc, _position, _length) = (doc, position, length);

    public void Execute()
    {
        _deleted = _doc.Content.Substring(_position, _length);
        _doc.Delete(_position, _length);
    }

    public void Undo() => _doc.Insert(_position, _deleted);
}

// Invoker — manages undo/redo
public sealed class TextEditor
{
    private readonly Stack<ICommand> _undoStack = new();
    private readonly Stack<ICommand> _redoStack = new();
    private readonly Document        _doc       = new();

    public string Content => _doc.Content;

    public void Execute(ICommand cmd)
    {
        cmd.Execute();
        _undoStack.Push(cmd);
        _redoStack.Clear(); // new action clears redo
    }

    public void Undo()
    {
        if (!_undoStack.TryPop(out var cmd)) return;
        cmd.Undo();
        _redoStack.Push(cmd);
    }

    public void Redo()
    {
        if (!_redoStack.TryPop(out var cmd)) return;
        cmd.Execute();
        _undoStack.Push(cmd);
    }

    public string GetHistory() =>
        string.Join("
", _undoStack.Reverse().Select(c => $"  + {c.Description}"));
}

// Usage
var editor = new TextEditor();
editor.Execute(new InsertTextCommand(/* doc */ null!, 0, "Hello, World!"));
editor.Execute(new InsertTextCommand(/* doc */ null!, 13, " How are you?"));
editor.Undo(); // removes " How are you?"
editor.Redo(); // re-adds " How are you?"