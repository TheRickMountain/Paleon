using System;
using System.Collections.Generic;

namespace Technolithic
{
    public class PlayerCommandQueue
    {
        private List<(IPlayerCommand Command, Action Succeeded)> pending = new();
        private List<(IPlayerCommand Command, Action Succeeded)> executing = new();

        public int Count => pending.Count;

        // succeeded is the player's feedback, like a sound, and is not part of the command.
        public void Enqueue(IPlayerCommand command, Action succeeded = null)
        {
            pending.Add((command, succeeded));
        }

        // Commands enqueued while these execute wait for the next call.
        public void ExecuteAll()
        {
            (pending, executing) = (executing, pending);

            foreach (var (command, succeeded) in executing)
            {
                if (command.Execute())
                {
                    succeeded?.Invoke();
                }
            }

            executing.Clear();
        }
    }
}
