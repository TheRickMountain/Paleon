using System;
using System.Collections.Generic;

namespace Technolithic
{
    public class PlayerCommandQueue
    {
        private List<(IPlayerCommand Command, Action Succeeded)> pending = new();
        private List<(IPlayerCommand Command, Action Succeeded)> executing = new();
        private readonly List<Action> feedback = new();

        public int Count => pending.Count;

        // succeeded is the player's feedback, like a sound or a panel showing the new state.
        // It is not part of the command and runs in RunFeedback, outside the simulation.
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
                if (command.Execute() && succeeded != null)
                {
                    feedback.Add(succeeded);
                }
            }

            executing.Clear();
        }

        public void RunFeedback()
        {
            foreach (Action action in feedback)
            {
                action();
            }

            feedback.Clear();
        }
    }
}
