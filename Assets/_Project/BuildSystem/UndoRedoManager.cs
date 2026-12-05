using System.Collections.Generic;
using ITGI.Core;

namespace ITGI.BuildSystem
{
    public interface IBuildCommand
    {
        string Description { get; }
        void Execute();
        void Undo();
    }

    /// <summary>
    /// Command-pattern Undo/Redo history manager for Build Mode edits.
    /// </summary>
    public class UndoRedoManager
    {
        private readonly List<IBuildCommand> undoStack = new List<IBuildCommand>();
        private readonly Stack<IBuildCommand> redoStack = new Stack<IBuildCommand>();
        private readonly int maxHistory;

        public UndoRedoManager(int maxHistorySize = 100)
        {
            maxHistory = maxHistorySize > 0 ? maxHistorySize : 100;
        }

        public bool CanUndo => undoStack.Count > 0;
        public bool CanRedo => redoStack.Count > 0;
        public int UndoCount => undoStack.Count;
        public int RedoCount => redoStack.Count;

        public void ExecuteCommand(IBuildCommand command)
        {
            if (command == null)
            {
                return;
            }

            command.Execute();
            undoStack.Add(command);
            if (undoStack.Count > maxHistory)
            {
                undoStack.RemoveAt(0);
            }

            redoStack.Clear();
            PublishState();
        }

        public bool Undo()
        {
            if (undoStack.Count == 0)
            {
                return false;
            }

            int lastIndex = undoStack.Count - 1;
            IBuildCommand command = undoStack[lastIndex];
            undoStack.RemoveAt(lastIndex);

            command.Undo();
            redoStack.Push(command);
            PublishState();
            return true;
        }

        public bool Redo()
        {
            if (redoStack.Count == 0)
            {
                return false;
            }

            IBuildCommand command = redoStack.Pop();
            command.Execute();
            undoStack.Add(command);
            PublishState();
            return true;
        }

        public void Clear()
        {
            undoStack.Clear();
            redoStack.Clear();
            PublishState();
        }

        private void PublishState()
        {
            EventBus.Publish(new UndoRedoStateChangedEvent(CanUndo, CanRedo, UndoCount, RedoCount));
        }
    }
}
