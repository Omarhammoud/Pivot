using System;
using System.Linq;
using NUnit.Framework;
using Pivot.Core;

namespace Pivot.Tests
{
    public class PlayTests
    {
        static Puzzle Make(int size, Difficulty d, ulong seed = 5) => new PuzzleGenerator().Generate(new PuzzleSpec(size, d), seed);
        static int FirstEmpty(GameSession s) => Array.IndexOf(s.Cells, 0);

        [Test] public void Place_replace_erase_undo_redo()
        {
            var s = new GameSession(Make(4, Difficulty.Easy)); int c = FirstEmpty(s);
            Assert.IsTrue(s.Place(c, 1)); Assert.IsTrue(s.Place(c, 4)); Assert.AreEqual(4, s.Cells[c]);
            Assert.AreEqual(c, s.Undo()); Assert.AreEqual(1, s.Cells[c]);
            Assert.AreEqual(c, s.Redo()); Assert.AreEqual(4, s.Cells[c]);
            Assert.IsTrue(s.Erase(c)); Assert.AreEqual(0, s.Cells[c]); Assert.IsFalse(s.Erase(c));
            s.Undo(); s.Undo(); s.Undo(); Assert.AreEqual(0, s.Cells[c]); Assert.IsFalse(s.CanUndo); Assert.AreEqual(-1, s.Undo());
            s.Place(c, 2); Assert.IsFalse(s.CanRedo, "a new move clears redo");
            s.Place(c, 2); Assert.AreEqual(0, s.Cells[c], "the same number again erases");
        }

        [Test] public void Given_cells_cannot_change()
        {
            var s = new GameSession(Make(4, Difficulty.Easy)); int g = Array.FindIndex(s.Cells, v => v != 0);
            Assert.IsFalse(s.Place(g, 1)); Assert.IsFalse(s.Erase(g)); Assert.IsFalse(s.ToggleNote(g, 1));
            Assert.IsFalse(s.Place(-1, 1)); Assert.IsFalse(s.Place(FirstEmpty(s), 6));
        }

        [Test] public void Pencil_marks_toggle_and_come_back_after_undo()
        {
            var s = new GameSession(Make(4, Difficulty.Easy)); int c = FirstEmpty(s);
            s.ToggleNote(c, 1); s.ToggleNote(c, 3); s.ToggleNote(c, 1); Assert.AreEqual(1 << 3, s.Notes[c]);
            s.Place(c, 2); Assert.AreEqual(0, s.Notes[c]); Assert.IsFalse(s.ToggleNote(c, 1));
            s.Undo(); Assert.AreEqual(1 << 3, s.Notes[c]);
        }

        [Test] public void Filling_in_the_solution_completes_and_locks_the_board()
        {
            var s = new GameSession(Make(6, Difficulty.Hard));
            for (int i = 0; i < s.Cells.Length; i++) if (!s.IsGiven(i)) { Assert.IsFalse(s.IsComplete); s.Place(i, s.Puzzle.Solution[i]); }
            Assert.IsTrue(s.IsComplete); Assert.IsFalse(s.CanUndo); Assert.IsEmpty(s.Mistakes()); Assert.IsNull(s.FindHint());
        }

        [Test] public void Restore_accepts_its_own_board_and_rejects_others()
        {
            Puzzle p = Make(5, Difficulty.Medium); var a = new GameSession(p); a.Place(FirstEmpty(a), 2);
            var b = new GameSession(p); Assert.IsTrue(b.Restore(a.Cells, a.Notes, 12, 1, new[] { 3 }));
            Assert.AreEqual(a.Cells, b.Cells); Assert.AreEqual(12, b.Seconds); Assert.IsTrue(b.Revealed.Contains(3));
            Assert.IsFalse(b.Restore(new int[25], new int[25], 0, 0, null)); Assert.IsFalse(b.Restore(new int[16], new int[16], 0, 0, null));
            Assert.IsFalse(b.Restore(null, null, 0, 0, null));
        }

        /// <summary>Following hints alone finishes every kind of puzzle, and every hint is right and explained.</summary>
        [Test] public void Hints_alone_solve_puzzles_without_touching_the_board([Values(4, 5, 6)] int size, [Values] Difficulty d)
        {
            for (ulong seed = 1; seed <= 5; seed++)
            {
                var s = new GameSession(Make(size, d, seed)); int guard = 0;
                while (!s.IsComplete)
                {
                    var before = (int[])s.Cells.Clone();
                    Hint h = s.FindHint();
                    Assert.AreEqual(before, s.Cells);
                    Assert.AreEqual(0, s.Cells[h.Cell]); Assert.AreEqual(s.Puzzle.Solution[h.Cell], h.Value);
                    Assert.IsNotEmpty(h.Direction); Assert.IsNotEmpty(h.Deduction); CollectionAssert.Contains(h.Relevant, h.Cell);
                    StringAssert.DoesNotContain(" anything", h.Deduction);
                    s.Place(h.Cell, h.Value); Assert.Less(guard++, 40);
                }
            }
        }

        [Test] public void Hint_points_at_a_mistake_first()
        {
            var s = new GameSession(Make(5, Difficulty.Medium)); int c = FirstEmpty(s);
            s.Place(c, s.Puzzle.Solution[c] % 5 + 1);
            Hint h = s.FindHint();
            Assert.IsTrue(h.IsMistake); Assert.AreEqual(c, h.Cell); Assert.AreEqual(s.Puzzle.Solution[c], h.Value);
            Assert.AreEqual(new[] { c }, s.Mistakes().ToArray());
        }

        [Test] public void Streak_counts_days_in_a_row()
        {
            var p = new Profile(); var day = new DateTime(2027, 3, 1); Puzzle z = Make(4, Difficulty.Easy);
            void Play(DateTime d) => p.Record(GameMode.Daily, z, 60, 0, d, DailyPuzzle.Key(d));
            Assert.AreEqual(0, p.Streak(day));
            Play(day.AddDays(-2)); Play(day.AddDays(-1));
            Assert.AreEqual(2, p.Streak(day), "today is not lost yet"); Play(day); Assert.AreEqual(3, p.Streak(day));
            Assert.AreEqual(3, p.Streak(day.AddDays(1))); Assert.AreEqual(0, p.Streak(day.AddDays(2)));
            Play(day.AddDays(3)); Assert.AreEqual(1, p.Streak(day.AddDays(3))); Assert.AreEqual(3, p.BestStreak);
            Play(day); Assert.AreEqual(4, p.Daily.Count, "a day counts once"); Assert.AreEqual(4, p.TotalSolved);
        }

        [Test] public void Best_times_need_an_unaided_solve()
        {
            var p = new Profile(); Puzzle z = Make(4, Difficulty.Easy); int slot = Profile.Slot(4, Difficulty.Easy); var d = new DateTime(2027, 1, 1);
            p.EndlessRung = 0;
            p.Record(GameMode.Endless, z, 10, 1, d); Assert.AreEqual(0, p.Best[slot]);
            Assert.IsFalse(p.Record(GameMode.Endless, z, 50, 0, d).NewBest); Assert.IsTrue(p.Record(GameMode.Endless, z, 40, 0, d).NewBest);
            p.Record(GameMode.Endless, z, 45, 0, d); Assert.AreEqual(40, p.Best[slot]); Assert.AreEqual(4, p.EndlessRung);
        }

        [Test] public void Chapters_open_after_seven_levels()
        {
            var p = new Profile(); var d = new DateTime(2027, 1, 1); Puzzle z = Make(4, Difficulty.Easy);
            Assert.IsTrue(p.IsChapterOpen(0)); Assert.IsFalse(p.IsChapterOpen(1)); Assert.AreEqual(0, p.NextLevel());
            for (int i = 0; i < 7; i++) p.Record(GameMode.Campaign, z, 30, 0, d, null, i);
            Assert.IsTrue(p.IsChapterOpen(1)); Assert.AreEqual(7, p.NextLevel());
            for (int i = 7; i < 10; i++) p.Record(GameMode.Campaign, z, 30, 0, d, null, i);
            CollectionAssert.Contains(p.Achievements, "chapter"); Assert.AreEqual(10, p.NextLevel());
        }

        [Test] public void Every_campaign_level_and_endless_rung_generates()
        {
            for (int i = 0; i < Campaign.LevelCount; i++)
            {
                Puzzle p = new PuzzleGenerator().Generate(Campaign.Spec(i), Campaign.Seed(i));
                Assert.GreaterOrEqual(p.ClueCount, Campaign.Spec(i).MinClues, $"level {i}");
            }
            foreach (PuzzleSpec r in EndlessLadder.Rungs) Assert.IsNotNull(new PuzzleGenerator().Generate(r, 3));
        }

        [Test] public void Dailies_differ_from_day_to_day_and_share_text_hides_numbers()
        {
            var day = new DateTime(2027, 1, 4);
            var texts = Enumerable.Range(0, 28).Select(i => day.AddDays(i)).Select(d => string.Join("", new PuzzleGenerator().Generate(DailyPuzzle.Spec(d), DailyPuzzle.Seed(d)).Givens));
            Assert.AreEqual(28, texts.Distinct().Count());
            Puzzle p = new PuzzleGenerator().Generate(DailyPuzzle.Spec(day), DailyPuzzle.Seed(day));
            string[] lines = DailyPuzzle.Share(day, p, 125, 0, 4, null).Split('\n');
            Assert.AreEqual("PIVOT 2027-01-04", lines[0]); Assert.AreEqual("Easy 5×5 in 2:05, no hints, 4 day streak", lines[1]);
            Assert.AreEqual(5, lines.Length - 2); Assert.IsFalse(lines.Skip(2).Any(l => l.Any(char.IsDigit)));
        }

        [Test] public void Tutorial_board_is_a_real_puzzle_and_every_lesson_is_forced()
        {
            var solver = new ConstraintSolver(RuleSet.Standard, CellGrid.Of(Tutorial.Size));
            Assert.AreEqual(1, solver.CountSolutions(Tutorial.Start, 2, out int[] only)); Assert.AreEqual(Tutorial.Solution, only);
            for (int i = 0; i < only.Length; i++) Assert.IsTrue(Tutorial.Start[i] == 0 || Tutorial.Start[i] == only[i]);
            var t = new Tutorial();
            while (!t.IsLast)
            {
                if (t.CanAdvance) { t.Advance(); continue; }
                if (t.Step.Cell == TutorialStep.Alone) { t.Select(Array.FindIndex(t.Cells, c => c == 0)); }
                int cell = t.Selected, at = t.Index;
                for (int v = 1; v <= 5; v++)
                {
                    if (v == Tutorial.Solution[cell]) continue;
                    Assert.IsFalse(t.Enter(v)); Assert.AreEqual(at, t.Index); Assert.IsNotEmpty(t.Reply);
                    // A wrong number always breaks something the player can see.
                    Assert.IsTrue(PuzzleValidator.HasContradiction(RuleSet.Standard, CellGrid.Of(Tutorial.Size), t.Cells), $"step {at}, {v}");
                }
                Assert.IsTrue(t.Enter(Tutorial.Solution[cell]));
            }
            Assert.AreEqual(Tutorial.Solution, t.Cells);
        }

        [Test] public void A_number_with_a_spot_left_is_never_called_finished([Values(4, 5, 6)] int size, [Values] Difficulty d)
        {
            for (ulong seed = 1; seed <= 5; seed++)
            {
                var s = new GameSession(Make(size, d, seed)); int finished = 0;
                for (int next = FirstEmpty(s); next >= 0; next = FirstEmpty(s))
                {
                    int[] before = (int[])s.Cells.Clone(); int spots = s.NumbersWithASpot();
                    for (int i = 0; i < s.Cells.Length; i++) if (s.Cells[i] == 0) Assert.AreNotEqual(0, spots & 1 << s.Puzzle.Solution[i], $"seed {seed}, cell {i}");
                    for (int v = 1; v <= 5; v++)
                    {
                        if ((spots & 1 << v) != 0) continue;
                        finished++;
                        for (int i = 0; i < s.Cells.Length; i++)
                        {
                            if (s.Cells[i] != 0) continue;
                            int[] tried = (int[])s.Cells.Clone(); tried[i] = v;
                            Assert.IsTrue(PuzzleValidator.HasContradiction(RuleSet.Standard, s.Grid, tried), "a finished number breaks the rule everywhere");
                        }
                    }
                    Assert.AreEqual(before, s.Cells, "looking must not change the board");
                    s.Place(next, s.Puzzle.Solution[next]);
                }
                Assert.Greater(finished, 0); Assert.AreEqual(~0, s.NumbersWithASpot());
            }
        }

        [Test] public void Still_possible_follows_the_board_and_not_the_answer()
        {
            int Possible(string board, int cell) => PuzzleValidator.StillPossible(RuleSet.Standard, CellGrid.Of(4), Puzzle.Parse(board), cell);
            Assert.AreEqual(1 << 1 | 1 << 2 | 1 << 4 | 1 << 5, Possible(".... .... .... ....", 0), "a corner is never 3");
            Assert.AreEqual(1 << 2, Possible("23.1 ..54 45.. .234", 2), "the corner 1 only links to a 2");
            Assert.AreEqual(1 << 2, Possible("23.1 ..54 45.. .234", 5), "the edge 3 needs a 2 or 4 here, and a 4 would have three links");
            Assert.AreEqual(1 << 2, Possible("1.1. 5... .... ....", 1), "the corner 1 has no other way to get its link");
            // A wrong 1 above an edge cell changes what fits below it.
            Assert.AreNotEqual(Possible("2... .... .... ....", 1), Possible("5... .... .... ....", 1));
        }

        [Test] public void Repair_fixes_missing_parts()
        {
            var p = new Profile { Settings = null, Daily = null, History = null, Levels = new int[3], Best = null, Saves = null, Achievements = null, EndlessRung = 99 };
            p.Repair();
            Assert.AreEqual(60, p.Levels.Length); Assert.AreEqual(3, p.Saves.Length); Assert.AreEqual(12, p.Best.Length); Assert.AreEqual(-1, p.EndlessRung);
            Assert.AreEqual(0, p.Streak(new DateTime(2027, 1, 1)));
        }
    }
}
