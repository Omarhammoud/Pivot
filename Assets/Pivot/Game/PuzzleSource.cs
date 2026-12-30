using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Pivot.Core;

namespace Pivot.Game
{
    /// <summary>Makes puzzles off the main thread and keeps likely next ones ready.</summary>
    public sealed class PuzzleSource
    {
        readonly RuleSet _rules;
        readonly Dictionary<string, Task<Puzzle>> _tasks = new Dictionary<string, Task<Puzzle>>();
        Task<Puzzle> _wanted;
        Action<Puzzle> _done;
        public PuzzleSource(RuleSet rules) { _rules = rules; }
        public bool IsBusy => _wanted != null;

        public void Prepare(PuzzleSpec spec, ulong seed)
        {
            if (_tasks.Count > 8) _tasks.Clear();
            string key = $"{spec.Size}/{spec.Difficulty}/{spec.MinClues}/{seed}";
            if (_tasks.ContainsKey(key)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            _tasks[key] = Task.FromResult(new PuzzleGenerator(_rules).Generate(spec, seed)); // browsers have no threads
#else
            _tasks[key] = Task.Run(() => new PuzzleGenerator(_rules).Generate(spec, seed));
#endif
        }

        public void Get(PuzzleSpec spec, ulong seed, Action<Puzzle> done)
        {
            Prepare(spec, seed);
            _wanted = _tasks[$"{spec.Size}/{spec.Difficulty}/{spec.MinClues}/{seed}"];
            _done = done;
            Poll();
        }

        /// <summary>Call every frame. Delivers on the main thread.</summary>
        public void Poll()
        {
            if (_wanted == null || !_wanted.IsCompleted) return;
            Task<Puzzle> ready = _wanted; Action<Puzzle> done = _done;
            _wanted = null; _done = null;
            done(ready.Result);
        }
    }
}
