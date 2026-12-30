using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Pivot.Core;

namespace Pivot.Tests
{
    public class EngineTests
    {
        static readonly RuleSet Rules = RuleSet.Standard;

        /// <summary>Written out separately from the engine on purpose, so one bug cannot hide in both.</summary>
        static bool ObeysRule(int[] b, int size)
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int v = b[y * size + x], links = 0;
                    if (v < 1 || v > 5) return false;
                    if (x > 0 && Math.Abs(b[y * size + x - 1] - v) == 1) links++;
                    if (x < size - 1 && Math.Abs(b[y * size + x + 1] - v) == 1) links++;
                    if (y > 0 && Math.Abs(b[(y - 1) * size + x] - v) == 1) links++;
                    if (y < size - 1 && Math.Abs(b[(y + 1) * size + x] - v) == 1) links++;
                    if (links != 3 - Math.Abs(3 - v)) return false;
                }
            return true;
        }

        static int[] Full(int size, ulong seed) => new PuzzleGenerator().Generate(new PuzzleSpec(size, Difficulty.Easy), seed).Solution;

        [Test] public void Rule_values()
        {
            Assert.AreEqual(new[] { 1, 2, 3, 2, 1 }, Enumerable.Range(1, 5).Select(Rules.Need).ToArray());
            Assert.IsTrue(RuleSet.Links(2, 3)); Assert.IsTrue(RuleSet.Links(3, 2));
            Assert.IsFalse(RuleSet.Links(2, 2)); Assert.IsFalse(RuleSet.Links(1, 3)); Assert.IsFalse(RuleSet.Links(0, 1));
        }

        [Test] public void Corner_edge_and_middle_cells_have_2_3_and_4_neighbours()
        {
            foreach (int size in new[] { 4, 5, 6 })
            {
                CellGrid g = CellGrid.Of(size);
                CollectionAssert.AreEquivalent(new[] { 1, size }, g.Neighbours(0));
                CollectionAssert.AreEquivalent(new[] { size * size - 2, size * size - 1 - size }, g.Neighbours(size * size - 1));
                CollectionAssert.AreEquivalent(new[] { 0, 2, size + 1 }, g.Neighbours(1));
                CollectionAssert.AreEquivalent(new[] { 1, size, size + 2, 2 * size + 1 }, g.Neighbours(size + 1));
            }
        }

        [Test] public void Valid_complete_boards_pass_and_every_single_change_breaks_them()
        {
            foreach (int size in new[] { 4, 5, 6 })
                for (ulong seed = 0; seed < 10; seed++)
                {
                    int[] b = Full(size, seed);
                    Assert.IsTrue(ObeysRule(b, size));
                    Assert.IsTrue(PuzzleValidator.IsSolved(Rules, CellGrid.Of(size), b));
                    for (int i = 0; i < b.Length; i++)
                        for (int v = 1; v <= 5; v++)
                        {
                            var c = (int[])b.Clone(); c[i] = v;
                            Assert.AreEqual(ObeysRule(c, size), PuzzleValidator.IsSolved(Rules, CellGrid.Of(size), c));
                        }
                }
        }

        [Test] public void Invalid_complete_boards_fail()
        {
            CellGrid g = CellGrid.Of(4);
            for (int v = 1; v <= 5; v++) Assert.IsFalse(PuzzleValidator.IsSolved(Rules, g, Enumerable.Repeat(v, 16).ToArray()));
            Assert.IsFalse(PuzzleValidator.IsSolved(Rules, g, new int[16]));
            Assert.IsFalse(PuzzleValidator.IsSolved(Rules, g, new int[9]));
        }

        [Test] public void Partial_boards_report_incomplete_satisfied_too_many_and_too_few()
        {
            CellGrid g = CellGrid.Of(4);
            var b = new int[16];
            b[5] = 3; // a middle cell
            Check(0, CellState.Incomplete);
            b[1] = 2; b[4] = 4; Check(2, CellState.Incomplete);
            b[6] = 2; Check(3, CellState.Satisfied);
            b[9] = 4; Check(4, CellState.TooMany);
            b[9] = 3; b[6] = 3; Check(2, CellState.TooFew);
            Assert.IsTrue(PuzzleValidator.HasContradiction(Rules, g, b));
            Assert.AreEqual(CellState.Empty, PuzzleValidator.Check(Rules, g, b, 15).State);
            void Check(int links, CellState state)
            {
                CellStatus s = PuzzleValidator.Check(Rules, g, b, 5);
                Assert.AreEqual(links, s.Links); Assert.AreEqual(3, s.Need); Assert.AreEqual(state, s.State);
            }
        }

        [Test] public void A_corner_is_never_3_and_a_corner_2_needs_both_neighbours()
        {
            foreach (int corner in new[] { 0, 3, 12, 15 })
            {
                var b = new int[16]; b[corner] = 3;
                Assert.AreEqual(CellState.TooFew, PuzzleValidator.Check(Rules, CellGrid.Of(4), b, corner).State);
                Assert.AreEqual(0, new ConstraintSolver(Rules, CellGrid.Of(4)).CountSolutions(b, 1, out _));
                b[corner] = 2; b[CellGrid.Of(4).Neighbours(corner)[0]] = 2;
                Assert.AreEqual(CellState.TooFew, PuzzleValidator.Check(Rules, CellGrid.Of(4), b, corner).State);
            }
        }

        [Test] public void An_edge_3_needs_all_three_neighbours()
        {
            var b = new int[16]; b[1] = 3; b[0] = 2; b[2] = 4;
            Assert.AreEqual(CellState.Incomplete, PuzzleValidator.Check(Rules, CellGrid.Of(4), b, 1).State);
            b[5] = 1;
            Assert.AreEqual(CellState.TooFew, PuzzleValidator.Check(Rules, CellGrid.Of(4), b, 1).State);
        }

        [Test] public void Solver_counts_every_4x4_board()
        {
            // 992 also comes out of a separate program that uses a different method (column by column counting).
            Assert.AreEqual(992, new ConstraintSolver(Rules, CellGrid.Of(4)).CountSolutions(new int[16], int.MaxValue, out _));
            Assert.AreEqual(4, new ConstraintSolver(new RuleSet(1, 2, 3, 4, 3, 2), CellGrid.Of(4)).CountSolutions(new int[16], int.MaxValue, out _));
        }

        [Test] public void Solver_counts_every_5x5_board() =>
            Assert.AreEqual(88336, new ConstraintSolver(Rules, CellGrid.Of(5)).CountSolutions(new int[25], int.MaxValue, out _));

        [Test] public void Multiple_solutions_are_found_and_counting_stops_early()
        {
            var solver = new ConstraintSolver(Rules, CellGrid.Of(6));
            Assert.AreEqual(2, solver.CountSolutions(new int[36], 2, out int[] first));
            Assert.IsTrue(ObeysRule(first, 6));
            Assert.Less(solver.Nodes, 100);
            Assert.IsFalse(solver.HasUniqueSolution(new int[36]));
            Assert.IsFalse(new LogicSolver(Rules, CellGrid.Of(6)).Solve(new int[36]).Solved);
        }

        [Test] public void Unsolvable_puzzles_are_recognised()
        {
            var b = new int[16]; b[0] = 1; b[1] = 1; b[4] = 1; // the corner 1 can never link
            var solver = new ConstraintSolver(Rules, CellGrid.Of(4));
            Assert.AreEqual(0, solver.CountSolutions(b, 2, out int[] none)); Assert.IsNull(none);
            LogicResult r = new LogicSolver(Rules, CellGrid.Of(4)).Solve(b);
            Assert.IsTrue(r.Contradiction); Assert.IsFalse(r.Solved);
        }

        [Test] public void Every_board_mirrors_when_values_flip_around_the_pivot()
        {
            for (ulong s = 0; s < 20; s++) Assert.IsTrue(ObeysRule(Full(5, s).Select(v => 6 - v).ToArray(), 5));
        }

        /// <summary>1,200 puzzles: 100 for each of the 12 size and difficulty pairs.</summary>
        [Test] public void Generated_puzzles_are_valid_unique_deducible_and_graded(
            [Values(4, 5, 6)] int size, [Values] Difficulty difficulty)
        {
            const int count = 100;
            CellGrid grid = CellGrid.Of(size);
            var boards = new HashSet<string>();
            long score = 0, clues = 0;
            for (int i = 0; i < count; i++)
            {
                var generator = new PuzzleGenerator();
                Puzzle p = generator.Generate(new PuzzleSpec(size, difficulty), (ulong)(i + 1));
                string at = $"seed {i + 1}";
                Assert.IsTrue(ObeysRule(p.Solution, size), at);
                for (int c = 0; c < grid.Count; c++) Assert.IsTrue(p.Givens[c] == 0 || p.Givens[c] == p.Solution[c], at);

                Assert.AreEqual(1, new ConstraintSolver(Rules, grid).CountSolutions(p.Givens, 2, out int[] found), at);
                Assert.AreEqual(p.Solution, found, at);

                LogicResult logic = new LogicSolver(Rules, grid).Solve(p.Givens);
                Assert.IsTrue(logic.Solved, at);
                Assert.AreEqual(p.Solution, logic.Masks.Select(Bits.Single).ToArray(), at);

                // Graded by reasoning: solvable with the allowed techniques and, above Medium, not with easier ones.
                Assert.IsTrue(DifficultyRater.TryRate(logic, out Difficulty rated), at);
                Assert.AreEqual(difficulty, rated, at);
                if (difficulty >= Difficulty.Hard)
                    Assert.IsFalse(new LogicSolver(Rules, grid).Solve(p.Givens, Technique.Shared).Solved, at);
                Assert.LessOrEqual(logic.LongestChain, LogicSolver.MaxChainLength, at);

                boards.Add(string.Join("", p.Givens)); score += p.Score; clues += p.ClueCount;
            }
            Assert.Greater(boards.Count, count * 9 / 10, "too many repeats");
            TestContext.WriteLine($"{size}x{size} {difficulty}: {count} puzzles, average clues {clues / (double)count:0.0}, average score {score / (double)count:0}");
        }

        [Test] public void Average_score_rises_with_difficulty([Values(4, 5, 6)] int size)
        {
            double last = 0;
            foreach (Difficulty d in Enum.GetValues(typeof(Difficulty)))
            {
                double mean = Enumerable.Range(0, 40).Average(i => new PuzzleGenerator().Generate(new PuzzleSpec(size, d), (ulong)(900 + i)).Score);
                Assert.Greater(mean, last * 1.2); last = mean;
            }
        }

        [Test] public void Difficulty_ignores_the_number_of_empty_cells()
        {
            // The same seed range gives Hard and Expert puzzles with equal clue counts but different grades.
            var hard = Enumerable.Range(0, 40).Select(i => new PuzzleGenerator().Generate(new PuzzleSpec(5, Difficulty.Hard), (ulong)i).ClueCount);
            var expert = Enumerable.Range(0, 40).Select(i => new PuzzleGenerator().Generate(new PuzzleSpec(5, Difficulty.Expert), (ulong)i).ClueCount);
            Assert.IsNotEmpty(hard.Intersect(expert));
        }

        [Test] public void Each_technique_is_recognised()
        {
            // A corner 2 forces both neighbours to 1 or 3: a direct step.
            var b = new int[16]; b[0] = 2;
            LogicResult r = new LogicSolver(Rules, CellGrid.Of(4)).Solve(b, Technique.Direct);
            Assert.AreEqual((1 << 1) | (1 << 3), r.Masks[1]); Assert.AreEqual(Technique.Direct, r.Hardest);
            // An empty corner loses 3 because it has two neighbours: a fit step.
            r = new LogicSolver(Rules, CellGrid.Of(4)).Solve(new int[16], Technique.Fit);
            Assert.AreEqual(0, r.Masks[0] & (1 << 3)); Assert.AreEqual(Technique.Fit, r.Hardest);
        }

        [Test] public void The_same_seed_always_gives_the_same_puzzle()
        {
            foreach (Difficulty d in Enum.GetValues(typeof(Difficulty)))
            {
                Puzzle a = new PuzzleGenerator().Generate(new PuzzleSpec(6, d), 77), b = new PuzzleGenerator().Generate(new PuzzleSpec(6, d), 77);
                Assert.AreEqual(a.Givens, b.Givens); Assert.AreEqual(a.Solution, b.Solution);
            }
        }

        /// <summary>If this fails, players on different versions would see different dailies: raise PuzzleGenerator.Version on purpose.</summary>
        [Test] public void Daily_puzzles_never_change_by_accident()
        {
            ulong hash = 14695981039346656037UL;
            for (int day = 0; day < 14; day++)
            {
                DateTime date = new DateTime(2027, 1, 4).AddDays(day);
                foreach (int g in new PuzzleGenerator().Generate(DailyPuzzle.Spec(date), DailyPuzzle.Seed(date)).Givens)
                    unchecked { hash = (hash ^ (ulong)g) * 1099511628211UL; }
            }
            Assert.AreEqual(13470702796922086003UL, hash);
        }
    }
}
