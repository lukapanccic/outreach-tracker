namespace OutreachTracker;

/// Ponistavanje (Ctrl+Z) i poruka u statusnoj traci.
public partial class MainForm
{
    /// Snimi cijelu bazu prije izmjene - vracanje je onda jedan potez.
    private void PushUndoTracker(string label)
    {
        var before = _repo.Snapshot();
        PushUndo(label, () => _repo.Restore(before));
    }

    private void PushUndo(string label, Action restore)
    {
        _undo.Push(label, restore);
        UpdateUndoBtn();
    }

    private void UpdateUndoBtn()
    {
        if (btnUndo == null) return;
        btnUndo.Enabled = _undo.Any;
        btnUndo.Invalidate();
    }

    private void Undo()
    {
        var step = _undo.Pop();
        if (step == null) { Say(Lang.T("status.nothingToUndo")); return; }
        try
        {
            step.Value.Restore();
            Reload();
            Say(Lang.T("status.undone", step.Value.Label));
        }
        catch (Exception ex) { Nag(Lang.T("dialog.cannotUndo", ex.Message)); }
        UpdateUndoBtn();
    }

    private void Say(string msg) =>
        lblStatus.Text = "  " + msg + (_undo.Any ? Lang.T("status.undoHint") : "");
}
