using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace SupermarketRush.Core.EndlessRush
{
    // Shared presentation boundary. Engine is a separate feature branch; no Unity dependency.
    public enum EndlessFrameKind { Swap, Match, Gravity, Raid, Sale, Stable }
    public enum EndlessLossReason { None, NoMoves, SoldOut }

    public sealed class EndlessSnapshot
    {
        public const int Size = 7, Count = Size * Size;
        public const string Products = "TMBO";
        public const char Empty = '.';
        public IReadOnlyList<char> Board { get; }
        public IReadOnlyList<int> RaidCells { get; }
        public int RaidMovesLeft { get; }
        public int Score { get; } // cumulative score (no hidden reduction)
        public int BestAtStart { get; }
        public int BestScore => Math.Max(BestAtStart, Score);
        public int SaleCharge { get; }
        public int SaleThreshold { get; }
        public int Turn { get; }
        public EndlessLossReason Loss { get; }
        public bool IsOver => Loss != EndlessLossReason.None;

        public EndlessSnapshot(IEnumerable<char> board, int score, int bestAtStart,
            int saleCharge, int saleThreshold, int turn, IEnumerable<int> raidCells,
            int raidMovesLeft, EndlessLossReason loss = EndlessLossReason.None)
        {
            var copy = board?.ToArray() ?? throw new ArgumentNullException(nameof(board));
            var targets = raidCells?.ToArray() ?? throw new ArgumentNullException(nameof(raidCells));
            if (copy.Length != Count || copy.Any(c => c != Empty && Products.IndexOf(c) < 0))
                throw new ArgumentException("Board must be 49 cells using TMBO or '.'");
            if (score < 0 || bestAtStart < 0 || turn < 0 || saleThreshold < 1 ||
                saleCharge < 0 || saleCharge > saleThreshold)
                throw new ArgumentException("Invalid score, turn or sale energy");
            if (targets.Length > 4 || targets.Distinct().Count() != targets.Length ||
                targets.Any(i => i < 0 || i >= Count) || raidMovesLeft < 0 ||
                raidMovesLeft > 2 || (targets.Length == 0) != (raidMovesLeft == 0))
                throw new ArgumentException("Invalid raid warning");
            Board = Array.AsReadOnly(copy); RaidCells = Array.AsReadOnly(targets);
            Score = score; BestAtStart = bestAtStart; SaleCharge = saleCharge;
            SaleThreshold = saleThreshold; Turn = turn; RaidMovesLeft = raidMovesLeft; Loss = loss;
        }
    }

    // After is the exact post-frame snapshot. Cells are actual affected indices in row-major order (0 = top left).
    // For Swap: two endpoints; Match: removed match union, Combo is player wave number (0 if non-player);
    // Raid: only actual stolen cells, not all published targets; Sale: actual restocked cells;
    // Gravity: post-gravity board, optional source/destination pairs in Motions for precise tween.
    public readonly struct EndlessMotion
    {
        public readonly int From, To;
        public EndlessMotion(int from, int to)
        {
            if (from < 0 || from >= EndlessSnapshot.Count || to < 0 || to >= EndlessSnapshot.Count)
                throw new ArgumentOutOfRangeException();
            From = from; To = to;
        }
    }
    public sealed class EndlessFrame
    {
        public EndlessFrameKind Kind { get; }
        public EndlessSnapshot After { get; }
        public IReadOnlyList<int> Cells { get; }
        public IReadOnlyList<EndlessMotion> Motions { get; }
        public int Combo { get; }
        public EndlessFrame(EndlessFrameKind kind, EndlessSnapshot after, IEnumerable<int> cells,
            int combo = 0, IEnumerable<EndlessMotion> motions = null)
        {
            Kind = kind; After = after ?? throw new ArgumentNullException(nameof(after));
            var copy = cells?.ToArray() ?? throw new ArgumentNullException(nameof(cells));
            if (copy.Any(i => i < 0 || i >= EndlessSnapshot.Count) || copy.Distinct().Count() != copy.Length || combo < 0)
                throw new ArgumentException("Invalid frame cells or combo");
            Cells = Array.AsReadOnly(copy); Combo = combo;
            Motions = Array.AsReadOnly(motions?.ToArray() ?? Array.Empty<EndlessMotion>());
        }
    }
    public sealed class EndlessMove
    {
        public bool Accepted { get; }
        public IReadOnlyList<EndlessFrame> Frames { get; }
        public EndlessSnapshot Final { get; }
        public EndlessMove(bool accepted, IEnumerable<EndlessFrame> frames, EndlessSnapshot final)
        {
            Accepted = accepted; Final = final ?? throw new ArgumentNullException(nameof(final));
            var copy = frames?.ToArray() ?? throw new ArgumentNullException(nameof(frames));
            if (!accepted && copy.Length != 0) throw new ArgumentException("Invalid move cannot emit frames");
            Frames = Array.AsReadOnly(copy);
        }
    }
    public interface IEndlessRushSession
    {
        EndlessSnapshot Current { get; }
        EndlessMove TrySwap(int from, int to);
    }

    public static class EndlessRushProvider
    {
        // Claude's engine adapter registers the factory on Unity app startup in its own binding file.
        // Argument order: deterministic seed, persistent best-at-start; returns a full stable initial board.
        public static Func<int, int, IEndlessRushSession> Create { get; set; }
        public static bool IsReady => Create != null;
    }
}
